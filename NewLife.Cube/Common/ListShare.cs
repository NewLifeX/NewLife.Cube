using NewLife.Cube.Entity;
using NewLife.Security;
using XCode.Membership;

namespace NewLife.Cube;

/// <summary>当前列表的限时分享。范围只含查询条件，登录令牌不进入链接</summary>
public static class ListShare
{
    /// <summary>分享创建时的租户。只用于还原分享者的数据范围，不作为列表筛选字段</summary>
    public const String TenantKey = "shareTenant";

    /// <summary>这些参数是凭据或动作名，不能写进分享范围</summary>
    static readonly HashSet<String> CredentialKeys = new(StringComparer.OrdinalIgnoreCase)
    {
        "token", "access_token", "refresh_token", "authorization", "bearer", "share", "act", TenantKey,
    };

    /// <summary>用区域、控制器和当前查询拼出锁定范围。空值、下划线内部参数和凭据参数会被丢掉</summary>
    /// <param name="area">区域名，可空</param>
    /// <param name="controller">控制器名</param>
    /// <param name="query">当前请求参数</param>
    /// <returns>形如 /Admin/User?q=abc 的路径</returns>
    public static String BuildScopeUrl(String area, String controller, IEnumerable<KeyValuePair<String, String>> query)
    {
        if (controller.IsNullOrEmpty()) throw new ArgumentNullException(nameof(controller));

        var path = area.IsNullOrEmpty() ? $"/{controller}" : $"/{area}/{controller}";
        if (query == null) return path;

        var pairs = query
            .Where(e => !e.Key.IsNullOrEmpty() && !e.Key.StartsWith("_") && !CredentialKeys.Contains(e.Key) && !e.Value.IsNullOrEmpty())
            .OrderBy(e => e.Key, StringComparer.OrdinalIgnoreCase)
            .Select(e => $"{Uri.EscapeDataString(e.Key)}={Uri.EscapeDataString(e.Value)}");
        var qs = String.Join("&", pairs);
        return qs.Length == 0 ? path : path + "?" + qs;
    }

    /// <summary>在范围地址上附上分享凭据。这是给接收者打开的页面地址，不是登录令牌</summary>
    /// <param name="scopeUrl">BuildScopeUrl 的结果</param>
    /// <param name="shareToken">分享凭据</param>
    /// <returns>带 token 参数的页面路径</returns>
    /// <remarks>
    /// 参数名统一为 <c>token</c>，与其它场合的令牌验证保持同一口径。
    /// 租户范围只记在服务端令牌的 Url 里，不进链接——接收者既不该看到、也无权改。
    /// </remarks>
    public static String BuildPageLink(String scopeUrl, String shareToken)
    {
        if (scopeUrl.IsNullOrEmpty()) throw new ArgumentNullException(nameof(scopeUrl));
        if (shareToken.IsNullOrEmpty()) throw new ArgumentNullException(nameof(shareToken));

        var visible = StripTenant(scopeUrl);
        var sep = visible.Contains('?') ? "&" : "?";
        return visible + sep + "token=" + Uri.EscapeDataString(shareToken);
    }

    /// <summary>分享范围是否只锁定在指定控制器</summary>
    /// <param name="scopeUrl">令牌上保存的地址</param>
    /// <param name="area">当前区域</param>
    /// <param name="controller">当前控制器</param>
    /// <returns>路径一致时为 true</returns>
    public static Boolean Matches(String scopeUrl, String area, String controller)
    {
        if (scopeUrl.IsNullOrEmpty() || controller.IsNullOrEmpty()) return false;

        var path = scopeUrl;
        var q = path.IndexOf('?');
        if (q >= 0) path = path.Substring(0, q);
        var expected = area.IsNullOrEmpty() ? $"/{controller}" : $"/{area}/{controller}";
        return path.TrimEnd('/').EqualIgnoreCase(expected.TrimEnd('/'));
    }

    /// <summary>从分享范围里取出查询条件，供只读列表复用</summary>
    /// <param name="scopeUrl">令牌上保存的地址</param>
    /// <returns>查询参数。没有查询时为空字典</returns>
    public static Dictionary<String, String> ParseQuery(String scopeUrl)
    {
        var nv = new Dictionary<String, String>(StringComparer.OrdinalIgnoreCase);
        if (scopeUrl.IsNullOrEmpty()) return nv;

        var q = scopeUrl.IndexOf('?');
        if (q < 0 || q >= scopeUrl.Length - 1) return nv;

        foreach (var part in scopeUrl.Substring(q + 1).Split('&'))
        {
            if (part.IsNullOrEmpty()) continue;
            var eq = part.IndexOf('=');
            var key = Uri.UnescapeDataString(eq < 0 ? part : part.Substring(0, eq));
            var value = eq < 0 ? "" : Uri.UnescapeDataString(part.Substring(eq + 1));
            if (key.IsNullOrEmpty() || CredentialKeys.Contains(key)) continue;
            nv[key] = value;
        }
        return nv;
    }

    /// <summary>确定写入分享范围的租户。没有租户上下文时不能写成 0，0 是不过滤的管理后台</summary>
    /// <param name="hasContext">已经进入租户或管理后台。CurrentId 在没有上下文时也是 0，不能拿它判断</param>
    /// <param name="currentTenantId">上下文里的租户编号。大于 0 是租户，0 是明确的管理后台</param>
    /// <param name="tenantId">要写入的租户编号</param>
    /// <returns>可以写入时为 true</returns>
    public static Boolean TryFreezeTenant(Boolean hasContext, Int32 currentTenantId, out Int32 tenantId)
    {
        if (hasContext && currentTenantId >= 0)
        {
            tenantId = currentTenantId;
            return true;
        }

        tenantId = -1;
        return false;
    }

    /// <summary>把分享时的租户记进范围。0 是管理后台，大于 0 是具体租户</summary>
    /// <param name="scopeUrl">锁定范围</param>
    /// <param name="tenantId">分享者当时的租户编号</param>
    /// <returns>带 shareTenant 的范围</returns>
    public static String AppendTenant(String scopeUrl, Int32 tenantId)
    {
        if (scopeUrl.IsNullOrEmpty()) throw new ArgumentNullException(nameof(scopeUrl));
        if (tenantId < 0) return scopeUrl;

        var sep = scopeUrl.Contains('?') ? "&" : "?";
        return scopeUrl + sep + TenantKey + "=" + tenantId;
    }

    /// <summary>读取分享范围里记录的租户。没有记录时返回 false</summary>
    /// <param name="scopeUrl">令牌上保存的地址</param>
    /// <param name="tenantId">租户编号</param>
    /// <returns>范围里有合法 shareTenant 时为 true</returns>
    public static Boolean TryReadTenant(String scopeUrl, out Int32 tenantId)
    {
        tenantId = -1;
        if (scopeUrl.IsNullOrEmpty()) return false;

        var q = scopeUrl.IndexOf('?');
        if (q < 0 || q >= scopeUrl.Length - 1) return false;

        foreach (var part in scopeUrl.Substring(q + 1).Split('&'))
        {
            var eq = part.IndexOf('=');
            var key = Uri.UnescapeDataString(eq < 0 ? part : part.Substring(0, eq));
            if (!key.EqualIgnoreCase(TenantKey)) continue;
            var value = eq < 0 ? "" : Uri.UnescapeDataString(part.Substring(eq + 1));
            if (!Int32.TryParse(value, out tenantId) || tenantId < 0) return false;
            return true;
        }
        return false;
    }

    /// <summary>去掉范围里的租户标记。租户只留在令牌里，不暴露给接收者</summary>
    /// <param name="scopeUrl">锁定范围</param>
    /// <returns>不含 shareTenant 的地址</returns>
    static String StripTenant(String scopeUrl)
    {
        var q = scopeUrl.IndexOf('?');
        if (q < 0 || q >= scopeUrl.Length - 1) return scopeUrl;

        var path = scopeUrl.Substring(0, q);
        var parts = scopeUrl.Substring(q + 1).Split('&')
            .Where(e =>
            {
                var eq = e.IndexOf('=');
                var key = Uri.UnescapeDataString(eq < 0 ? e : e.Substring(0, eq));
                return !key.EqualIgnoreCase(TenantKey);
            })
            .ToArray();
        return parts.Length == 0 ? path : path + "?" + String.Join("&", parts);
    }

    /// <summary>是否列表分享令牌。登录令牌不写 Url，不能被分享撤销停掉</summary>
    /// <param name="token">用户令牌</param>
    /// <returns>Url 是站内页面路径时为 true</returns>
    public static Boolean IsShareToken(UserToken token)
    {
        if (token == null || token.Url.IsNullOrEmpty() || !token.Url.StartsWith('/')) return false;
        var path = token.Url;
        var q = path.IndexOf('?');
        if (q >= 0) path = path.Substring(0, q);
        var parts = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length is 1 or 2;
    }

    /// <summary>为当前用户创建或延长一条分享令牌。同一范围复用原令牌</summary>
    /// <param name="userId">分享者编号</param>
    /// <param name="scopeUrl">锁定范围</param>
    /// <param name="expireSeconds">有效秒数，小于等于 0 时用 7200</param>
    /// <returns>已保存的令牌</returns>
    public static UserToken Upsert(Int32 userId, String scopeUrl, Int32 expireSeconds)
    {
        if (userId <= 0) throw new ArgumentOutOfRangeException(nameof(userId));
        if (scopeUrl.IsNullOrEmpty()) throw new ArgumentNullException(nameof(scopeUrl));

        var list = UserToken.FindAllByUserId(userId);
        var ut = list.FirstOrDefault(e => e.Url.EqualIgnoreCase(scopeUrl));
        ut ??= new UserToken { UserId = userId, Url = scopeUrl };
        if (ut.Token.IsNullOrEmpty()) ut.Token = Rand.NextString(8);
        ut.Enable = true;
        ut.Expire = DateTime.Now.AddSeconds(expireSeconds > 0 ? expireSeconds : 7200);
        ut.Save();
        return ut;
    }

    /// <summary>停用属于指定用户的分享令牌。别人的令牌不会被改掉</summary>
    /// <param name="userId">当前用户编号</param>
    /// <param name="token">分享凭据</param>
    /// <returns>停用成功为 true；令牌不存在或不属于该用户为 false</returns>
    public static Boolean Revoke(Int32 userId, String token)
    {
        if (userId <= 0 || token.IsNullOrEmpty()) return false;

        var ut = UserToken.FindByToken(token);
        if (ut == null || ut.UserId != userId || !IsShareToken(ut)) return false;

        ut.Enable = false;
        ut.Update();
        return true;
    }
}

/// <summary>撤销分享的请求体。凭据放在正文里，避免进入 URL</summary>
public class ShareRevokeRequest
{
    /// <summary>分享凭据</summary>
    public String Token { get; set; }
}
