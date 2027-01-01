using System;
using System.Linq;
using NewLife.Cube.DataStudio.Entity;
using XCode.DataAccessLayer;
using Xunit;

namespace NewLife.Cube.Tests.DataStudio;

/// <summary>数据工坊元数据表与魔方历史同名表隔离回归</summary>
[Collection("DataStudio")]
public class DataStudioTableIsolationTests
{
    private readonly DataStudioTestFixture _fx;

    /// <summary>创建测试</summary>
    /// <param name="fx">数据工坊测试夹具</param>
    public DataStudioTableIsolationTests(DataStudioTestFixture fx) => _fx = fx;

    /// <summary>旧版魔方也有同名元数据表，数据工坊必须使用独立物理表，不能读取或合并历史记录</summary>
    [Fact(DisplayName = "元数据表：与魔方历史同名表隔离共存")]
    public void LegacyMetadataTables_AreIsolated()
    {
        Assert.Equal("StudioDatabase", StudioDatabase.Meta.Table.TableName);
        Assert.Equal("StudioTable", StudioTable.Meta.Table.TableName);
        Assert.Equal("StudioColumn", StudioColumn.Meta.Table.TableName);

        Assert.Null(StudioTable.FindByName("LegacyEntity"));
        Assert.Equal(2, StudioTable.FindAll().Count);
        Assert.Single(StudioDatabase.FindAll());
        Assert.DoesNotContain(StudioColumn.FindAllByTableId(_fx.Orders.Id), e => e.Name == "LegacyField");

        // 历史表及数据保持原样，未被数据工坊迁移或清空
        var legacy = DAL.Create("Cube").ExecuteScalar<Int32>("Select Count(*) From ModelTable Where Name='LegacyEntity'");
        Assert.Equal(1, legacy);
    }
}
