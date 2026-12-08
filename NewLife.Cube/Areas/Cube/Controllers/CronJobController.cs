using System.ComponentModel;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;
using NewLife.Cube.Entity;
using NewLife.Cube.Services;
using NewLife.Threading;
using XCode;
using XCode.Membership;

namespace NewLife.Cube.Areas.Cube.Controllers;

/// <summary>为 Cron 表达式做输入规范化。只替换星期英文缩写，不修改 NewLife.Core 的解析器</summary>
internal static class CronExpression
{
    /// <summary>星期英文缩写 → 数字（周日=0，对齐 Cron 的 Sunday=0）</summary>
    private static readonly Dictionary<String, String> WeekMap = new(StringComparer.OrdinalIgnoreCase)
    {
        ["SUN"] = "0", ["MON"] = "1", ["TUE"] = "2", ["WED"] = "3", ["THU"] = "4", ["FRI"] = "5", ["SAT"] = "6",
    };

    /// <summary>把星期英文缩写替换为数字，兼容标准 Cron 写法（如 0 0 9 ? * MON → 0 0 9 ? * 1）</summary>
    /// <param name="expression">单条 Cron 表达式（6 字段：秒 分 时 日 月 周）</param>
    /// <returns>仅星期字段被替换后的表达式；字段数不足时原样返回</returns>
    public static String Normalize(String expression)
    {
        if (expression.IsNullOrEmpty()) return expression;

        var parts = expression.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length < 6) return expression;

        // 星期字段允许 1-3 字母缩写、逗号列表、区间与步长，逐个 token 替换后再拼回。
        // 只匹配纯字母 token（含边界），否则数字表达式会在二次归一化时被吞掉相邻字符（1-5 变成 -5）
        parts[5] = Regex.Replace(parts[5], @"\b[A-Za-z]{3}\b", m => WeekMap.TryGetValue(m.Value, out var v) ? v : m.Value);

        return String.Join(' ', parts);
    }
}

/// <summary>定时任务</summary>
[CubeArea]
[Menu(35, true, Icon = "Clock")]
public class CronJobController : EntityController<CronJob, CronJobModel>
{
    static CronJobController()
    {
        LogOnChange = true;

        ListFields.RemoveField("Method", "Remark");
        ListFields.RemoveCreateField();

        // Cron 表达式：标记专用控件类型，新前端渲染 Cron 编辑器（秒/分/时/日/月/周 + 模板 + 下次执行预览）
        foreach (var fields in new[] { AddFormFields, EditFormFields })
        {
            var cron = fields?.GetField("Cron");
            if (cron != null) cron.ItemType = "cron";
        }

        {
            var df = ListFields.AddListField("Log", null, "Enable");
            //df.Header = "日志";
            df.DisplayName = "Log";
            df.Url = "/Admin/Log?category=CronJob&linkId={Id}";
        }
        {
            var df = ListFields.AddListField("JobLog", null, "Enable");
            //df.Header = "作业日志";
            df.DisplayName = "Job log";
            df.Url = "/Admin/Log?category=JobService&linkId={Id}";
        }
        {
            var df = ListFields.AddListField("Execute", null, "NextTime");
            //df.Header = "马上执行";
            df.DisplayName = "Run now";
            df.Url = "/Cube/CronJob/ExecuteNow?id={Id}";
            df.DataAction = "action";
        }
    }

    /// <summary>修改数据时，唤醒作业服务跟进</summary>
    /// <param name="entity">待校验的作业实体</param>
    /// <param name="type">数据操作类型（添加/修改/删除）</param>
    /// <param name="post">是否为提交后校验</param>
    /// <returns>校验通过返回 true，否则抛出异常或返回 false</returns>
    protected override Boolean Valid(CronJob entity, DataObjectMethodType type, Boolean post)
    {
        if (post)
        {
            var next = GetNextRunTime(entity.Cron, DateTime.Now);

            // 重算下一次的时间：Valid 位于保存流程中，改属性后由上层统一更新，避免额外一次写库
            entity.NextTime = next;

            JobService.Wake();
        }

        return base.Valid(entity, type, post);
    }

    /// <summary>解析分号分隔的 Cron 表达式，返回最近一次执行时间</summary>
    /// <param name="cron">一个或多个以分号分隔的 Cron 表达式（6 字段：秒 分 时 日 月 周）</param>
    /// <param name="now">基准时间</param>
    /// <returns>最近一次执行时间；无有效表达式时返回 <see cref="DateTime.MinValue"/></returns>
    /// <exception cref="ArgumentException">存在无法解析的表达式</exception>
    internal static DateTime GetNextRunTime(String cron, DateTime now)
    {
        var next = DateTime.MinValue;
        if (cron.IsNullOrEmpty()) return next;

        foreach (var item in cron.Split(";"))
        {
            if (item.IsNullOrWhiteSpace()) continue;

            var c = new Cron();
            // 标准 Cron 允许 MON..SUN 这类星期缩写，核心解析器只认数字，这里先做一次简单替换
            if (!c.Parse(CronExpression.Normalize(item.Trim()))) throw new ArgumentException(L.T("Invalid cron expression."), nameof(cron));

            var dt = c.GetNext(now);
            if (dt > DateTime.MinValue && (next == DateTime.MinValue || dt < next)) next = dt;
        }

        return next;
    }

    /// <summary>马上执行</summary>
    /// <param name="id">作业编号</param>
    /// <returns>执行结果 JSON</returns>
    [EntityAuthorize(PermissionFlags.Update)]
    [HttpPost]
    public ActionResult ExecuteNow(String id)
    {
        var entity = CronJob.FindById(id.ToInt());
        if (entity != null && entity.Enable)
        {
            entity.NextTime = DateTime.Now;
            entity.Update();

            JobService.Wake(entity.Id, -1);
        }

        return Json(0, L.T("Execution scheduled."));
    }

    /// <summary>构建图表数据。定时作业以「什么时候跑」为核心，用启用状态与未来 24 小时分布来表达</summary>
    /// <param name="data">搜索得到的数据列表</param>
    /// <returns>ECharts 配置数组。无数据时返回空数组</returns>
    protected override Object[] OnGetCharts(IEnumerable<CronJob> data)
    {
        var list = data?.ToList() ?? [];
        if (list.Count == 0) list = CronJob.FindAll().ToList();
        if (list.Count == 0) return [];

        // 启用分布：一眼看出有多少作业在跑
        var enableGroups = list
            .GroupBy(e => e.Enable ? L.T("Enabled") : L.T("Disabled"))
            .Select(g => new { name = g.Key, value = g.Count() })
            .ToList();

        var enable = new
        {
            title = new { text = L.T("Enabled ratio") },
            tooltip = new { trigger = "item" },
            legend = new { bottom = "5%", left = "center" },
            series = new Object[]
            {
                new { name = L.T("Status"), type = "pie", radius = new[] { "40%", "70%" }, data = enableGroups },
            },
        };

        // 未来 24 小时执行分布：把每个作业的下次执行时间落到小时桶，判断是否集中在同一时刻
        var now = DateTime.Now;
        var end = now.AddHours(24);
        var buckets = new Int32[24];
        foreach (var job in list.Where(e => e.Enable && e.NextTime >= now && e.NextTime < end))
            buckets[(Int32)(job.NextTime - now).TotalHours]++;

        var hours = Enumerable.Range(0, 24).Select(i => now.AddHours(i).ToString("HH:00")).ToArray();
        var next = new
        {
            title = new { text = L.T("Next run in 24 hours") },
            tooltip = new { trigger = "axis" },
            grid = new { left = "3%", right = "4%", bottom = "3%", containLabel = true },
            xAxis = new { type = "category", data = hours },
            yAxis = new { type = "value", name = L.T("Jobs") },
            series = new Object[]
            {
                new { name = L.T("Jobs"), type = "bar", data = buckets },
            },
        };

        return [enable, next];
    }
}