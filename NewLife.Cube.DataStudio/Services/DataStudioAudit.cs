using System.Text.Encodings.Web;
using System.Text.Json;
using NewLife.Cube.DataStudio.Entity;
using NewLife.Log;
using NewLife.Model;
using XCode.Membership;

namespace NewLife.Cube.DataStudio.Services;

/// <summary>数据工坊统一审计入口。数据写入、元数据同步、AI 建议接受与 DDL 审批都记录字段级前后值</summary>
public static class DataStudioAudit
{
    private static readonly JsonSerializerOptions _jsonOptions = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        WriteIndented = false,
    };

    /// <summary>写一条数据工坊审计日志</summary>
    /// <param name="action">动作</param>
    /// <param name="category">类别。如 Data、Metadata、Ai、Ddl</param>
    /// <param name="linkId">关联编号</param>
    /// <param name="before">修改前数据</param>
    /// <param name="after">修改后数据</param>
    /// <param name="user">操作人</param>
    /// <param name="ip">来源地址</param>
    /// <param name="remark">备注</param>
    public static void Write(String action, String category, Int64 linkId, Object? before, Object? after, IManageUser? user, String? ip = null, String? remark = null)
    {
        var payload = new Dictionary<String, Object?>
        {
            ["category"] = category,
            ["action"] = action,
            ["linkId"] = linkId,
            ["before"] = before,
            ["after"] = after,
            ["remark"] = remark,
        };
        var json = JsonSerializer.Serialize(payload, _jsonOptions);
        if (json.Length > 4000) json = json[..4000];

        try
        {
            var log = new XCode.Membership.Log
            {
                Category = category,
                Action = action,
                LinkId = linkId,
                Success = true,
                Remark = json,
                CreateUser = user?.Name,
                CreateIP = ip,
                CreateTime = DateTime.Now,
            };
            log.Insert();
        }
        catch (Exception ex)
        {
            // 审计写入失败不能阻断业务，但必须留下可检索的告警
            XTrace.WriteLine("[DataStudio] Audit write failed ({0}/{1}#{2}): {3}", category, action, linkId, ex.GetTrue().Message);
        }
    }
}
