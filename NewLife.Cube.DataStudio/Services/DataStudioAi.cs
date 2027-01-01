using NewLife.AI.Clients;
using NewLife.Cube.AI;
using NewLife.Cube.DataStudio.Entity;
using NewLife.Model;
using NewLife.Remoting;
using XCode.Membership;

namespace NewLife.Cube.DataStudio.Services;

/// <summary>数据工坊 AI 调用抽象。真实实现读取魔方 AI 配置，测试可注入替代实现</summary>
public interface IDataStudioAi
{
    /// <summary>是否启用 AI</summary>
    Boolean Enabled { get; }

    /// <summary>当前模型</summary>
    String Model { get; }

    /// <summary>请求模型回复</summary>
    /// <param name="prompt">提示词</param>
    /// <param name="data">附加数据</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>回复文本</returns>
    Task<String> ChatAsync(String prompt, String data, CancellationToken cancellationToken = default);
}

/// <summary>基于魔方 AI 配置的数据工坊 AI 调用实现</summary>
public sealed class DataStudioAi : IDataStudioAi
{
    private readonly IAIService _service;

    /// <summary>实例化</summary>
    /// <param name="service">魔方 AI 服务</param>
    public DataStudioAi(IAIService service) => _service = service;

    /// <summary>是否启用 AI</summary>
    public Boolean Enabled => CubeSetting.Current.AISwitch;

    /// <summary>当前模型</summary>
    public String Model => CubeSetting.Current.AIModel;

    /// <summary>请求模型回复</summary>
    /// <param name="prompt">提示词</param>
    /// <param name="data">附加数据</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>回复文本</returns>
    public async Task<String> ChatAsync(String prompt, String data, CancellationToken cancellationToken = default)
    {
        if (!Enabled) throw new ApiException(400, "AI is not enabled. Turn on AISwitch in system settings.");

        var content = data.IsNullOrEmpty() ? prompt : prompt + "\n\n" + data;
        var response = await _service.Client.GetResponseAsync(content, null, cancellationToken).ConfigureAwait(false);
        return response?.Text ?? "";
    }
}

/// <summary>数据工坊 AI 调用配额。按当日与每分钟的生成记录计数</summary>
public static class DataStudioAiQuota
{
    /// <summary>每用户每分钟最多次数。0 表示不限制</summary>
    public static Int32 PerUserPerMinute { get; set; } = 10;

    /// <summary>每用户每日最多次数。0 表示不限制</summary>
    public static Int32 PerUserPerDay { get; set; } = 200;

    /// <summary>检查配额，超限抛出 429</summary>
    /// <param name="user">当前用户</param>
    public static void Check(IManageUser? user)
    {
        if (PerUserPerMinute <= 0 && PerUserPerDay <= 0) return;

        var name = user?.Name ?? "";
        var now = DateTime.Now;
        var today = now.Date;
        var minute = now.AddMinutes(-1);

        var list = StudioAiSuggestion.FindAll(StudioAiSuggestion._.CreateTime >= today);
        var count = 0;
        var minuteCount = 0;
        foreach (var item in list)
        {
            if (!String.Equals(item.CreateUser, name, StringComparison.OrdinalIgnoreCase)) continue;
            count++;
            if (item.CreateTime >= minute) minuteCount++;
        }

        if (PerUserPerDay > 0 && count >= PerUserPerDay)
            throw new ApiException(429, "AI daily quota exceeded. Please try again tomorrow.");
        if (PerUserPerMinute > 0 && minuteCount >= PerUserPerMinute)
            throw new ApiException(429, "AI rate limit exceeded. Please wait a minute.");
    }

    /// <summary>获取当前用户配额状态</summary>
    /// <param name="user">当前用户</param>
    /// <returns>配额状态</returns>
    public static Dictionary<String, Object?> Status(IManageUser? user)
    {
        var name = user?.Name ?? "";
        var now = DateTime.Now;
        var today = now.Date;
        var minute = now.AddMinutes(-1);
        var dayUsed = 0;
        var minuteUsed = 0;
        foreach (var item in StudioAiSuggestion.FindAll(StudioAiSuggestion._.CreateTime >= today))
        {
            if (!String.Equals(item.CreateUser, name, StringComparison.OrdinalIgnoreCase)) continue;
            dayUsed++;
            if (item.CreateTime >= minute) minuteUsed++;
        }

        return new Dictionary<String, Object?>
        {
            ["perMinute"] = PerUserPerMinute,
            ["perDay"] = PerUserPerDay,
            ["minuteUsed"] = minuteUsed,
            ["dayUsed"] = dayUsed,
            ["minuteRemaining"] = PerUserPerMinute > 0 ? Math.Max(0, PerUserPerMinute - minuteUsed) : -1,
            ["dayRemaining"] = PerUserPerDay > 0 ? Math.Max(0, PerUserPerDay - dayUsed) : -1,
        };
    }
}
