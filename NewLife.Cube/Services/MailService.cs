using System.Security.Cryptography;
using System.Text;
using NewLife.Caching;
using NewLife.Cube.Entity;
using NewLife.Security;
using XCode.Membership;

namespace NewLife.Cube.Services;

/// <summary>邮件配置服务。管理多租户邮件渠道配置</summary>
/// <remarks>实例化邮件配置服务</remarks>
/// <param name="cacheProvider">缓存提供者</param>
public class MailService(ICacheProvider cacheProvider)
{
    /// <summary>获取邮件配置。根据租户和操作类型获取可用的邮件配置</summary>
    /// <param name="tenantId">租户编号。0表示系统全局</param>
    /// <param name="action">操作类型。Login/Reset/Bind/Notify</param>
    /// <returns>邮件配置，未找到时返回null</returns>
    public MailConfigModel GetConfig(Int32 tenantId, String action)
    {
        // 优先从缓存获取
        var cache = cacheProvider.InnerCache;
        var cacheKey = $"MailConfig:{tenantId}:{action}";
        var config = cache.Get<MailConfigModel>(cacheKey);
        if (config != null) return config;

        // 从数据库查询，待实体类生成后实现
        config = LoadFromDatabase(tenantId, action);
        if (config != null)
            cache.Set(cacheKey, config, 300);

        return config;
    }

    /// <summary>从数据库加载配置</summary>
    /// <param name="tenantId">租户编号</param>
    /// <param name="action">操作类型</param>
    /// <returns>邮件配置</returns>
    protected virtual MailConfigModel LoadFromDatabase(Int32 tenantId, String action)
    {
        // 构建查询条件，先查指定租户，未找到再查全局配置
        var tenantIds = tenantId > 0 ? [tenantId, 0] : new[] { 0 };

        // 根据操作类型确定需要启用的功能字段
        var action2 = action.ToLower();

        // 查询满足条件的配置
        foreach (var tid in tenantIds)
        {
            var list = MailConfig.FindAllByTenantId(tid);
            if (list == null || list.Count == 0) continue;

            // 筛选启用的配置
            var configs = list.Where(e => e.Enable);

            // 通知场景只使用开启通知的渠道
            if (action2 == "notify") configs = configs.Where(e => e.EnableNotify);

            // 按优先级降序排序，选择第一个
            var config = configs.OrderByDescending(e => e.Priority).FirstOrDefault();
            if (config != null)
            {
                // 转换为模型对象
                return config.ToModel();
            }
        }

        return null;
    }

    /// <summary>清除配置缓存</summary>
    /// <param name="tenantId">租户编号。-1表示清除所有</param>
    public void ClearCache(Int32 tenantId = -1)
    {
        var cache = cacheProvider.InnerCache;
        if (tenantId < 0)
        {
            // 清除所有邮件配置缓存
            // 由于Cache没有按前缀删除的功能，这里只能留空
            // 实际使用时可以通过重启服务或等待缓存过期来刷新
        }
        else
        {
            foreach (var action in new[] { "Login", "Reset", "Bind", "Notify" })
            {
                cache.Remove($"MailConfig:{tenantId}:{action}");
            }
        }
    }
    /// <summary>发送邮件验证码</summary>
    /// <param name="action">操作类型：login/bind/reset/activate</param>
    /// <param name="mail">邮箱地址</param>
    /// <param name="code">验证码</param>
    /// <param name="config">邮件配置</param>
    /// <param name="link">激活链接。仅 activate 场景使用</param>
    /// <returns>验证码记录</returns>
    public async Task<VerifyCodeRecord> SendVerifyCode(String action, String mail, String code, MailConfigModel config, String link = null)
    {
        var key = $"MailVerify:{config.Provider}:{config.Id}";
        var recordSensitiveData = CubeSetting.Current.RecordSensitiveData;

        var record = new VerifyCodeRecord
        {
            TenantId = config.TenantId,
            Action = action,
            Channel = NotificationChannels.Mail,
            ConfigId = config.Id,
            ConfigName = config + "",
            Provider = config.Provider,
            UserId = ManageProvider.User?.Id ?? 0,
            Target = mail,
            ExpireTime = DateTime.Now.AddSeconds(config.Expire > 0 ? config.Expire : 300),
        };
        if (recordSensitiveData) record.Code = code;

        try
        {
            // 从缓存获取或创建邮件渠道，未知类型抛出明确异常（放入try内，失败记入记录）
            var provider = cacheProvider.InnerCache.Get<IMailVerifyCode>(key);
            if (provider == null)
            {
                provider = CreateProvider(config);
                cacheProvider.InnerCache.Set(key, provider, 600);
            }
            if (recordSensitiveData) record.Content = provider.RenderContent(action, mail, code, config.Expire, link);

            switch (action.ToLower())
            {
                case "login":
                    record.Result = await provider.SendLogin(mail, code, config.Expire);
                    break;
                case "bind":
                    record.Result = await provider.SendBind(mail, code, config.Expire);
                    break;
                case "reset":
                    record.Result = await provider.SendReset(mail, code, config.Expire);
                    break;
                case "activate":
                    record.Result = await provider.SendActivate(mail, link, code, config.Expire);
                    break;
                case "notify":
                default://TODO 通知
                    //record.Result = await provider.SendNotify(mail, code, config.Expire);
                    break;
            }

            record.Success = true;
        }
        catch (Exception ex)
        {
            record.Success = false;
            record.Result = ex.Message;
        }
        finally
        {
            record.Insert();
        }

        return record;
    }

    /// <summary>发送普通通知邮件</summary>
    /// <param name="mail">邮箱地址</param>
    /// <param name="subject">邮件主题</param>
    /// <param name="body">邮件正文</param>
    /// <param name="config">邮件配置</param>
    /// <param name="html">是否HTML正文</param>
    /// <returns>发送结果</returns>
    public async Task<String> SendNotify(String mail, String subject, String body, MailConfigModel config, Boolean html = true)
    {
        if (config == null) throw new ArgumentNullException(nameof(config));

        var key = $"MailVerify:{config.Provider}:{config.Id}";
        var provider = cacheProvider.InnerCache.Get<IMailVerifyCode>(key);
        if (provider == null)
        {
            provider = CreateProvider(config);
            cacheProvider.InnerCache.Set(key, provider, 600);
        }

        return await provider.SendNotify(mail, subject, body, html);
    }

    /// <summary>根据配置创建邮件验证码提供者，未知类型抛出明确异常</summary>
    /// <param name="config">邮件配置</param>
    /// <returns>邮件验证码提供者</returns>
    private static IMailVerifyCode CreateProvider(MailConfigModel config)
    {
        if (config.Provider == "Smtp" || config.Provider.IsNullOrEmpty())
        {
            return new SmtpMailVerifyCode
            {
                Server = config.Server,
                Port = config.Port > 0 ? config.Port : 25,
                EnableSsl = config.EnableSsl,
                From = config.FromMail,
                DisplayName = config.FromName,
                Username = config.UserName,
                Password = config.Password,
            };
        }

        throw new NotSupportedException(L.T("Unsupported email channel [{0}].", config.Provider));
    }

    /// <summary>默认验证码长度</summary>
    public const Int32 DefaultCodeLength = 6;

    /// <summary>默认有效期（分钟）</summary>
    public const Int32 DefaultExpireMinutes = 5;

    /// <summary>生成验证码</summary>
    /// <param name="codeLength">验证码长度。默认6位</param>
    /// <returns>验证码字符串</returns>
    public static String GenerateVerifyCode(Int32 codeLength = DefaultCodeLength)
    {
        if (codeLength <= 0) codeLength = DefaultCodeLength;

        // 使用密码学安全随机数逐位生成，避免验证码可预测
        var buf = new Byte[codeLength];
        RandomNumberGenerator.Fill(buf);

        var sb = new StringBuilder();
        foreach (var b in buf)
        {
            sb.Append((Char)('0' + b % 10));
        }
        return sb.ToString();
    }
}

