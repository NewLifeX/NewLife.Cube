using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using NewLife.Cube.DataStudio.Entity;
using NewLife.Cube.DataStudio.Models;
using NewLife.Cube.DataStudio.Services;
using NewLife.Remoting;
using XCode.DataAccessLayer;
using XCode.Membership;

namespace NewLife.Cube.DataStudio.Areas.DataStudio.Controllers;

/// <summary>数据连接管理</summary>
[Area("DataStudio")]
[Menu(84, true, Icon = "DataBoard", LastUpdate = "20271231")]
public class StudioDatabaseController : EntityController<StudioDatabase>
{
    static StudioDatabaseController()
    {
        // 连接是重要元数据，保存字段级修改审计；连接串字段已标记为密码并自动脱敏
        LogOnChange = true;
    }

    /// <summary>删除前校验是否仍被数据表引用</summary>
    /// <param name="entity">数据连接元数据</param>
    /// <returns>受影响行数</returns>
    protected override Int32 OnDelete(StudioDatabase entity)
    {
        var tables = StudioTable.FindAllByDatabaseId(entity.Id);
        if (tables.Count > 0)
            throw new ApiException(409, String.Format("Database connection [{0}] is referenced by {1} data table(s). Delete or move the tables first.", entity.Name, tables.Count));

        return base.OnDelete(entity);
    }

    /// <summary>测试数据连接是否可用。只执行一次轻量探测，不修改配置</summary>
    /// <param name="id">数据连接编号</param>
    /// <returns>测试结果</returns>
    [HttpPost("/api/[area]/[controller]/{id:int}/test")]
    [EntityAuthorize(PermissionFlags.Detail)]
    public ApiResponse<DataStudioConnectionTestResult> Test(Int32 id)
    {
        var entity = StudioDatabase.FindById(id) ?? throw new ApiException(404, "Database connection was not found.");
        var stopwatch = Stopwatch.StartNew();
        try
        {
            var dal = DataStudioConnectionResolver.Resolve(entity);
            var sql = dal.DbType == DatabaseType.Oracle ? "SELECT 1 FROM DUAL" : "SELECT 1";
            dal.ExecuteScalar<Int32>(sql);

            return new ApiResponse<DataStudioConnectionTestResult>
            {
                Code = 0,
                Data = new DataStudioConnectionTestResult { Success = true, ElapsedMs = stopwatch.ElapsedMilliseconds },
            };
        }
        catch (Exception ex)
        {
            return new ApiResponse<DataStudioConnectionTestResult>
            {
                Code = 0,
                Data = new DataStudioConnectionTestResult
                {
                    Success = false,
                    ElapsedMs = stopwatch.ElapsedMilliseconds,
                    Message = ex.GetTrue().Message,
                },
            };
        }
    }
}
