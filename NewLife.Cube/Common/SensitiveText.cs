namespace NewLife.Cube;

/// <summary>服务器信息里的敏感值脱敏。按名称判断，不改普通配置项</summary>
public static class SensitiveText
{
    /// <summary>名称是否像凭据、令牌或机器标识</summary>
    /// <param name="name">字段名或请求头名</param>
    /// <returns>需要脱敏时为 true</returns>
    public static Boolean IsSensitiveName(String name)
    {
        if (name.IsNullOrEmpty()) return false;

        var n = name.ToLowerInvariant();
        return n.Contains("token")
            || n.Contains("password")
            || n.Contains("secret")
            || n.Contains("cookie")
            || n.Contains("authorization")
            || n.Contains("pwd")
            || n.Contains("machineid")
            || n.Contains("connectionstring");
    }

    /// <summary>敏感值保留首尾各 2 个字符，其余用星号代替。短值整段替换</summary>
    /// <param name="name">字段名</param>
    /// <param name="value">原始值</param>
    /// <returns>可展示的文本</returns>
    public static String Mask(String name, String value)
    {
        if (value.IsNullOrEmpty() || !IsSensitiveName(name)) return value ?? "";
        if (value.Length <= 4) return "****";
        return value[..2] + "****" + value[^2..];
    }
}
