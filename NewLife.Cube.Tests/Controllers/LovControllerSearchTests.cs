using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using NewLife;
using NewLife.Cube.Areas.Admin.Controllers;
using NewLife.Cube.Entity;
using NewLife.Cube.Services;
using NewLife.Cube.Tests.Services;
using XCode.Membership;
using Xunit;

namespace NewLife.Cube.Tests.Controllers;

/// <summary>值集管理列表搜索测试：日期区间、关键字、类型、来源与分页</summary>
[Collection("LovStore")]
public class LovControllerSearchTests : IDisposable
{
    private readonly String _oldConn;

    /// <summary>每个测试实例将 Parameter 重映射到 LovStore 独立连接</summary>
    public LovControllerSearchTests()
    {
        _oldConn = Parameter.Meta.ConnName;
        Parameter.Meta.ConnName = LovStoreFixture.ConnName;
    }

    public void Dispose() => Parameter.Meta.ConnName = _oldConn;

    [Fact(DisplayName = "值集列表：仅传结束日期时包含结束日全天，排除范围外与无创建时间数据")]
    public void Index_DateRange_IncludesWholeEndDay_AndExcludesNoDate()
    {
        Seed("Enum.LovA.InRange", "范围内", "ENUM", new DateTime(2020, 1, 5, 10, 0, 0));
        Seed("List.LovA.EndDay", "结束日", "LIST", new DateTime(2020, 1, 31, 23, 59, 59, 500));
        Seed("Enum.LovA.Out", "范围外", "ENUM", new DateTime(2020, 2, 1, 0, 0, 0));
        Seed("Enum.LovA.NoDate", "无日期", "ENUM", DateTime.MinValue);

        var byDate = CreateController("?Q=LovA&dtStart=2020-01-01&dtEnd=2020-01-31").Index();

        Assert.Equal(0, byDate.Code);
        Assert.Equal(["Enum.LovA.InRange", "List.LovA.EndDay"], Codes(byDate));
        Assert.Equal(2, byDate.Page.TotalCount);

        // 前端固定提交到 23:59:59，也必须包含结束日最后一秒内的数据
        var byDateTime = CreateController("?Q=LovA&dtStart=2020-01-01&dtEnd=2020-01-31%2023%3A59%3A59").Index();

        Assert.Equal(["Enum.LovA.InRange", "List.LovA.EndDay"], Codes(byDateTime));
        Assert.Equal(2, byDateTime.Page.TotalCount);
    }

    [Fact(DisplayName = "值集列表：缺失日期参数不过滤，无日期数据仍保留；关键字、类型、来源与分页保持生效")]
    public void Index_MissingDateParams_KeepNoDateRows_AndKeepOtherFiltersAndPaging()
    {
        Seed("Enum.LovB.Alpha", "甲", "ENUM", new DateTime(2020, 1, 5), "MANUAL");
        Seed("List.LovB.Beta", "乙", "LIST", new DateTime(2020, 1, 6), "MANUAL");
        Seed("Enum.LovB.Gamma", "丙", "ENUM", DateTime.MinValue, "MANUAL");
        Seed("List.LovB.Delta", "丁", "LIST", new DateTime(2020, 1, 7), "AUTO");

        var all = CreateController("?Q=LovB").Index();
        Assert.Equal(["Enum.LovB.Alpha", "Enum.LovB.Gamma", "List.LovB.Beta", "List.LovB.Delta"], Codes(all));
        Assert.Equal(4, all.Page.TotalCount);

        var listOnly = CreateController("?Q=LovB&type=LIST").Index();
        Assert.Equal(["List.LovB.Beta", "List.LovB.Delta"], Codes(listOnly));

        var autoOnly = CreateController("?Q=LovB&source=AUTO").Index();
        Assert.Equal(["List.LovB.Delta"], Codes(autoOnly));

        var paged = CreateController("?Q=LovB&pageIndex=2&pageSize=2").Index();
        Assert.Equal(2, paged.Data.Count);
        Assert.Equal(4, paged.Page.TotalCount);
        Assert.Equal(2, paged.Page.PageIndex);
        Assert.Equal(2, paged.Page.PageSize);

        // 日期过滤与类型叠加时，无日期数据不能错误保留
        var filtered = CreateController("?Q=LovB&type=ENUM&dtStart=2020-01-01&dtEnd=2020-01-31").Index();
        Assert.Equal(["Enum.LovB.Alpha"], Codes(filtered));
        Assert.Equal(1, filtered.Page.TotalCount);
    }

    [Fact(DisplayName = "值集列表：只传开始或只传结束日期时各自单独过滤")]
    public void Index_OnlyStartOrOnlyEnd_FiltersSingleSide()
    {
        Seed("Enum.LovC.Before", "早于", "ENUM", new DateTime(2020, 1, 5));
        Seed("Enum.LovC.InRange", "区间内", "ENUM", new DateTime(2020, 1, 10));
        Seed("Enum.LovC.After", "晚于", "ENUM", new DateTime(2020, 1, 15));
        Seed("List.LovC.NoDate", "无日期", "LIST", DateTime.MinValue);

        var startOnly = CreateController("?Q=LovC&dtStart=2020-01-10").Index();
        Assert.Equal(["Enum.LovC.After", "Enum.LovC.InRange"], Codes(startOnly));

        var endOnly = CreateController("?Q=LovC&dtEnd=2020-01-10").Index();
        Assert.Equal(["Enum.LovC.Before", "Enum.LovC.InRange"], Codes(endOnly));
    }

    private static void Seed(String lovCode, String name, String type, DateTime createTime, String source = "MANUAL")
    {
        LovStore.SaveDef(new LovDefModel
        {
            LovCode = lovCode,
            Name = name,
            Type = type,
            Source = source,
        });

        var entity = Parameter.FindByUserIdAndCategoryAndName(0, "Lov.Def", lovCode);
        Assert.NotNull(entity);
        entity!.CreateTime = createTime;
        entity.Save();
    }

    private static LovController CreateController(String query)
    {
        var http = new DefaultHttpContext();
        if (!query.IsNullOrEmpty()) http.Request.QueryString = new QueryString(query);
        NewLife.Web.HttpContext.Configure(new HttpContextAccessor { HttpContext = http });

        return new LovController
        {
            ControllerContext = new ControllerContext { HttpContext = http, RouteData = new RouteData() },
        };
    }

    private static List<String> Codes(ApiListResponse<Object> response)
        => response.Data
            .Select(e => e.GetType().GetProperty("lovCode")?.GetValue(e)?.ToString() ?? "")
            .ToList();
}
