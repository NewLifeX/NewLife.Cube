using System;
using System.Linq;
using NewLife.Cube.SmartPage.Entity;
using XCode.DataAccessLayer;
using Xunit;

namespace NewLife.Cube.Tests.SmartPage;

/// <summary>智页元数据表与魔方历史同名表隔离回归</summary>
[Collection("SmartPage")]
public class SmartPageTableIsolationTests
{
    private readonly SmartPageTestFixture _fx;

    /// <summary>创建测试</summary>
    /// <param name="fx">智页测试夹具</param>
    public SmartPageTableIsolationTests(SmartPageTestFixture fx) => _fx = fx;

    /// <summary>旧版魔方也有同名元数据表，智页必须使用独立物理表，不能读取或合并历史记录</summary>
    [Fact(DisplayName = "元数据表：与魔方历史同名表隔离共存")]
    public void LegacyMetadataTables_AreIsolated()
    {
        Assert.Equal("SmartPageDatabase", ModelDatabase.Meta.Table.TableName);
        Assert.Equal("SmartPageTable", ModelTable.Meta.Table.TableName);
        Assert.Equal("SmartPageColumn", ModelColumn.Meta.Table.TableName);

        Assert.Null(ModelTable.FindByName("LegacyEntity"));
        Assert.Equal(2, ModelTable.FindAll().Count);
        Assert.Single(ModelDatabase.FindAll());
        Assert.DoesNotContain(ModelColumn.FindAllByTableId(_fx.Orders.Id), e => e.Name == "LegacyField");

        // 历史表及数据保持原样，未被智页迁移或清空
        var legacy = DAL.Create("Cube").ExecuteScalar<Int32>("Select Count(*) From ModelTable Where Name='LegacyEntity'");
        Assert.Equal(1, legacy);
    }
}
