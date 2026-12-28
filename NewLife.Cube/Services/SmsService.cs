using System.Text;
using NewLife.Caching;
using NewLife.Cube.Entity;
using NewLife.Security;
using NewLife.Serialization;
using XCode.Membership;

namespace NewLife.Cube.Services;

/// <summary>短信配置服务。管理多租户短信渠道配置</summary>
/// <remarks>实例化短信配置服务</remarks>
/// <param name="cacheProvider">缓存提供者</param>
public class SmsService(ICacheProvider cacheProvider)
{
    /// <summary>获取短信配置。根据租户和操作类型获取可用的短信配置</summary>
    /// <param name="tenantId">租户编号。0表示系统全局</param>
    /// <param name="action">操作类型。Login/Reset/Bind/Notify</param>
    /// <returns>短信配置，未找到时返回null</returns>
    public SmsConfigModel GetConfig(Int32 tenantId, String action)
    {
        // 优先从缓存获取
        var cache = cacheProvider.InnerCache;
        var cacheKey = $"SmsConfig:{tenantId}:{action}";
        var config = cache.Get<SmsConfigModel>(cacheKey);
        if (config != null) return config;

        // 从数据库查询，待实体类生成后实现
        config = LoadFromDatabase(tenantId, action);
        if (config != null)
            cache.Set(cacheKey, config, config.Expire <= 0 ? 300 : config.Expire);

        return config;
    }

    /// <summary>从数据库加载配置</summary>
    /// <param name="tenantId">租户编号</param>
    /// <param name="action">操作类型</param>
    /// <returns>短信配置</returns>
    protected virtual SmsConfigModel LoadFromDatabase(Int32 tenantId, String action)
    {
        // 构建查询条件，先查指定租户，未找到再查全局配置
        var tenantIds = tenantId > 0 ? [tenantId, 0] : new[] { 0 };

        // 根据操作类型确定需要启用的功能字段
        var action2 = action.ToLower();

        // 查询满足条件的配置
        foreach (var tid in tenantIds)
        {
            var list = SmsConfig.FindAllByTenantId(tid);
            if (list == null || list.Count == 0) continue;

            // 筛选启用的配置
            var configs = list.Where(e => e.Enable);

            // 根据操作类型筛选对应功能启用的配置
            if (!action2.IsNullOrEmpty())
            {
                configs = action2 switch
                {
                    "login" => configs.Where(e => e.EnableLogin),
                    "reset" => configs.Where(e => e.EnableReset),
                    "bind" => configs.Where(e => e.EnableBind),
                    "notify" => configs.Where(e => e.EnableNotify),
                    _ => configs
                };
            }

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
            // 清除所有短信配置缓存
            // 由于Cache没有按前缀删除的功能，这里只能留空
            // 实际使用时可以通过重启服务或等待缓存过期来刷新
        }
        else
        {
            foreach (var action in new[] { "Login", "Reset", "Bind", "Notify" })
            {
                cache.Remove($"SmsConfig:{tenantId}:{action}");
            }
        }
    }
    /// <summary>发送短信验证码</summary>
    /// <param name="action"></param>
    /// <param name="mobile"></param>
    /// <param name="code"></param>
    /// <param name="config"></param>
    /// <returns></returns>
    public async Task<VerifyCodeRecord> SendVerifyCode(String action, String mobile, String code, SmsConfigModel config)
    {
        var provider = GetProvider(config);
        var recordSensitiveData = CubeSetting.Current.RecordSensitiveData;

        var record = new VerifyCodeRecord
        {
            TenantId = config.TenantId,
            Action = action,
            Channel = NotificationChannels.Sms,
            ConfigId = config.Id,
            ConfigName = config + "",
            Provider = config.Provider,
            UserId = ManageProvider.User?.Id ?? 0,
            Target = mobile,
            ExpireTime = DateTime.Now.AddSeconds(config.Expire),
        };
        if (recordSensitiveData)
        {
            record.Code = code;
            record.Content = provider?.RenderContent(action, mobile, code, config.Expire);
        }
        try
        {
            switch (action.ToLower())
            {
                case "login":
                    record.Result = await provider.SendLogin(mobile, code, config.Expire);
                    break;
                case "bind":
                    record.Result = await provider.SendBind(mobile, code, config.Expire);
                    break;
                case "reset":
                    record.Result = await provider.SendReset(mobile, code, config.Expire);
                    break;
                case "activate":
                    record.Result = await provider.SendActivate(mobile, code, config.Expire);
                    break;
                case "notify":
                default://TODO 通知
                    //record.Result = await provider.SendNotify(mobile, code, config.Expire);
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

    /// <summary>发送普通通知短信</summary>
    /// <param name="mobile">手机号</param>
    /// <param name="content">通知内容摘要</param>
    /// <param name="config">短信配置</param>
    /// <param name="templateParam">模板参数 JSON。为空时用 content 生成</param>
    /// <returns>发送结果</returns>
    public async Task<String> SendNotify(String mobile, String content, SmsConfigModel config, String templateParam = null)
    {
        if (config == null) throw new ArgumentNullException(nameof(config));

        var templateCode = config.NotifyTemplateCode;
        if (templateCode.IsNullOrEmpty()) throw new InvalidOperationException("Notification template is not configured on the SMS channel.");

        var provider = GetProvider(config);
        if (provider == null) throw new InvalidOperationException($"SMS provider '{config.Provider}' is not supported.");
        var param = templateParam.IsNullOrEmpty() ? new { content }.ToJson() : templateParam;

        return await provider.SendNotify(mobile, templateCode, param);
    }

    /// <summary>获取短信提供者。暂只支持阿里云，未知类型返回null</summary>
    /// <param name="config">短信配置</param>
    /// <returns>短信提供者</returns>
    private ISmsVerifyCode GetProvider(SmsConfigModel config)
    {
        var key = $"SmsVerify:{config.Provider}:{config.Id}";
        var provider = cacheProvider.InnerCache.Get<ISmsVerifyCode>(key);
        if (provider != null) return provider;

        //!! 暂时硬编码为阿里云短信验证码服务，后续可扩展为多种短信服务提供商
        if (config.Provider.EqualIgnoreCase("Aliyun"))
        {
            provider = new AliyunSmsVerifyCode
            {
                SignName = config.SignName,
                SchemaName = config.SchemaName,
                CodeLength = config.CodeLength,
                Client =
                {
                    Endpoint = config.Server,
                    AccessKeyId = config.AppKey,
                    AccessKeySecret = config.AppSecret,
                }
            };

            cacheProvider.InnerCache.Set(key, provider, 600);
        }

        return provider;
    }

    /// <summary>默认验证码长度</summary>
    public const Int32 DefaultCodeLength = 4;

    /// <summary>默认有效期（分钟）</summary>
    public const Int32 DefaultExpireMinutes = 5;



    /// <summary>生成数字验证码</summary>
    /// <param name="codeLength">验证码长度。默认4位</param>
    /// <returns>验证码字符串</returns>
    public static String GenerateVerifyCode(Int32 codeLength = DefaultCodeLength)
    {
        if (codeLength <= 0) codeLength = DefaultCodeLength;
        var randStr = Rand.NextString(codeLength, true);//随机一些字符
        var strBytes = randStr.GetBytes();//转为字节数组
        var joinStr = strBytes.Join("");//拼接为字符串
        var code = joinStr.Cut(codeLength);//截取指定长度
        return code;
    }
}

