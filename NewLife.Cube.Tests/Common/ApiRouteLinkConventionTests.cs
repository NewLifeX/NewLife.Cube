using System;
using System.Linq;
using System.Reflection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ApplicationModels;
using Xunit;

namespace NewLife.Cube.Tests.Common;

/// <summary>API 路由与同名 MVC 动作共存时的链接生成约定测试</summary>
/// <remarks>MVC 兼容层把 API 动作链接进实体控制器，与既有 MVC 动作同名；若 API 路由参与链接生成，视图会生成仅接受 POST 的 /api 地址，工具栏按 GET 调用即 405</remarks>
public class ApiRouteLinkConventionTests
{
    /// <summary>同时具备 MVC 动作与 API 路由的测试控制器</summary>
    private class FakeEntityController
    {
        public void EnableSelect(String keys, String reason) { }

        public void DisableSelect(String keys, String reason) { }

        public void ApiEnableSelect(String reason) { }

        public void ApiDisableSelect(String reason) { }

        public void Attachments(String id) { }
    }

    private static ControllerModel BuildController()
    {
        var type = typeof(FakeEntityController).GetTypeInfo();
        var controller = new ControllerModel(type, type.GetCustomAttributes(true));

        // MVC 动作：传统路由，无属性路由
        controller.Actions.Add(BuildAction(nameof(FakeEntityController.EnableSelect), "EnableSelect", 2, null));
        controller.Actions.Add(BuildAction(nameof(FakeEntityController.DisableSelect), "DisableSelect", 2, null));

        // API 动作：属性路由，与 MVC 动作同名
        controller.Actions.Add(BuildAction(nameof(FakeEntityController.ApiEnableSelect), "EnableSelect", 1, "api/[area]/[controller]/enableSelect"));
        controller.Actions.Add(BuildAction(nameof(FakeEntityController.ApiDisableSelect), "DisableSelect", 1, "api/[area]/[controller]/disableSelect"));

        // 只有 API 版本的动作，不应受影响
        controller.Actions.Add(BuildAction(nameof(FakeEntityController.Attachments), "Attachments", 1, "api/[area]/[controller]/attachments"));

        return controller;
    }

    private static ActionModel BuildAction(String methodName, String actionName, Int32 parameterCount, String? template)
    {
        var method = typeof(FakeEntityController)
            .GetMethods(BindingFlags.Public | BindingFlags.Instance)
            .First(e => e.Name == methodName && e.GetParameters().Length == parameterCount);

        var action = new ActionModel(method, method.GetCustomAttributes(true)) { ActionName = actionName };
        action.Selectors.Add(new SelectorModel
        {
            AttributeRouteModel = template == null ? null : new AttributeRouteModel(new HttpPostAttribute(template)),
        });

        return action;
    }

    private static ActionModel Find(ControllerModel controller, String name, Boolean api)
        => controller.Actions.First(e => e.ActionName == name && e.Selectors.Any(s => (s.AttributeRouteModel != null) == api));

    [Fact(DisplayName = "同名 MVC 动作存在时，API 路由不参与链接生成")]
    public void Apply_SuppressesDuplicateApiRoute()
    {
        var controller = BuildController();
        var application = new ApplicationModel();
        application.Controllers.Add(controller);

        new ApiRouteLinkConvention().Apply(application);

        Assert.True(Find(controller, "EnableSelect", true).Selectors[0].AttributeRouteModel!.SuppressLinkGeneration);
        Assert.True(Find(controller, "DisableSelect", true).Selectors[0].AttributeRouteModel!.SuppressLinkGeneration);

        // MVC 动作本身不受影响
        Assert.Null(Find(controller, "EnableSelect", false).Selectors[0].AttributeRouteModel);
        Assert.Null(Find(controller, "DisableSelect", false).Selectors[0].AttributeRouteModel);
    }

    [Fact(DisplayName = "没有同名 MVC 动作的 API 路由仍参与链接生成")]
    public void Apply_KeepsUniqueApiRoute()
    {
        var controller = BuildController();
        var application = new ApplicationModel();
        application.Controllers.Add(controller);

        new ApiRouteLinkConvention().Apply(application);

        Assert.False(Find(controller, "Attachments", true).Selectors[0].AttributeRouteModel!.SuppressLinkGeneration);
    }
}
