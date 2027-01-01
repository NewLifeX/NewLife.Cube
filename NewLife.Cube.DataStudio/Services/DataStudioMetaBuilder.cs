using System.Collections;
using System.Globalization;
using System.Text.Json;
using NewLife.Cube.DataStudio.Entity;
using NewLife.Model;
using XCode.Membership;

namespace NewLife.Cube.DataStudio.Services;

/// <summary>标准数据工坊元数据构建器。输出与实体控制器 /meta 同构的字段与页面设置</summary>
public static class DataStudioMetaBuilder
{
    /// <summary>构建标准数据表 /meta</summary>
    /// <param name="table">数据表元数据</param>
    /// <param name="columns">字段元数据</param>
    /// <param name="user">当前用户</param>
    /// <param name="menu">资源菜单</param>
    /// <param name="canAdd">允许新增</param>
    /// <param name="canUpdate">允许修改</param>
    /// <param name="canDelete">允许删除</param>
    /// <returns>与官方 Vue 对齐的元数据字典</returns>
    public static Dictionary<String, Object?> Build(StudioTable table, IList<StudioColumn> columns, IManageUser? user, IMenu? menu, Boolean canAdd, Boolean canUpdate, Boolean canDelete)
    {
        var enabled = columns.Where(e => e.Enable).OrderBy(e => e.Sort).ThenBy(e => e.Id).ToList();
        var primary = columns.FirstOrDefault(e => e.PrimaryKey);
        var viewSensitive = DataStudioAuth.CanViewSensitive(user);

        var list = new List<Dictionary<String, Object?>>();
        if (primary != null)
        {
            var field = BuildField(primary, false, viewSensitive);
            if (!primary.ShowInList || !primary.Enable) field["visible"] = false;
            list.Add(field);
        }
        foreach (var column in enabled)
        {
            if (column.PrimaryKey || !column.ShowInList) continue;
            list.Add(BuildField(column, false, viewSensitive));
        }

        var search = new List<Dictionary<String, Object?>>();
        var searchColumns = enabled.Where(e => e.ShowInSearch && !e.Sensitive).ToList();
        var timeColumn = searchColumns.FirstOrDefault(e => IsDateTime(e.DataType));
        foreach (var column in searchColumns)
        {
            if (column == timeColumn) continue;
            search.Add(BuildField(column, false, viewSensitive, true));
        }
        if (timeColumn != null)
        {
            search.Add(new Dictionary<String, Object?>
            {
                ["kind"] = "range",
                ["name"] = "dtStart",
                ["end"] = "dtEnd",
                ["field"] = timeColumn.Name,
                ["queryName"] = "dtStart",
                ["displayName"] = timeColumn.DisplayName ?? timeColumn.Name,
                ["typeName"] = "DateTime",
                ["itemType"] = "Date",
            });
        }
        if (searchColumns.Any(e => IsString(e.DataType)))
        {
            search.Insert(0, new Dictionary<String, Object?>
            {
                ["kind"] = "keyword",
                ["name"] = "q",
                ["queryName"] = "q",
                ["displayName"] = "Keyword",
                ["typeName"] = "String",
            });
        }

        var form = enabled.Where(e => e.ShowInEditForm && !e.PrimaryKey).Select(e => BuildField(e, true, viewSensitive)).ToList();
        var add = enabled.Where(e => e.ShowInAddForm && !e.PrimaryKey).Select(e => BuildField(e, true, viewSensitive)).ToList();
        var detail = enabled.Where(e => e.ShowInDetailForm).Select(e => BuildField(e, false, viewSensitive)).ToList();
        if (primary != null && detail.All(e => !String.Equals(e["name"] as String, primary.Name, StringComparison.OrdinalIgnoreCase)))
        {
            var key = BuildField(primary, false, viewSensitive);
            key["readOnly"] = true;
            detail.Insert(0, key);
        }

        var setting = new Dictionary<String, Object?>
        {
            ["navView"] = "default",
            ["enableNavbar"] = true,
            ["enableToolbar"] = true,
            ["enableAdd"] = canAdd,
            ["enableSelect"] = canUpdate || canDelete,
            ["enableFooter"] = true,
            ["isReadOnly"] = !canUpdate && !canDelete,
            ["enableTableDoubleClick"] = true,
            ["orderByKey"] = false,
            ["doubleDelete"] = true,
            ["tree"] = false,
            ["develop"] = false,
            ["isSystem"] = DataStudioAuth.IsSystemAdmin(user),
            ["menuId"] = menu?.Id ?? 0,
            ["requiredPermissions"] = new Dictionary<String, Object?>
            {
                ["add"] = (Int32)PermissionFlags.Insert,
                ["update"] = (Int32)PermissionFlags.Update,
                ["delete"] = (Int32)PermissionFlags.Delete,
            },
        };

        return new Dictionary<String, Object?>
        {
            ["entity"] = new Dictionary<String, Object?>
            {
                ["name"] = table.Name,
                ["displayName"] = table.DisplayName ?? table.Name,
                ["primaryKey"] = primary?.Name ?? "Id",
            },
            ["setting"] = setting,
            ["list"] = list,
            ["form"] = form,
            ["add"] = add,
            ["detail"] = detail,
            ["search"] = search,
        };
    }

    /// <summary>构建单个字段字典</summary>
    /// <param name="column">字段元数据</param>
    /// <param name="form">是否表单字段（输出 required）</param>
    /// <param name="viewSensitive">是否允许查看敏感字段</param>
    /// <param name="search">是否搜索字段</param>
    /// <returns>字段字典</returns>
    public static Dictionary<String, Object?> BuildField(StudioColumn column, Boolean form, Boolean viewSensitive, Boolean search = false)
    {
        var typeName = NormalizeType(column.DataType);
        var name = column.Name;
        var dic = new Dictionary<String, Object?>
        {
            ["name"] = name,
            ["queryName"] = ToCamelCase(name),
            ["displayName"] = column.DisplayName ?? name,
            ["typeName"] = typeName,
        };
        if (!column.Description.IsNullOrEmpty()) dic["description"] = column.Description;
        if (!column.ItemType.IsNullOrEmpty()) dic["itemType"] = column.ItemType;
        if (column.Length > 0) dic["length"] = column.Length;
        if (column.Nullable) dic["nullable"] = true;
        if (column.PrimaryKey)
        {
            dic["primaryKey"] = true;
            dic["readOnly"] = true;
        }
        if (column.IsReadOnly || column.Sensitive && !viewSensitive) dic["readOnly"] = true;
        if (form && column.IsRequired) dic["required"] = true;
        if (!search && column.ShowInList)
        {
            if (!column.HeaderText.IsNullOrEmpty()) dic["header"] = column.HeaderText;
            if (!column.HeaderTitle.IsNullOrEmpty()) dic["headerTitle"] = column.HeaderTitle;
            if (!column.CellText.IsNullOrEmpty()) dic["text"] = column.CellText;
            if (!column.CellTitle.IsNullOrEmpty()) dic["title"] = column.CellTitle;
            if (!column.CellUrl.IsNullOrEmpty()) dic["url"] = column.CellUrl;
            if (!column.DataAction.IsNullOrEmpty()) dic["dataAction"] = column.DataAction;
            if (!column.Width.IsNullOrEmpty()) dic["width"] = column.Width;
        }
        var ds = ParseDataSource(column.DataSource);
        if (ds != null && ds.Count > 0) dic["dataSource"] = ds;
        return dic;
    }

    /// <summary>把数据库类型名归一为前端可识别的 CLR 类型名</summary>
    /// <param name="dataType">数据库类型名</param>
    /// <returns>CLR 类型名</returns>
    public static String NormalizeType(String? dataType)
    {
        if (dataType.IsNullOrEmpty()) return "String";
        var s = dataType.Trim().ToLowerInvariant();
        var p = s.IndexOf('(');
        if (p > 0) s = s[..p].Trim();
        if (s.Contains("bigint") || s is "int64" or "long") return "Int64";
        if (s.Contains("smallint") || s == "int16") return "Int16";
        if (s.Contains("tinyint") || s == "byte") return "Byte";
        if (s.Contains("int") || s == "serial" || s == "integer") return "Int32";
        if (s is "bit" or "bool" or "boolean") return "Boolean";
        if (s.StartsWith("decimal") || s.StartsWith("numeric") || s.StartsWith("money") || s == "number") return "Decimal";
        if (s is "real" or "float" or "double" or "double precision") return "Double";
        if (s.StartsWith("date") || s.StartsWith("time") || s.StartsWith("timestamp")) return "DateTime";
        if (s is "uniqueidentifier" or "guid" or "uuid") return "Guid";
        if (s.StartsWith("binary") || s.StartsWith("varbinary") || s.StartsWith("blob") || s.StartsWith("bytea")) return "Byte[]";
        return "String";
    }

    /// <summary>解析字段数据源，支持 JSON 对象或 key=value 逗号串</summary>
    /// <param name="source">数据源文本</param>
    /// <returns>数据源字典；无法解析返回 null</returns>
    public static Dictionary<String, String>? ParseDataSource(String? source)
    {
        if (source.IsNullOrWhiteSpace()) return null;
        var text = source.Trim();
        try
        {
            if (text.StartsWith("{"))
            {
                var dic = JsonSerializer.Deserialize<Dictionary<String, Object>>(text);
                if (dic == null) return null;
                var rs = new Dictionary<String, String>();
                foreach (var item in dic) rs[item.Key] = item.Value?.ToString() ?? "";
                return rs;
            }
        }
        catch
        {
            return null;
        }

        if (!text.Contains('=') && !text.Contains(':')) return null;
        var result = new Dictionary<String, String>();
        foreach (var part in text.Split([',', ';', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var p = part.IndexOf('=');
            if (p < 0) p = part.IndexOf(':');
            if (p <= 0) continue;
            result[part[..p].Trim()] = part[(p + 1)..].Trim();
        }
        return result.Count > 0 ? result : null;
    }

    private static Boolean IsDateTime(String? type) => NormalizeType(type) == "DateTime";

    private static Boolean IsString(String? type) => NormalizeType(type) == "String";

    private static String ToCamelCase(String name)
    {
        if (name.IsNullOrEmpty()) return name;
        return Char.ToLowerInvariant(name[0]) + name[1..];
    }
}
