using System.Reflection;
using System.Text.Json;

namespace NewLife.Cube.Areas.Admin.Models;

/// <summary>用户资料兼容转换</summary>
/// <remarks>
/// 6.16 起内置实体字段统一 Id 命名，<c>UserInfo</c> 的 <c>RoleID/DepartmentID/UpdateUserID</c>
/// 改为 <c>RoleId/DepartmentId/UpdateUserId</c>。旧版客户端仍按 <c>roleID/departmentID/updateUserID</c> 读取，
/// 这里在保留新字段的同时补齐旧字段名（属性名大小写不敏感，不能在 DTO 上直接加同义属性，否则命名冲突）。
/// </remarks>
public static class UserInfoCompat
{
    private static readonly PropertyInfo[] _properties = typeof(UserInfo).GetProperties(BindingFlags.Instance | BindingFlags.Public);

    /// <summary>转为 camelCase 键字典，并补齐旧版字段名</summary>
    /// <param name="info">用户资料</param>
    /// <returns>含新旧字段名的字典，可直接交给 <c>Json()</c> 序列化</returns>
    public static IDictionary<String, Object?> ToCompatDictionary(this UserInfo info)
    {
        var dic = new Dictionary<String, Object?>();
        foreach (var pi in _properties)
        {
            if (!pi.CanRead) continue;

            var name = JsonNamingPolicy.CamelCase.ConvertName(pi.Name);
            dic[name] = pi.GetValue(info);
        }

        // 旧版字段名。字典键按 Ordinal 区分大小写，与新字段共存
        dic["roleID"] = info.RoleId;
        dic["departmentID"] = info.DepartmentId;
        dic["updateUserID"] = info.UpdateUserId;

        return dic;
    }
}
