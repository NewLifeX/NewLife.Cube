using NewLife.Data;
using XCode;
using XCode.Configuration;
using System.Runtime.Serialization;
using System.Web.Script.Serialization;
using System.Xml.Serialization;

namespace NewLife.Cube.Entity;

/// <summary>用户在线</summary>
public partial class UserOnline : Entity<UserOnline>
{

    #region 对象操作
    static UserOnline()
    {
        // 累加字段，生成 Update xx Set Count=Count+1234 Where xxx
        var df = Meta.Factory.AdditionalFields;
        df.Add(__.Times);
        //df.Add(__.OnlineTime);

        var sc = Meta.SingleCache;
        if (sc.Expire < 20 * 60) sc.Expire = 20 * 60;
        sc.FindSlaveKeyMethod = k => Find(__.SessionId, k);
        sc.GetSlaveKeyMethod = e => e.SessionId;

        // 过滤器 UserFilter、TimeFilter、IPFilter
        Meta.Filters.Add<TimeFilter>();
        Meta.Filters.Add<IPFilter>();
    }

    /// <summary>验证并修补数据，通过抛出异常的方式提示验证失败。</summary>
    /// <param name="isNew">是否插入</param>
    public override void Valid(Boolean isNew)
    {
        // 如果没有脏数据，则不需要进行任何处理
        if (!HasDirty) return;

        // 截取长度
        //CutField(_.Status, _.Page, _.Platform, _.OS, _.Device, _.Brower, _.NetType);
        this.TrimExtraLong(__.Status, __.Page, __.Platform, __.OS, __.Device, __.Brower, __.NetType, __.Referer, __.AppId, __.AppVersion, __.AppPlatform);

        // 建议先调用基类方法，基类方法会做一些统一处理
        base.Valid(isNew);
    }

    //void CutField(params FieldItem[] fields)
    //{
    //    foreach (var field in fields)
    //    {
    //        var len = field.Length;
    //        if (len > 0 && field.Type == typeof(String))
    //        {
    //            var str = this[field.Name] as String;
    //            if (!str.IsNullOrEmpty() && str.Length > len)
    //            {
    //                str = str[..len];
    //                SetItem(field.Name, str);
    //            }
    //        }
    //    }
    //}
    #endregion

    #region 扩展属性
    /// <summary>客户端。平台可读名称与版本，用于在线列表展示</summary>
    public String ClientName
    {
        get
        {
            var platform = AppPlatform;
            if (platform.IsNullOrEmpty()) return null;

            var name = platform.ToLowerInvariant() switch
            {
                "mp-weixin" => L.T("Mini program"),
                "app" => L.T("App"),
                "web" => L.T("Web"),
                _ => platform,
            };

            return AppVersion.IsNullOrEmpty() ? name : $"{name} {AppVersion}";
        }
    }
    #endregion

    #region 扩展查询
    /// <summary>根据会话查找</summary>
    /// <param name="sessionId">会话</param>
    /// <param name="cache">是否从缓存查询</param>
    /// <returns>实体列表</returns>
    public static UserOnline FindBySessionId(String sessionId, Boolean cache = true)
    {
        if (sessionId.IsNullOrEmpty()) return null;

        if (cache)
        {
            //// 实体缓存
            //if (Meta.Session.Count < 1000) return Meta.Cache.Find(e => e.SessionId.EqualIgnoreCase(sessionId));

            return Meta.SingleCache.GetItemWithSlaveKey(sessionId) as UserOnline;
        }

        return Find(_.SessionId == sessionId);
    }

    /// <summary>查找指定用户中仍有在线会话的用户编号</summary>
    /// <param name="userIds">待检查的用户编号集合</param>
    /// <returns>仍有在线会话的用户编号</returns>
    public static ISet<Int32> FindOnlineUserIds(IEnumerable<Int32> userIds) => FindOnlineUserIds(userIds, DateTime.MinValue);

    /// <summary>查找指定用户中在指定时间后仍有在线会话的用户编号</summary>
    /// <param name="userIds">待检查的用户编号集合</param>
    /// <param name="since">会话更新时间下限，早于该时间的会话不算活跃</param>
    /// <returns>仍有活跃会话的用户编号</returns>
    public static ISet<Int32> FindOnlineUserIds(IEnumerable<Int32> userIds, DateTime since)
    {
        var set = new HashSet<Int32>();
        if (userIds == null) return set;

        // 分批查询，避免单个 In 条件参数过多
        foreach (var ids in userIds.Chunk(500))
        {
            var exp = _.UserId.In(ids);
            if (since > DateTime.MinValue) exp &= _.UpdateTime >= since;
            var list = FindAll(exp, null, __.UserId, 0, 0);
            foreach (var item in list) set.Add(item.UserId);
        }

        return set;
    }

    #endregion

    #region 高级查询
    /// <summary>高级查询</summary>
    /// <param name="userId">用户</param>
    /// <param name="sessionId">会话。Web的SessionId或Server的会话编号</param>
    /// <param name="start">创建时间开始</param>
    /// <param name="end">创建时间结束</param>
    /// <param name="key">关键字</param>
    /// <param name="page">分页参数信息。可携带统计和数据权限扩展查询等信息</param>
    /// <returns>实体列表</returns>
    public static IList<UserOnline> Search(Int32 userId, String sessionId, DateTime start, DateTime end, String key, PageParameter page)
        => Search(userId, sessionId, -1, null, start, end, key, page);

    /// <summary>高级查询</summary>
    /// <param name="userId">用户</param>
    /// <param name="sessionId">会话。Web的SessionId或Server的会话编号</param>
    /// <param name="tenantId">租户。小于0表示不限</param>
    /// <param name="appId">客户端应用。为空表示不限</param>
    /// <param name="start">创建时间开始</param>
    /// <param name="end">创建时间结束</param>
    /// <param name="key">关键字</param>
    /// <param name="page">分页参数信息。可携带统计和数据权限扩展查询等信息</param>
    /// <returns>实体列表</returns>
    public static IList<UserOnline> Search(Int32 userId, String sessionId, Int32 tenantId, String appId, DateTime start, DateTime end, String key, PageParameter page)
    {
        var exp = new WhereExpression();

        if (userId >= 0) exp &= _.UserId == userId;
        if (!sessionId.IsNullOrEmpty()) exp &= _.SessionId == sessionId;
        if (tenantId >= 0) exp &= _.TenantId == tenantId;
        if (!appId.IsNullOrEmpty()) exp &= _.AppId == appId;
        exp &= _.CreateTime.Between(start, end);
        if (!key.IsNullOrEmpty()) exp &= _.Name.Contains(key) | _.SessionId.Contains(key) | _.Page.Contains(key) | _.Status.Contains(key) | _.CreateIP.Contains(key) | _.UpdateIP.Contains(key) | _.AppId.Contains(key) | _.AppVersion.Contains(key);

        return FindAll(exp, page);
    }

    //// Select Count(Id) as Id,SessionId From UserOnline Where CreateTime>'2020-01-24 00:00:00' Group By SessionId Order By Id Desc limit 20
    //private static readonly FieldCache<UserOnline> _SessionIDCache = new FieldCache<UserOnline>(nameof(SessionId))
    //{
    //    //Where = _.CreateTime > DateTime.Today.AddDays(-30) & Expression.Empty
    //};

    ///// <summary>获取会话列表，字段缓存10分钟，分组统计数据最多的前20种，用于魔方前台下拉选择</summary>
    ///// <returns></returns>
    //public static IDictionary<String, String> GetSessionIDList() => _SessionIDCache.FindAllName();
    #endregion

    #region 业务操作
    /// <summary>
    /// 设置错误
    /// </summary>
    /// <param name="error"></param>
    public void SetError(String error)
    {
        Status = error;
        LastError = DateTime.Now;

        SaveAsync(3_000);
    }
    #endregion
}

