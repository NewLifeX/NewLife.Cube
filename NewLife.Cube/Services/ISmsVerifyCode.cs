namespace NewLife.Cube.Services;

/// <summary>短信验证码选项</summary>
public class SmsVerifyCodeOptions
{
    /// <summary>外部流水号</summary>
    public String OutId { get; set; }
}

/// <summary>短信验证码接口</summary>
public interface ISmsVerifyCode
{
    /// <summary>发送登录验证码</summary>
    /// <param name="mobile">手机号</param>
    /// <param name="code">验证码。未指定时内部生成</param>
    /// <param name="expire">有效期。秒</param>
    /// <param name="options">可选项</param>
    /// <returns>内部生成的验证码</returns>
    Task<String> SendLogin(String mobile, String code, Int32 expire, SmsVerifyCodeOptions options = null);

    /// <summary>发送重置验证码</summary>
    /// <param name="mobile">手机号</param>
    /// <param name="code">验证码。未指定时内部生成</param>
    /// <param name="expire">有效期。秒</param>
    /// <param name="options">可选项</param>
    /// <returns>内部生成的验证码</returns>
    Task<String> SendReset(String mobile, String code, Int32 expire, SmsVerifyCodeOptions options = null);

    /// <summary>发送绑定验证码</summary>
    /// <param name="mobile">手机号</param>
    /// <param name="code">验证码。未指定时内部生成</param>
    /// <param name="expire">有效期。秒</param>
    /// <param name="options">可选项</param>
    /// <returns>内部生成的验证码</returns>
    Task<String> SendBind(String mobile, String code, Int32 expire, SmsVerifyCodeOptions options = null);

    /// <summary>发送激活验证码</summary>
    /// <param name="mobile">手机号</param>
    /// <param name="code">验证码。未指定时内部生成</param>
    /// <param name="expire">有效期。秒</param>
    /// <param name="options">可选项</param>
    /// <returns>内部生成的验证码</returns>
    Task<String> SendActivate(String mobile, String code, Int32 expire, SmsVerifyCodeOptions options = null);

    /// <summary>生成用于排障的明文内容。默认返回通用预览，具体实现可返回实际发送的模板内容</summary>
    /// <param name="action">操作类型：login/reset/bind/activate</param>
    /// <param name="mobile">手机号</param>
    /// <param name="code">验证码</param>
    /// <param name="expire">有效期。秒</param>
    /// <returns>明文内容</returns>
    String RenderContent(String action, String mobile, String code, Int32 expire)
    {
        var expireMinutes = (expire <= 0 ? 300 : expire + 59) / 60;
        return $"Verification code: {code}. Valid for {expireMinutes} minutes.";
    }

    /// <summary>发送普通通知短信</summary>
    /// <param name="mobile">手机号</param>
    /// <param name="templateCode">服务商模板编号</param>
    /// <param name="templateParam">模板参数 JSON</param>
    /// <param name="options">可选项</param>
    /// <returns>发送结果</returns>
    Task<String> SendNotify(String mobile, String templateCode, String templateParam, SmsVerifyCodeOptions options = null)
        => throw new NotSupportedException("The SMS provider does not support notification messages.");
}
