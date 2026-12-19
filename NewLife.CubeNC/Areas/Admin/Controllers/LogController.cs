using System.ComponentModel;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using NewLife.Cube.ViewModels;
using NewLife.Web;
using XCode;
using XCode.Membership;
using XLog = XCode.Membership.Log;

namespace NewLife.Cube.Areas.Admin.Controllers;

/// <summary>审计日志控制器</summary>
[DataPermission(null, "CreateUserId={#userId}")]
[DisplayName("审计日志")]
[Description("系统内重要操作均记录日志，便于审计。任何人都不能删除、修改或伪造操作日志。")]
[AdminArea]
[Menu(70, true, Icon = "fa-history")]
public class LogController : ReadOnlyEntityController<XLog>
{
    static LogController()
    {
        // 日志列表需要显示详细信息，不需要显示用户编号
        ListFields.AddDataField("Remark", null, "Action");
        ListFields.RemoveField("CreateUserId");
        //FormFields.RemoveField("Remark");

        // 精简列表：去掉扩展字段与冗余的用户相关字段；保留「成功/失败」作为日志结论列
        ListFields.RemoveField("Ex1", "Ex2", "Ex3", "Ex4", "Ex5", "Ex6", "TraceId", "CreateUser", "CreateUserName");

        // 详情把事件正文与辅助定位信息分开；日志表没有「修改表单」，无需沿用通用详情页的输入控件
        DetailFields.RemoveField("CreateUserId", "CreateUser", "UpdateTime", "UpdateUserId", "UpdateUser", "UpdateIP", "UpdateUserName");
        DetailFields.AddDataField("Operation", null, "Id").DisplayName = "Operation";

        // 搜索字段显式配置，受后台控制（默认只显示有索引的列）
        SearchFields.RemoveField("LinkId");
        SearchFields.AddField("CreateTime");

        // 类别/操作取值来自日志表实际数据，运行时生成下拉选项；操作同时补上框架内置动作，空库也有选项
        SearchFields.AddDataField("Category").DataSource = _ => new Dictionary<String, String>(XLog.FindAllCategoryName());
        SearchFields.AddDataField("Action").DataSource = _ =>
        {
            var dic = new Dictionary<String, String> { [LogActions.Add] = LogActions.Add, [LogActions.Update] = LogActions.Update, [LogActions.Delete] = LogActions.Delete, [LogActions.Login] = LogActions.Login, [LogActions.AutoLogin] = LogActions.AutoLogin, [LogActions.Register] = LogActions.Register, [LogActions.ChangePassword] = LogActions.ChangePassword };
            foreach (var item in XLog.FindAllActionName()) dic[item.Key] = item.Value;
            return dic;
        };

        // 用户编号用虚拟文本字段（标量参数 userid），真实 CreateUserId 字段会渲染成范围输入，不适合单值查询。
        // ItemType=user 表示大基数关联：MVC 使用 _SelectUser 模糊选择，三代皮肤使用远程用户搜索，提交用户编号。
        var userField = SearchFields.AddDataField("UserId", null, "Success");
        userField.DisplayName = "User";
        userField.Description = "Search by user name, nickname or mobile";
        userField.ItemType = "user";
        SearchFields.AddDataField("Q", "Category", null).DisplayName = "Keyword";

        //{
        //    var df = ListFields.GetField("TraceId") as ListField;
        //    df.DisplayName = "跟踪";
        //    df.Url = StarHelper.BuildUrl("{TraceId}");
        //    df.DataVisible = (e, f) => !(e as XLog).TraceId.IsNullOrEmpty();
        //}
        {
            // 今天的时间不显示日期
            var df = ListFields.GetField("CreateTime") as ListField;
            df.GetValue = e => (e as XLog).CreateTime.ToFullString("").TrimPrefix(DateTime.Today.ToString("yyyy-MM-dd "));
        }
    }

    /// <summary>已重载。</summary>
    /// <param name="filterContext"></param>
    public override void OnActionExecuting(ActionExecutingContext filterContext)
    {
        base.OnActionExecuting(filterContext);

        // 从用户中心进入时，保留同一用户中心导航。
        var userid = GetRequest("userId").ToInt(-1);
        if (userid > 0)
        {
            PageSetting.NavView = "_User_Nav";
            PageSetting.EnableNavbar = false;
        }

        PageSetting.EnableTotalCount = false;
    }

    /// <summary>查看单条日志。沿用 Detail 路由、权限和数据权限，返回专用的只读视图。</summary>
    /// <param name="id">日志编号。</param>
    /// <returns>日志详情视图；JSON 请求仍返回实体。</returns>
    public override ActionResult Detail(String id)
    {
        var result = base.Detail(id);
        if (IsJsonRequest || result is not ViewResult view) return result;

        view.ViewName = "DetailView";
        return view;
    }

    /// <summary>搜索数据集</summary>
    /// <param name="p"></param>
    /// <returns></returns>
    protected override IEnumerable<XLog> Search(Pager p)
    {
        var category = p["category"];
        // React 搜索区按字段名提交 action，MVC 老界面提交 act，两者都兼容
        var action = p["action"] ?? p["act"];
        var success = p["success"]?.ToBoolean();
        var linkid = p["linkid"].ToInt(-1);
        var userid = p["userid"].ToInt(-1);
        if (userid < 0) userid = p["createuserid"].ToInt(-1);
        // 时间范围：React 按字段名提交 CreateTime[0]/[1]，MVC 老界面提交 dtStart/dtEnd，两者都兼容
        var start = p["dtStart"].ToDateTime();
        var end = p["dtEnd"].ToDateTime();
        if (start.Year < 2000) start = p["CreateTime[0]"].ToDateTime();
        if (end.Year < 2000) end = p["CreateTime[1]"].ToDateTime();
        var key = p["Q"];

        // 默认排序
        if (p.Sort.IsNullOrEmpty()) p.OrderBy = "Id Desc";

        // 附近日志
        if (key.IsNullOrEmpty() && userid < 0 && category.IsNullOrEmpty() && start.Year < 2000 && end.Year < 2000)
        {
            var id = p["id"].ToLong();
            var act = p["act"];
            if (act == "near" && id > 0)
            {
                var range = p["range"].ToInt();
                if (range <= 0) range = 10;

                // 雪花Id，抽取时间
                var snow = XLog.Meta.Factory.Snow;
                if (snow.TryParse(id, out var time, out var _, out var _))
                {
                    start = time.AddSeconds(-range);
                    end = time.AddSeconds(range);

                    return XLog.FindAllByTimeRange(start, end, p);
                }
            }
        }

        return XLog.Search(category, action, linkid, success, userid, start, end, key, p);
    }
}
