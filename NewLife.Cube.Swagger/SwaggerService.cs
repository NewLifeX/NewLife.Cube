#nullable enable
﻿using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.ApiExplorer;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi;
using NewLife.Common;
using NewLife.Cube;
using NewLife.Cube.Entity;
using NewLife.Reflection;
using Scalar.AspNetCore;
using Swashbuckle.AspNetCore.SwaggerGen;
using XCode.Membership;

namespace NewLife.Cube.Swagger;

/// <summary>Swagger服务</summary>
public static class SwaggerService
{
    /// <summary>添加魔方Swagger服务</summary>
    /// <param name="services"></param>
    /// <returns></returns>
    public static IServiceCollection AddCubeSwagger(this IServiceCollection services)
    {
        // Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
        services.AddEndpointsApiExplorer();
        services.AddTransient<IConfigureOptions<SwaggerGenOptions>, SwaggerConfigureOptions>();
        services.AddSwaggerGen(options =>
        {
            // 解决 NewLife.Setting 与 XCode.Setting 冲突的问题
            options.CustomSchemaIds(type => type.FullName);

            // 并联 XML 注释：框架自身 + 各「已加载程序集」的同名 .xml（项目开 GenerateDocumentationFile 即自动并入）——
            // 「项目只负责生成 xml、框架统一导入显示」，项目侧零接线（AppDomain 扫描避开构建期 host 的 GetEntryAssembly 坑）。
            foreach (var xmlFile in XmlCommentFiles.Collect())
                options.IncludeXmlComments(xmlFile, true);

            // 枚举 [Description] 取值表：运行时 Swagger UI / Scalar 读 Swashbuckle 的 /swagger/*.json
            options.SchemaFilter<EnumDescriptionSchemaFilter>();

            var asm = AssemblyX.Entry;
            // 文档标题默认读项目系统展示名（SysConfig.DisplayName，即 LoginConfig 返回给前端的同源字段），
            // 未配置时回退框架原名，零侵入兼容既有宿主；项目入口只需设置 DisplayName 一处
            var sysName = CubeLocalization.GetSystemName();
            if (sysName.IsNullOrEmpty()) sysName = "第三代魔方";
            options.SwaggerDoc("v1", new OpenApiInfo { Title = sysName, Description = $"{sysName}WebApi接口，用于前后端分离。", Version = asm?.FileVersion });
            //options.SwaggerDoc("Basic", new OpenApiInfo { Version = "basic", Title = "基础模块" });
            //options.SwaggerDoc("Admin", new OpenApiInfo { Version = "admin", Title = "系统管理" });
            //options.SwaggerDoc("Cube", new OpenApiInfo { Version = "cube", Title = "魔方管理" });

            options.DocInclusionPredicate((docName, apiDesc) =>
            {
                if (apiDesc.ActionDescriptor is not ControllerActionDescriptor controller) return false;

                // 跳过未显式绑定 HTTP 方法的 action（如 RPC 风格基类辅助方法），避免 Swagger 文档生成失败
                if (String.IsNullOrEmpty(apiDesc.HttpMethod)) return false;

                // v1 文档包含全部接口（含各区域分组），便于 Scalar 单页展示；其余分组文档按区域名过滤
                if (docName == "v1") return true;

                var groups = controller.ControllerTypeInfo.GetCustomAttributes(true).OfType<IApiDescriptionGroupNameProvider>().Select(e => e.GroupName).ToList();

                if (docName == "v1" && (groups == null || groups.Count == 0)) return true;

                return groups != null && groups.Any(e => e == docName);
            });

            var oauthConfigs = OAuthConfig.GetValids(TenantContext.CurrentId, GrantTypes.AuthorizationCode);
            // 优先使用配置了服务器地址的，否则回退第一条；全部无Server时回退到JwtBearer
            var cfg = oauthConfigs.FirstOrDefault(x => !String.IsNullOrWhiteSpace(x.Server)) ?? oauthConfigs.FirstOrDefault();
            if (cfg != null && !cfg.Server.IsNullOrEmpty())
            {
                var flow = new OpenApiOAuthFlow //Yann 这个授权地址不一定对吧？
                {
                    AuthorizationUrl = new Uri(cfg.Server + "/authorize"),
                    TokenUrl = new Uri((!cfg.AccessServer.IsNullOrEmpty() ? cfg.AccessServer : cfg.Server) + "/access_token"),
                    //Scopes = new Dictionary<String, String>
                    //{
                    //    { "api1", "Access to API #1" }
                    //}
                };
                options.AddSecurityDefinition("OAuth2", new OpenApiSecurityScheme
                {
                    Type = SecuritySchemeType.OAuth2,
                    In = ParameterLocation.Query,
                    Flows = new OpenApiOAuthFlows { AuthorizationCode = flow }
                });

                // 声明一个Scheme，注意下面的Id要和上面AddSecurityDefinition中的参数name一致
                var schemeRef = new OpenApiSecuritySchemeReference("OAuth2");
                // 注册全局认证（所有的接口都可以使用认证）
                options.AddSecurityRequirement(doc => new OpenApiSecurityRequirement() { [schemeRef] = [] });
            }
            else
            {
                // 定义JwtBearer认证方式
                options.AddSecurityDefinition("JwtBearer", new OpenApiSecurityScheme()
                {
                    Description = "输入登录成功后取得的令牌",
                    Name = "Authorization",
                    In = ParameterLocation.Header,
                    Type = SecuritySchemeType.Http,
                    Scheme = "Bearer"
                });
                // 声明一个Scheme，注意下面的Id要和上面AddSecurityDefinition中的参数name一致
                var schemeRef = new OpenApiSecuritySchemeReference("JwtBearer");
                // 注册全局认证（所有的接口都可以使用认证）
                options.AddSecurityRequirement(doc => new OpenApiSecurityRequirement() { [schemeRef] = [] });
            }
        });

#if NET9_0_OR_GREATER
        // .NET 内建 OpenAPI：反射魔方 AreaBase，按 Area 自动注册具名文档（消费者 dotnet build 即产出各域 openapi.json）
        // 该能力依赖 Microsoft.AspNetCore.OpenApi（基于 Microsoft.OpenApi 1.x 编译），与 Swashbuckle 10.x 引用的 Microsoft.OpenApi 2.x 不兼容；
        // 消费者若把该程序集从输出中剔除（ExcludeAssets=all）以避开冲突，这里必须跳过，否则启动即抛 FileNotFoundException / TypeLoadException
        if (Type.GetType("Microsoft.AspNetCore.OpenApi.OpenApiOptions, Microsoft.AspNetCore.OpenApi") != null)
            services.AddCubeOpenApiByAreas();
#endif

        return services;
    }

    /// <summary>使用魔方Swagger服务</summary>
    /// <param name="app"></param>
    /// <param name="routePrefix">SwaggerUI路由前缀。默认空字符串（根路径）。使用Vue/React前端时建议设为"swagger"</param>
    /// <returns></returns>
    public static IApplicationBuilder UseCubeSwagger(this IApplicationBuilder app, String? routePrefix = null)
    {
        // Basic 认证守卫必须**先于** UseSwagger/UseSwaggerUI 注册：SwaggerUI 页面与静态资源由外层管道直接服务，
        // 若守卫注册在其后（例如只放在 UseCubeScalar 里），/swagger 请求会在命中守卫前就被 200 服务掉，导致拦截失效。
        // /scalar 的守卫在 UseCubeScalar 内自带（其端点仅在该分支注册），两者互不重叠、不重复认证。
        app.UseDocumentationBasicAuth(path => IsSwaggerDocumentationPath(path));

        app.UseSwagger();
        //app.UseSwaggerUI();
        app.UseSwaggerUI(options =>
        {
            var asm = AssemblyX.Entry;
            // 页面标题同样优先系统展示名，回退入口程序集标题
            var sysName = CubeLocalization.GetSystemName();
            var asmTitle = asm?.Title;
            options.DocumentTitle = !sysName.IsNullOrEmpty() ? sysName : (!asmTitle.IsNullOrEmpty() ? asmTitle : "魔方Web开发平台");

            //options.SwaggerEndpoint("/swagger/Basic/swagger.json", "Basic");
            //options.SwaggerEndpoint("/swagger/Admin/swagger.json", "Admin");
            //options.SwaggerEndpoint("/swagger/Cube/swagger.json", "Cube");
            //options.SwaggerEndpoint("/swagger/v1/swagger.json", "v1");
            // 设置路由前缀，默认空字符串直接访问站点根目录即可看到SwaggerUI
            options.RoutePrefix = routePrefix ?? String.Empty;
            var groups = app.ApplicationServices.GetRequiredService<IApiDescriptionGroupCollectionProvider>().ApiDescriptionGroups.Items;
            foreach (var description in groups)
            {
                var group = description.GroupName;
                if (group.IsNullOrEmpty()) group = "v1";
                options.SwaggerEndpoint($"/swagger/{group}/swagger.json", group);
            }

            // 设置OAuth2认证
            var oauthConfigs = OAuthConfig.GetValids(TenantContext.CurrentId, GrantTypes.AuthorizationCode);
            // 与 AddCubeSwagger 保持一致的选取逻辑：优先有Server的，否则第一条
            var cfg = oauthConfigs.FirstOrDefault(x => !String.IsNullOrWhiteSpace(x.Server)) ?? oauthConfigs.FirstOrDefault();
            if (cfg != null)
            {
                //options.OAuthConfigObject = new()
                //{
                //    AppName = cfg.Name,
                //    ClientId = cfg.AppId,
                //    ClientSecret = cfg.Secret,
                //};
                options.OAuthClientId(cfg.AppId);
                options.OAuthClientSecret(cfg.Secret);
                if (!cfg.Scope.IsNullOrEmpty()) options.OAuthScopes(cfg.Scope.Split(","));
            }
        });

        return app;
    }

    /// <summary>使用魔方Scalar接口文档</summary>
    /// <param name="app"></param>
    /// <param name="title">Scalar界面标题</param>
    /// <returns></returns>
    public static WebApplication UseCubeScalar(this WebApplication app, String? title = null)
    {
        app.UseWhen(ctx => IsScalarDocumentationPath(ctx.Request.Path), branch =>
        {
            branch.UseDocumentationBasicAuth(IsScalarDocumentationPath);

            branch.Use(async (ctx, next) =>
            {
                if (ctx.Request.Path.Equals("/scalar/config.js", StringComparison.OrdinalIgnoreCase))
                {
                    await using var stream = typeof(SwaggerService).Assembly.GetManifestResourceStream("NewLife.Cube.Swagger.Resources.scalar-config.js");
                    if (stream != null)
                    {
                        ctx.Response.ContentType = "application/javascript; charset=utf-8";
                        await stream.CopyToAsync(ctx.Response.Body);
                        return;
                    }
                }
                await next();
            });

            branch.UseRouting();
            branch.UseEndpoints(endpoints => endpoints.MapScalarApiReference(options =>
            {
                // 标题缺省链：显式传入 > 系统展示名 > 应用名 > 框架原名
                options.WithTitle(title ?? CubeLocalization.GetSystemName() ?? app.Environment.ApplicationName ?? "魔方接口文档");
                options.AddPreferredSecuritySchemes("JwtBearer");
                options.AddHttpAuthentication("JwtBearer", auth => auth.Token = app.Configuration["Scalar:JwtToken"] ?? String.Empty);
                options.WithJavaScriptConfiguration("/scalar/config.js");

                var names = new HashSet<String>(StringComparer.OrdinalIgnoreCase);
                var groups = app.Services.GetRequiredService<IApiDescriptionGroupCollectionProvider>().ApiDescriptionGroups.Items;
                foreach (var group in groups)
                {
                    var name = String.IsNullOrEmpty(group.GroupName) ? "v1" : group.GroupName;
                    if (names.Add(name)) options.AddDocument(name, title: name, routePattern: $"/swagger/{name}/swagger.json", isDefault: name == "vTest1");
                }
                if (names.Count == 0) options.AddDocument("v1", title: "v1", routePattern: "/swagger/v1/swagger.json");
            }));
        });

        return app;
    }

    private static void UseDocumentationBasicAuth(this IApplicationBuilder app, Func<PathString, Boolean> isProtected)
    {
        var cfg = app.ApplicationServices.GetRequiredService<Microsoft.Extensions.Configuration.IConfiguration>();
        app.UseWhen(ctx => isProtected(ctx.Request.Path), branch =>
        {
            branch.Use(async (ctx, next) =>
            {
                var userName = cfg["Swagger:UserName"] ?? "newlife";
                var password = cfg["Swagger:Password"] ?? "newlife@2026";
                if (!VerifyBasicAuth(ctx, userName, password))
                {
                    ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    ctx.Response.Headers.WWWAuthenticate = "Basic realm=\"API Docs\"";
                    return;
                }
                await next();
            });
        });
    }

    private static Boolean IsSwaggerDocumentationPath(PathString path)
        => path.StartsWithSegments("/swagger", StringComparison.OrdinalIgnoreCase);

    private static Boolean IsScalarDocumentationPath(PathString path)
        => path.StartsWithSegments("/scalar", StringComparison.OrdinalIgnoreCase);

    private static Boolean VerifyBasicAuth(HttpContext context, String userName, String password)
    {
        var header = context.Request.Headers.Authorization.ToString();
        if (String.IsNullOrEmpty(header) || !header.StartsWith("Basic ", StringComparison.OrdinalIgnoreCase)) return false;

        try
        {
            var bytes = Convert.FromBase64String(header.Substring(6).Trim());
            var pair = System.Text.Encoding.UTF8.GetString(bytes);
            var index = pair.IndexOf(':');
            return index > 0 && pair.Substring(0, index) == userName && pair.Substring(index + 1) == password;
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
