namespace NewLife.Cube.Services;

/// <summary>邮件验证码选项</summary>
public class MailVerifyCodeOptions
{
    /// <summary>外部流水号</summary>
    public String OutId { get; set; }
}

/// <summary>邮件验证码接口</summary>
public interface IMailVerifyCode
{
    /// <summary>发送登录验证码</summary>
    /// <param name="mail">邮箱地址</param>
    /// <param name="code">验证码。未指定时内部生成</param>
    /// <param name="expire">有效期。秒</param>
    /// <param name="options">可选项</param>
    /// <returns>发送结果</returns>
    Task<String> SendLogin(String mail, String code, Int32 expire, MailVerifyCodeOptions options = null);

    /// <summary>发送重置验证码</summary>
    /// <param name="mail">邮箱地址</param>
    /// <param name="code">验证码。未指定时内部生成</param>
    /// <param name="expire">有效期。秒</param>
    /// <param name="options">可选项</param>
    /// <returns>发送结果</returns>
    Task<String> SendReset(String mail, String code, Int32 expire, MailVerifyCodeOptions options = null);

    /// <summary>发送绑定验证码</summary>
    /// <param name="mail">邮箱地址</param>
    /// <param name="code">验证码。未指定时内部生成</param>
    /// <param name="expire">有效期。秒</param>
    /// <param name="options">可选项</param>
    /// <returns>发送结果</returns>
    Task<String> SendBind(String mail, String code, Int32 expire, MailVerifyCodeOptions options = null);

    /// <summary>发送激活邮件。含激活链接与验证码</summary>
    /// <param name="mail">邮箱地址</param>
    /// <param name="link">激活链接</param>
    /// <param name="code">验证码。未指定时内部生成</param>
    /// <param name="expire">有效期。秒</param>
    /// <param name="options">可选项</param>
    /// <returns>发送结果</returns>
    Task<String> SendActivate(String mail, String link, String code, Int32 expire, MailVerifyCodeOptions options = null);

    /// <summary>生成用于排障的明文正文。默认返回通用预览，具体实现可返回实际发送正文</summary>
    /// <param name="action">操作类型：login/reset/bind/activate</param>
    /// <param name="mail">邮箱地址</param>
    /// <param name="code">验证码</param>
    /// <param name="expire">有效期。秒</param>
    /// <param name="link">激活链接。仅 activate 场景使用</param>
    /// <returns>明文正文</returns>
    String RenderContent(String action, String mail, String code, Int32 expire, String? link = null)
    {
        var expireMinutes = (expire <= 0 ? 300 : expire + 59) / 60;
        var content = $"Verification code: {code}. Valid for {expireMinutes} minutes.";
        if (String.Equals(action, "activate", StringComparison.OrdinalIgnoreCase) && !String.IsNullOrEmpty(link))
            content += $" Activation link: {link}";

        return content;
    }

    /// <summary>发送普通通知邮件</summary>
    /// <param name="mail">邮箱地址</param>
    /// <param name="subject">邮件主题</param>
    /// <param name="body">邮件正文</param>
    /// <param name="html">是否HTML正文</param>
    /// <returns>发送结果</returns>
    Task<String> SendNotify(String mail, String subject, String body, Boolean html = false)
        => throw new NotSupportedException("The mail provider does not support notification emails.");
}
