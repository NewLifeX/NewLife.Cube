using System.Text.Json;

namespace NewLife.Cube.SmartPage.Areas.SmartPage.Controllers;

internal static class SmartPageApiHelper
{
    public static String? GetString(JsonElement body, String name)
    {
        if (body.ValueKind != JsonValueKind.Object) return null;
        foreach (var item in body.EnumerateObject())
        {
            if (item.Name.EqualIgnoreCase(name))
                return item.Value.ValueKind == JsonValueKind.String ? item.Value.GetString() : null;
        }
        return null;
    }

    public static Int32 GetInt(JsonElement body, String name, Int32 defaultValue = 0)
    {
        if (body.ValueKind != JsonValueKind.Object) return defaultValue;
        foreach (var item in body.EnumerateObject())
        {
            if (!item.Name.EqualIgnoreCase(name)) continue;
            if (item.Value.ValueKind == JsonValueKind.Number && item.Value.TryGetInt32(out var v)) return v;
            if (item.Value.ValueKind == JsonValueKind.String && Int32.TryParse(item.Value.GetString(), out var sv)) return sv;
        }
        return defaultValue;
    }

    public static List<String>? GetStringArray(JsonElement body, String name)
    {
        if (body.ValueKind != JsonValueKind.Object) return null;
        foreach (var item in body.EnumerateObject())
        {
            if (!item.Name.EqualIgnoreCase(name)) continue;
            if (item.Value.ValueKind != JsonValueKind.Array) return null;
            var list = new List<String>();
            foreach (var sub in item.Value.EnumerateArray())
            {
                if (sub.ValueKind == JsonValueKind.String && !sub.GetString().IsNullOrWhiteSpace()) list.Add(sub.GetString()!);
            }
            return list;
        }
        return null;
    }
}
