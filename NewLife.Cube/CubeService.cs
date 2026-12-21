using System.Reflection;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Unicode;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.WebEncoders;
using Microsoft.Net.Http.Headers;
using NewLife.Caching;
using NewLife.Common;
using NewLife.Cube.AI;
using NewLife.Cube.Enums;
using NewLife.Cube.Extensions;
using NewLife.Cube.Membership;
using NewLife.Cube.Modules;
using NewLife.Cube.Services;
using NewLife.Cube.Services.Notifications;
using NewLife.Cube.Services.Notifications.Channels;
using NewLife.Cube.WebMiddleware;
using NewLife.Cube.Widgets;
using NewLife.IP;
using NewLife.Log;
using NewLife.Messaging;
using NewLife.Serialization;
using NewLife.Web;
using Stardust;
using Stardust.Registry;
using XCode;
using XCode.DataAccessLayer;

namespace NewLife.Cube;

/// <summary>魔方服务</summary>
public static class CubeService
{
    /// <summary>区域名集合</summary>
    public static String[] AreaNames { get; set; }

    #region 配置魔方
    /// <summary>添加魔方，放在AddControllersWithViews之后</summary>
    /// <param name="services"></param>
    /// <returns></returns>
    public static IServiceCollection AddCube(this IServiceCollection services)
    {
        // 引入星尘
        if (!services.Any(e => e.ServiceType == typeof(StarFactory)))
        {
            var star = new StarFactory();
            services.AddSingleton(star);
            services.AddSingleton(P => star.Tracer);
            services.AddSingleton(P => star.Config);
            services.AddSingleton(p => star.Service);
        }

        // 基础日志。AddCube 的星尘注册是 AddStardust 的子集，缺 ILog；
        // CubeFileStorage 等服务构造函数注入 ILog，未注册会导致启动即崩（TryAdd 避免宿主已注册时重复）
        services.TryAddSingleton(XTrace.Log);

        // 检查是否延迟启动，可能是重启或更新
        var args = Environment.GetCommandLineArgs();
        if ("-delay".EqualIgnoreCase(args)) Thread.Sleep(3000);

        using var span = DefaultTracer.Instance?.NewSpan(nameof(AddCube));

        XTrace.WriteLine(L.TLog("{0} Start configure Cube {0}", new String('=', 32)));
        Assembly.GetExecutingAssembly().WriteVersion();

        // 修正系统名，确保可运行
        var sys = SysConfig.Current;
        if (sys.Name == "NewLife.Cube.Views" || sys.DisplayName == "NewLife.Cube.Views")
        {
            sys.Name = "NewLife.Cube";
            // 站点显示名属于业务数据（登录页直接展示、可在设置页修改），只修历史默认值；
            // 菜单等元数据才要求「只落库源文，渲染期翻译」
            sys.DisplayName = L.T("Cube platform");
            sys.Save();
        }

        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        //IpResolver.Register();

        var set = CubeSetting.Current;
        services.AddSingleton(set);

        // 请求级多语言：?lang= / Cookie / Accept-Language，缺省跟随系统
        services.AddCubeLocalization();

        // 租户上下文。封装静态 AsyncLocal 的无状态门面，注册为 Singleton 以避免被 Singleton 服务（如 UserService）捕获 scoped 依赖；租户状态本身由 AsyncLocal 按请求隔离
        services.AddSingleton<ITenantContext, TenantContextService>();

        // 连接字符串
        DAL.ConnStrs.TryAdd("Cube", "MapTo=Membership");

        // 配置跨域处理，允许所有来源
        // CORS，全称 Cross-Origin Resource Sharing （跨域资源共享），是一种允许当前域的资源能被其他域访问的机制
        if (set.CorsOrigins == "*")
            services.AddCors(options => options.AddPolicy("cube_cors", builder => builder
            .AllowAnyMethod()
            .AllowAnyHeader()
            .AllowCredentials()
            .SetIsOriginAllowed(hostname => true)));
        else if (!set.CorsOrigins.IsNullOrEmpty())
        {
            // 支持逗号/分号分隔的多个来源，逐项放行。整串作为一个来源会导致多来源配置永远匹配不上
            var origins = set.CorsOrigins.Split(",", ";").Select(e => e.Trim()).Where(e => e.Length > 0).ToArray();
            if (origins.Length > 0)
                services.AddCors(options => options.AddPolicy("cube_cors", builder => builder
                .AllowAnyMethod()
                .AllowAnyHeader()
                .AllowCredentials()
                .WithOrigins(origins)));
        }

        // 添加管理提供者
        services.AddManageProvider();

        // 防止汉字被自动编码
        services.Configure<WebEncoderOptions>(options =>
        {
            options.TextEncoderSettings = new TextEncoderSettings(UnicodeRanges.All);
        });

        // 添加数据保护，优先在外部支持Redis持久化，这里默认使用数据库持久化
        //if (services.Any(e => e.ServiceType == typeof(FullRedis) || e.ServiceType == typeof(ICacheProvider) && e.ImplementationType == typeof(RedisCacheProvider)))
        //    services.AddDataProtection().PersistKeysToRedis();
        //else
        //    services.AddDataProtection().PersistKeysToDb();
        services.AddDataProtection()
            .PersistKeysToDb();

        // 配置Json
        services.Configure<Microsoft.AspNetCore.Mvc.JsonOptions>(options =>
        {
            SystemJson.Apply(options.JsonSerializerOptions, true);
            //#if NET7_0_OR_GREATER
            //            // 支持模型类中的DataMember特性
            //            options.JsonSerializerOptions.TypeInfoResolver = DataMemberResolver.Default;
            //#endif
            //            options.JsonSerializerOptions.Converters.Add(new TypeConverter());
            //            options.JsonSerializerOptions.Converters.Add(new LocalTimeConverter());
            //            // 支持中文编码
            //            options.JsonSerializerOptions.Encoder = JavaScriptEncoder.Create(UnicodeRanges.All);
        });

        // 实体模型由 XCode 生成，字符串属性不带可空注解（String 而非 String?）。
        // 宿主项目启用 <Nullable>enable</Nullable> 时，MVC 会把它们隐式推断为必填，
        // 导致“只提交变更字段”的 API 语义被破坏（新增/修改未提交的可选字段全部报 -2）。
        services.Configure<Microsoft.AspNetCore.Mvc.MvcOptions>(options =>
        {
            options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;
        });

        // 配置模型绑定验证失败的响应格式，返回字段级验证错误信息
        // 自动查找实体元数据中的 DisplayName 来增强错误消息
        services.Configure<Microsoft.AspNetCore.Mvc.ApiBehaviorOptions>(options =>
        {
            options.InvalidModelStateResponseFactory = context =>
            {
                // 尝试从控制器泛型参数中解析实体类型，获取字段 DisplayName
                var entityFields = ResolveEntityFields(context);

                var fieldErrors = new List<FieldError>();
                foreach (var kv in context.ModelState)
                {
                    foreach (var error in kv.Value.Errors)
                    {
                        var fieldName = kv.Key;
                        var message = error.ErrorMessage;

                        // JSON 根级别解析失败（如 body 是 123 但期望对象），字段名为 "$"
                        // 错误消息类似 "The JSON value could not be converted to System.Int32..."
                        if (fieldName == "$" || message.Contains("Path: $"))
                        {
                            // 从请求路径推断预期操作，给出有意义的提示
                            var path = context.HttpContext.Request.Path + "";
                            var method = context.HttpContext.Request.Method;
                            var hint = method.ToUpperInvariant() switch
                            {
                                "POST" => L.T("Invalid request body. Make sure a valid JSON object is sent."),
                                "PUT" => L.T("Invalid request body. Make sure a valid JSON object is sent."),
                                "DELETE" => L.T("Invalid request parameters. Make sure the id is valid."),
                                _ => L.T("Invalid request body")
                            };
                            fieldErrors.Add(new FieldError
                            {
                                Field = fieldName,
                                Message = $"{hint}（{path}）",
                                Error = message ?? error.Exception?.ToString()
                            });
                            continue;
                        }

                        // 如果错误消息中使用的是 C# 属性名，尝试替换为 DisplayName
                        if (entityFields != null && entityFields.TryGetValue(fieldName, out var displayName)
                            && displayName != fieldName && !message.Contains(displayName))
                        {
                            // ASP.NET Core 错误消息常以 "The field" 或字段名开头，尝试替换
                            message = message.Replace($"The {fieldName} field", $"「{displayName}」")
                                             .Replace(fieldName, displayName);
                        }

                        fieldErrors.Add(new FieldError
                        {
                            Field = fieldName,
                            Message = message,
                            Error = message ?? error.Exception?.ToString()
                        });
                    }
                }

                var firstMsg = fieldErrors.Count > 0 ? fieldErrors[0].Message : L.T("Invalid request parameters");
                var response = new ApiResponse<Object>
                {
                    Code = Models.CubeCode.ParamError.ToInt(),
                    Message = firstMsg,
                    Data = null,
                    FieldErrors = fieldErrors.Count > 0 ? fieldErrors : null
                };

                return new Microsoft.AspNetCore.Mvc.JsonResult(response) { StatusCode = 200 };
            };
        });

        //默认注入缓存实现
        services.TryAddSingleton<ICacheProvider, CacheProvider>();

        // 页面检查点服务：以缓存提供者为事件总线工厂（MemoryCache=进程内；FullRedis=Redis 广播，跨实例匹配检查点）
        services.TryAddSingleton<PageCheckpointService>(sp => new PageCheckpointService((sp.GetService<ICacheProvider>()?.Cache as IEventBusFactory)));

        // 服务
        services.AddSingleton<PasswordService>();
        services.AddSingleton<UserService>();
        services.AddSingleton<OnlineService>();
        services.AddHostedService(sp => sp.GetRequiredService<OnlineService>());
        services.AddSingleton<VerifyCodeService>();
        services.AddSingleton<AuthEnhancedService>();
        services.AddSingleton<AccountActivateService>();
        services.AddSingleton<SecurityEventService>();
        services.AddSingleton<BlockService>();
        services.AddHostedService(sp => sp.GetRequiredService<BlockService>());
        services.AddSingleton<AccessService>();
        services.AddSingleton<PageService>();
        services.AddSingleton<TokenService>();
        services.AddSingleton<SmsService>();
        services.AddSingleton<MailService>();
        services.AddSingleton<NotificationRecipientResolver>();
        services.AddSingleton<NotificationTemplateRegistry>();
        services.AddSingleton<NotificationBus>();
        services.AddSingleton<NotificationService>();
        services.AddSingleton<INotifier>(sp => sp.GetRequiredService<NotificationService>());
        services.AddSingleton<NotificationStreamTicketService>();
        services.TryAddSingleton<IAppPushProvider, NoopAppPushProvider>();
        services.AddSingleton<INotificationChannel, InAppNotificationChannel>();
        services.AddSingleton<INotificationChannel, MailNotificationChannel>();
        services.AddSingleton<INotificationChannel, SmsNotificationChannel>();
        services.AddSingleton<INotificationChannel, AppPushNotificationChannel>();
        services.AddSingleton<INotificationChannel>(new WebhookNotificationChannel(NotificationChannels.Webhook));
        services.AddSingleton<INotificationChannel>(new WebhookNotificationChannel(NotificationChannels.DingTalk));
        services.AddSingleton<INotificationChannel>(new WebhookNotificationChannel(NotificationChannels.WeCom));
        services.AddSingleton<NotificationDispatcher>();
        services.AddHostedService(sp => sp.GetRequiredService<NotificationDispatcher>());
        services.TryAddSingleton<ICaptchaService, DrawingCaptchaService>();
        services.TryAddSingleton<IMfaService, TotpMfaService>();

        // 账号注销处理器：默认处理器清理框架侧个人数据；下游可继续追加注册（必须 Singleton）
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IAccountCloseHandler, DefaultAccountCloseHandler>());

        // SSO 服务
        services.AddSingleton<Services.Sso.IOAuthAppService, Services.Sso.OAuthAppService>();
        services.AddSingleton<Services.Sso.ITokenService, Services.Sso.TokenService>();
        services.AddSingleton<Services.Sso.IUserBindingService, Services.Sso.UserBindingService>();
        services.AddSingleton<Services.Sso.ISsoClientService, Services.Sso.SsoClientService>();
        services.AddSingleton<Services.Sso.ISsoServerService, Services.Sso.SsoServerService>();

        // 工作台组件管理器。单例复用扫描缓存，避免每次请求 new 实例重复扫描程序集
        services.AddSingleton<WidgetManager>();

        //services.AddHostedService<JobService>();
        services.AddHostedService<DataRetentionService>();

        // 添加定时作业
        services.AddCubeJob();

        // 注册文件存储服务。IFileStorage 必须始终注册，因为 CubeController 构造函数始终依赖它；
        // 后台文件存储服务（事件总线订阅/扫描）仅在提供或拉取任一功能开启时启动，避免无谓消费。
        services.AddCubeFileStorage();

        // 注册附件存储提供者。根据配置切换本地磁盘与对象存储（OSS/COS/七牛）
        services.AddCubeAttachmentStorage(set);

        // 注册 AI 服务
        services.AddCubeAI();

        // 注册列表型值集数据代理（默认 HTTP 转发）。值集已代码优先（枚举/[LovList] 反射直读），无需启动扫描注册；
        // 使用者可在 AddCube 之前注册自定义 ILovListDataProxy 实现覆盖默认行为；IHttpClientFactory 以 TryAdd 注册，不覆盖 AddHttpClient。
        services.TryAddSingleton<ILovListDataProxy, DefaultLovListDataProxy>();
        services.TryAddDefaultHttpClientFactory();

        // 注册IP地址库
        IpResolver.Register();

        // 前端皮肤。皮肤包通过 ICubeSkin 自动发现，支持设置项切换与运行时切换
        services.AddSingleton<CubeSkinManager>();

        // 功能模块。引用即安装：扫描已引用程序集并合并显式注册，不需要数据库登记
        var moduleManager = new ModuleManager();
        services.AddSingleton(moduleManager);
        var modules = moduleManager.Load(services);
        if (modules.Count > 0)
        {
            XTrace.WriteLine("Loaded [{0}] feature modules: {1}", modules.Count, modules.Keys.Join(", "));
            moduleManager.Add(services);
        }

        XTrace.WriteLine(L.TLog("{0} End   configure Cube {0}", new String('=', 32)));

        return services;
    }
    #endregion

    #region 使用魔方
    /// <summary>使用魔方，放在UseEndpoints之前，自动探测是否UseRouting</summary>
    /// <param name="app"></param>
    /// <param name="env"></param>
    /// <returns></returns>
    public static IApplicationBuilder UseCube(this IApplicationBuilder app, IWebHostEnvironment env)
    {
        var provider = app.ApplicationServices;
        using var span = DefaultTracer.Instance?.NewSpan(nameof(UseCube));

        XTrace.WriteLine(L.TLog("{0} Start initialize Cube {0}", new String('=', 32)));

        // 初始化数据库连接
        var set = CubeSetting.Current;
        if (set.IsNew)
            EntityFactory.InitAll();
        else
            EntityFactory.InitAllAsync();

        // 使用管理提供者
        app.UseManagerProvider();

        // 使用Cube前添加自己的管道
        if (env != null)
        {
            // 使用自己的异常处理页，后续必须再次UseRouting
            if (!env.IsDevelopment())
                app.UseExceptionHandler("/CubeHome/Error");
        }

        // 设置X-Frame-Options
        app.Use(async (context, next) =>
        {
            if (!set.XFrameOptions.IsNullOrWhiteSpace())
            {
                context.Response.Headers[HeaderNames.XFrameOptions] = set.XFrameOptions;
            }

            await next();
        });

        if (!set.CorsOrigins.IsNullOrEmpty()) app.UseCors("cube_cors");

        // 配置静态Http上下文访问器
        app.UseStaticHttpContext();

        // 请求级语言识别，必须早于任何产生用户可见消息的中间件
        app.UseCubeLocalization();

        // PUT 的 JSON 请求体允许重复读取：更新时据此判断"实际提交了哪些字段"，实现真正的部分更新
        app.Use(async (context, next) =>
        {
            if (String.Equals(context.Request.Method, "PUT", StringComparison.OrdinalIgnoreCase) &&
                context.Request.ContentType?.Contains("json", StringComparison.OrdinalIgnoreCase) == true)
                context.Request.EnableBuffering();

            await next();
        });

        // 注册中间件

        // 服务魔方内嵌静态资源（wwwroot），支持物理目录覆盖
        {
            var embeddedProvider = new CubeEmbeddedFileProvider(Assembly.GetExecutingAssembly(), "NewLife.Cube.wwwroot");
            var webRoot = set.WebRootPath;
            var root = AppDomain.CurrentDomain.BaseDirectory.CombinePath(webRoot);
            if (root.IsNullOrEmpty() || !Directory.Exists(root)) root = webRoot.GetFullPath();

            IFileProvider fileProvider;
            if (!root.IsNullOrEmpty() && Directory.Exists(root))
                fileProvider = new CompositeFileProvider(new PhysicalFileProvider(root), embeddedProvider);
            else
                fileProvider = embeddedProvider;

            app.UseStaticFiles(new StaticFileOptions { FileProvider = fileProvider });
        }

        // 前端皮肤：项目引用了三代前端皮肤包（NewLife.Cube.Vue / NewLife.Cube.React 等）时自动启用，
        // 用户项目保持 AddCube + UseCube 不变，即可在设置页切换已引用的皮肤
        var skinManager = CubeSkinService.RegisterSkins(app);

        // 如果，头像目录设置不为空，开启静态文件中间件
        if (!set.AvatarPath.IsNullOrWhiteSpace())
        {
            var root = env.ContentRootPath;
            var path = root.CombinePath(set.AvatarPath);
            path.EnsureDirectory(false);
            app.UseStaticFiles(new StaticFileOptions
            {
                FileProvider = new PhysicalFileProvider(path),
                RequestPath = set.AvatarPath.EnsureStart("/")
            });
        }

        app.UseCookiePolicy();
        //app.UseSession();
        app.UseAuthentication();

        // 如果已引入追踪中间件，则这里不再引入
        //TracerMiddleware.Tracer ??= DefaultTracer.Instance;
        //if (TracerMiddleware.Tracer != null && !app.Properties.ContainsKey(nameof(TracerMiddleware)))
        //{
        //    app.UseMiddleware<TracerMiddleware>();

        //    app.Properties[nameof(TracerMiddleware)] = typeof(TracerMiddleware);
        //}
        app.UseStardust();

        app.UseMiddleware<RunTimeMiddleware>();
        app.UseMiddleware<DataScopeMiddleware>();

        // 功能模块中间件。必须在路由注册之前调用；需要更早位置的模块可使用 IStartupFilter
        var moduleManager = provider.GetRequiredService<ModuleManager>();
        moduleManager.Use(app, env);

        // 设置默认路由。如果外部已经执行 UseRouting，则直接注册
        app.UseRouter(endpoints =>
        {
            XTrace.WriteLine(L.TLog("Register Cube area routes"));

            endpoints.MapControllerRoute(
                "CubeAreas",
                "api/{area}/{controller=Index}/{action=Index}/{id?}");

            // 模块端点。位于 SPA 回退之前，保证模块路由优先
            moduleManager.Map(endpoints);

            // 未匹配的 /api 请求返回 404，避免被 SPA 回退（MapFallbackToFile）当成前端路由返回 index.html
            endpoints.MapFallback("/api/{**path}", context =>
            {
                context.Response.StatusCode = 404;
                return Task.CompletedTask;
            });

            // 前端皮肤 SPA 回退：接口路由优先，未匹配的非文件路径回退到当前皮肤的 index.html
            CubeSkinService.MapFallback(endpoints, skinManager);
        });

        //ManageProvider2.EndpointRoute = (IEndpointRouteBuilder)app.Properties["__EndpointRouteBuilder"];

        // 清理历史版本把区域外控制器扫描成菜单留下的数据
        try
        {
            MenuHelper.CleanupNonAreaMenus("NewLife.Cube.Controllers");
        }
        catch (Exception ex)
        {
            XTrace.WriteException(ex);
        }

        // 自动检查并添加菜单
        AreaBase.RegisterArea<Areas.Admin.AdminArea>();
        AreaBase.RegisterArea<Areas.Cube.CubeArea>();

        XTrace.WriteLine(L.TLog("{0} End   initialize Cube {0}", new String('=', 32)));

        Task.Factory.StartNew(() => ResolveStarWeb(provider), TaskCreationOptions.LongRunning);

        // 注册退出事件
        if (app is IHost web)
            Model.Host.RegisterExit(() =>
            {
                XTrace.WriteLine(L.TLog("Cube shut down gracefully!"));
                web.StopAsync().Wait();
            });

        return app;
    }

    /// <summary>使用路由配置，用于注册路由映射</summary>
    /// <param name="app"></param>
    /// <param name="configure"></param>
    /// <returns></returns>
    public static IApplicationBuilder UseRouter(this IApplicationBuilder app, Action<IEndpointRouteBuilder> configure)
    {
        if (configure == null) throw new ArgumentNullException(nameof(configure));

        // 设置默认路由。如果外部已经执行 UseRouting，则直接注册
        if (app.Properties.TryGetValue("__EndpointRouteBuilder", out var value) && value is IEndpointRouteBuilder eps)
        {
            configure(eps);
        }
        else
        {
            app.UseRouting();

            app.UseEndpoints(endpoints =>
            {
                configure(endpoints);
            });
        }

        return app;
    }

    static async Task ResolveStarWeb(IServiceProvider provider)
    {
        // 消费StarWeb服务地址，如果未接入星尘，这里也没必要获取这个地址
        var registry = provider.GetService<IRegistry>();
        if (registry != null)
        {
            var webs = await registry.ResolveAddressAsync("StarWeb");
            if (webs != null)
            {
                XTrace.WriteLine("StarWeb: {0}", webs.Join());
                //StarHelper.StarWeb = webs.FirstOrDefault();
                if (webs.Length > 0)
                {
                    // 保存到配置文件
                    var set = CubeSetting.Current;
                    set.StarWeb = webs[0];
                    set.Save();
                }
            }
        }
    }
    #endregion

    #region 辅助
    /// <summary>从 ActionContext 中解析实体控制器对应的字段元数据，返回 字段名→DisplayName 映射</summary>
    private static IDictionary<String, String> ResolveEntityFields(Microsoft.AspNetCore.Mvc.ActionContext context)
    {
        try
        {
            if (context.ActionDescriptor is Microsoft.AspNetCore.Mvc.Controllers.ControllerActionDescriptor cad)
            {
                var controllerType = cad.ControllerTypeInfo.AsType();
                // 沿继承链查找 EntityController<TEntity> 或 EntityController<TEntity, TModel>
                var baseType = controllerType;
                while (baseType != null && baseType != typeof(Object))
                {
                    if (baseType.IsGenericType)
                    {
                        var genericDef = baseType.GetGenericTypeDefinition();
                        if (genericDef == typeof(EntityController<>) ||
                            genericDef == typeof(EntityController<,>))
                        {
                            var entityType = baseType.GetGenericArguments()[0];
                            // 通过静态 Factory 属性获取字段列表
                            var factoryProp = entityType.GetProperty("Meta");
                            if (factoryProp != null)
                            {
                                var meta = factoryProp.GetValue(null);
                                var factory = meta?.GetType().GetProperty("Factory")?.GetValue(meta) as IEntityFactory;
                                if (factory != null)
                                {
                                    var dict = new Dictionary<String, String>(StringComparer.OrdinalIgnoreCase);
                                    foreach (var fi in factory.AllFields)
                                    {
                                        if (!fi.DisplayName.IsNullOrEmpty() && fi.DisplayName != fi.Name)
                                            dict[fi.Name] = fi.DisplayName;
                                    }
                                    return dict.Count > 0 ? dict : null;
                                }
                            }
                            break;
                        }
                    }
                    baseType = baseType.BaseType;
                }
            }
        }
        catch { /* 解析失败不影响正常响应 */ }
        return null;
    }
    #endregion
}