using System.Net;
using System.Net.Mail;

namespace NewLife.Cube.Services;

/// <summary>SMTP邮件验证码服务</summary>
/// <remarks>通过 SMTP 发送邮件验证码，支持登录、重置、绑定三种验证码场景</remarks>
public class SmtpMailVerifyCode : IMailVerifyCode
{
    #region 属性
    /// <summary>SMTP服务器地址</summary>
    public String Server { get; set; }

    /// <summary>SMTP端口。默认25</summary>
    public Int32 Port { get; set; } = 25;

    /// <summary>是否使用SSL</summary>
    public Boolean EnableSsl { get; set; }

    /// <summary>发件人邮箱</summary>
    public String From { get; set; }

    /// <summary>发件人显示名称</summary>
    public String DisplayName { get; set; }

    /// <summary>SMTP用户名</summary>
    public String Username { get; set; }

    /// <summary>SMTP密码</summary>
    public String Password { get; set; }

    /// <summary>邮件主题模板。{action} 会被替换为操作类型</summary>
    public String SubjectTemplate { get; set; } = "Your verification code";

    /// <summary>邮件正文模板。{code} 会被替换为验证码，{expire} 会被替换为有效期（分钟）</summary>
    public String BodyTemplate { get; set; } = "Your verification code is {code}. It expires in {expire} minutes. If you did not request it, please ignore this email.";

    /// <summary>激活邮件主题模板</summary>
    public String ActivateSubjectTemplate { get; set; } = "Please activate your account";

    /// <summary>激活邮件正文模板。{link} 激活链接，{code} 验证码，{expire} 有效期（分钟）</summary>
    public String ActivateBodyTemplate { get; set; } = "Click the link below to activate your account: {link} (valid for {expire} minutes). If the link does not work, enter the verification code on the activation page: {code}.";
    #endregion

    #region 方法
    /// <summary>核心发送</summary>
    /// <param name="mail">邮箱地址</param>
    /// <param name="action">操作类型</param>
    /// <param name="code">验证码</param>
    /// <param name="expire">有效期。秒</param>
    /// <param name="options">可选项</param>
    /// <returns>发送结果</returns>
    protected virtual Task<String> SendAsync(String mail, String action, String code, Int32 expire, MailVerifyCodeOptions options = null)
    {
        var expireMinutes = (expire + 59) / 60;
        var subject = L.T(SubjectTemplate).Replace("{action}", action);
        var body = RenderCodeBody(code, expireMinutes);

        return SendCore(mail, subject, body, options);
    }

    /// <summary>生成用于排障的明文正文，与实际发送正文保持一致</summary>
    /// <param name="action">操作类型：login/reset/bind/activate</param>
    /// <param name="mail">邮箱地址</param>
    /// <param name="code">验证码</param>
    /// <param name="expire">有效期。秒</param>
    /// <param name="link">激活链接。仅 activate 场景使用</param>
    /// <returns>明文正文</returns>
    public virtual String RenderContent(String action, String mail, String code, Int32 expire, String? link = null)
    {
        var expireMinutes = (expire + 59) / 60;

        return String.Equals(action, "activate", StringComparison.OrdinalIgnoreCase)
            ? RenderActivateBody(link + "", code, expireMinutes)
            : RenderCodeBody(code, expireMinutes);
    }

    private String RenderCodeBody(String code, Int32 expireMinutes)
        => L.T(BodyTemplate).Replace("{code}", code).Replace("{expire}", expireMinutes.ToString());

    private String RenderActivateBody(String link, String code, Int32 expireMinutes)
        => L.T(ActivateBodyTemplate).Replace("{link}", link).Replace("{code}", code).Replace("{expire}", expireMinutes.ToString());

    /// <summary>核心发送。校验 SMTP 配置并发送邮件</summary>
    /// <param name="mail">邮箱地址</param>
    /// <param name="subject">邮件主题</param>
    /// <param name="body">邮件正文</param>
    /// <param name="options">可选项</param>
    /// <returns>发送结果</returns>
    protected virtual Task<String> SendCore(String mail, String subject, String body, MailVerifyCodeOptions options = null)
        => SendCore(mail, subject, body, false, options);

    /// <summary>核心发送。校验 SMTP 配置并发送邮件</summary>
    /// <param name="mail">邮箱地址</param>
    /// <param name="subject">邮件主题</param>
    /// <param name="body">邮件正文</param>
    /// <param name="html">是否HTML正文</param>
    /// <param name="options">可选项</param>
    /// <returns>发送结果</returns>
    protected virtual async Task<String> SendCore(String mail, String subject, String body, Boolean html, MailVerifyCodeOptions options = null)
    {
        if (Server.IsNullOrEmpty()) throw new ArgumentNullException(nameof(Server));
        if (From.IsNullOrEmpty()) throw new ArgumentNullException(nameof(From));

        using var client = new SmtpClient(Server, Port)
        {
            EnableSsl = EnableSsl,
            Credentials = new NetworkCredential(Username ?? From, Password)
        };

        var from = new MailAddress(From, DisplayName);
        var to = new MailAddress(mail);
        using var message = new MailMessage(from, to)
        {
            Subject = subject,
            Body = body,
            IsBodyHtml = html
        };

        await client.SendMailAsync(message).ConfigureAwait(false);

        return L.T("Sent successfully");
    }

    /// <summary>发送普通通知邮件</summary>
    /// <param name="mail">邮箱地址</param>
    /// <param name="subject">邮件主题</param>
    /// <param name="body">邮件正文</param>
    /// <param name="html">是否HTML正文</param>
    /// <returns>发送结果</returns>
    public Task<String> SendNotify(String mail, String subject, String body, Boolean html = false)
        => SendCore(mail, subject, body, html);

    /// <summary>发送登录验证码</summary>
    /// <param name="mail">邮箱地址</param>
    /// <param name="code">验证码</param>
    /// <param name="expire">有效期。秒</param>
    /// <param name="options">可选项</param>
    /// <returns>发送结果</returns>
    public Task<String> SendLogin(String mail, String code, Int32 expire, MailVerifyCodeOptions options = null) 
        => SendAsync(mail, L.T("Sign in"), code, expire, options);

    /// <summary>发送重置验证码</summary>
    /// <param name="mail">邮箱地址</param>
    /// <param name="code">验证码</param>
    /// <param name="expire">有效期。秒</param>
    /// <param name="options">可选项</param>
    /// <returns>发送结果</returns>
    public Task<String> SendReset(String mail, String code, Int32 expire, MailVerifyCodeOptions options = null) 
        => SendAsync(mail, L.T("Reset password"), code, expire, options);

    /// <summary>发送绑定验证码</summary>
    /// <param name="mail">邮箱地址</param>
    /// <param name="code">验证码</param>
    /// <param name="expire">有效期。秒</param>
    /// <param name="options">可选项</param>
    /// <returns>发送结果</returns>
    public Task<String> SendBind(String mail, String code, Int32 expire, MailVerifyCodeOptions options = null) 
        => SendAsync(mail, L.T("Bind email"), code, expire, options);

    /// <summary>发送激活邮件。含激活链接与验证码</summary>
    /// <param name="mail">邮箱地址</param>
    /// <param name="link">激活链接</param>
    /// <param name="code">验证码</param>
    /// <param name="expire">有效期。秒</param>
    /// <param name="options">可选项</param>
    /// <returns>发送结果</returns>
    public Task<String> SendActivate(String mail, String link, String code, Int32 expire, MailVerifyCodeOptions options = null)
    {
        var expireMinutes = (expire + 59) / 60;
        var subject = L.T(ActivateSubjectTemplate);
        var body = RenderActivateBody(link, code, expireMinutes);

        return SendCore(mail, subject, body, options);
    }
    #endregion
}
