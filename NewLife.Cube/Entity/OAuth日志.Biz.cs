using System.Runtime.Serialization;
using System.Web.Script.Serialization;
using System.Xml.Serialization;
using NewLife.Data;
using NewLife.Log;
using XCode;
using XCode.Cache;
using XCode.Exceptions;
using XCode.Membership;

namespace NewLife.Cube.Entity;

/// <summary>OAuth日志。用于记录OAuth客户端请求，同时Id作为state，避免向OAuthServer泄漏本机Url</summary>
public partial class OAuthLog : Entity<OAuthLog>
{
    #region 对象操作
    static OAuthLog()
    {
        // 累加字段，生成 Update xx Set Count=Count+1234 Where xxx
        //var df = Meta.Factory.AdditionalFields;
        //df.Add(nameof(ConnectId));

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

        // 建议先调用基类方法，基类方法会做一些统一处理
        base.Valid(isNew);

        // 在新插入数据或者修改了指定字段时进行修正
        //if (isNew && !Dirtys[nameof(CreateTime)]) CreateTime = DateTime.Now;
        //if (!Dirtys[nameof(UpdateTime)]) UpdateTime = DateTime.Now;
        //if (isNew && !Dirtys[nameof(CreateIP)]) CreateIP = ManageProvider.UserHost;
    }

    /// <summary>插入日志。SQLite 等单写入数据库在并发高峰可能因写锁等待超时失败，短暂重试可避免诊断日志拖垮登录主流程</summary>
    /// <returns>受影响行数</returns>
    public override Int32 Insert()
    {
        for (var i = 0; ; i++)
        {
            try
            {
                return base.Insert();
            }
            catch (Exception ex) when (i < 2 && IsDatabaseBusy(ex))
            {
                // 主键为雪花Id，首次尝试已生成，重试不会产生重复主键
                XTrace.WriteLine("[OAuthLog] Database is busy, retry {0}/2: {1}", i + 1, ex.Message);
                Thread.Sleep(100 * (i + 1));
            }
        }
    }

    /// <summary>判断异常是否为数据库写锁繁忙。SQLite 写锁等待超时后抛出 database is locked，可短暂重试</summary>
    /// <param name="ex">异常</param>
    /// <returns></returns>
    internal static Boolean IsDatabaseBusy(Exception ex)
    {
        for (var e = ex; e != null; e = e.InnerException)
        {
            if (e.Message.Contains("database is locked", StringComparison.OrdinalIgnoreCase)) return true;
        }

        return false;
    }
    #endregion

    #region 扩展属性
    /// <summary>用户</summary>
    [XmlIgnore, ScriptIgnore, IgnoreDataMember]
    public User User => Extends.Get(nameof(User), k => User.FindById(UserId));

    /// <summary>用户</summary>
    [Map(__.UserId)]
    public String UserName => User?.ToString();
    #endregion

    #region 扩展查询
    /// <summary>根据编号查找</summary>
    /// <param name="id">编号</param>
    /// <returns>实体对象</returns>
    public static OAuthLog FindById(Int64 id)
    {
        if (id <= 0) return null;

        // 单对象缓存
        return Meta.SingleCache[id];

        //return Find(_.Id == id);
    }

    /// <summary>根据提供商查找</summary>
    /// <param name="provider">提供商</param>
    /// <returns>实体列表</returns>
    public static IList<OAuthLog> FindAllByProvider(String provider) => FindAll(_.Provider == provider);

    /// <summary>根据链接查找</summary>
    /// <param name="connectId">链接</param>
    /// <returns>实体列表</returns>
    public static IList<OAuthLog> FindAllByConnectId(Int32 connectId) => FindAll(_.ConnectId == connectId);

    /// <summary>根据用户查找</summary>
    /// <param name="userId">用户</param>
    /// <returns>实体列表</returns>
    public static IList<OAuthLog> FindAllByUserId(Int32 userId) => FindAll(_.UserId == userId);
    #endregion

    #region 高级查询
    /// <summary>高级查询</summary>
    /// <param name="provider">提供商</param>
    /// <param name="connectId">链接</param>
    /// <param name="userId">用户</param>
    /// <param name="start">更新时间开始</param>
    /// <param name="end">更新时间结束</param>
    /// <param name="key">关键字</param>
    /// <param name="page">分页参数信息。可携带统计和数据权限扩展查询等信息</param>
    /// <returns>实体列表</returns>
    public static IList<OAuthLog> Search(String provider, Int32 connectId, Int32 userId, DateTime start, DateTime end, String key, PageParameter page)
    {
        var exp = new WhereExpression();

        if (!provider.IsNullOrEmpty()) exp &= _.Provider == provider;
        if (connectId >= 0) exp &= _.ConnectId == connectId;
        if (userId >= 0) exp &= _.UserId == userId;
        exp &= _.UpdateTime.Between(start, end);
        if (!key.IsNullOrEmpty()) exp &= _.Action.Contains(key) | _.RedirectUri.Contains(key) | _.ResponseType.Contains(key) | _.Scope.Contains(key) | _.State.Contains(key) | _.Remark.Contains(key) | _.CreateIP.Contains(key);

        return FindAll(exp, page);
    }

    /// <summary>按敏感数据开关记录第三方访问令牌。关闭时不写入，开启后明文保存</summary>
    /// <param name="accessToken">访问令牌</param>
    /// <param name="refreshToken">刷新令牌</param>
    public void SetTokens(String accessToken, String refreshToken)
    {
        if (!CubeSetting.Current.RecordSensitiveData) return;

        AccessToken = accessToken;
        RefreshToken = refreshToken;
    }

    // Select Count(Id) as Id,Provider From OAuthLog Where CreateTime>'2020-01-24 00:00:00' Group By Provider Order By Id Desc limit 20
    private static readonly FieldCache<OAuthLog> _ProviderCache = new FieldCache<OAuthLog>(nameof(Provider))
    {
        //Where = _.CreateTime > DateTime.Today.AddDays(-30) & Expression.Empty
    };

    /// <summary>获取提供商列表，字段缓存10分钟，分组统计数据最多的前20种，用于魔方前台下拉选择</summary>
    /// <returns></returns>
    public static IDictionary<String, String> GetProviderList() => _ProviderCache.FindAllName();
    #endregion

    #region 业务操作
    /// <summary>删除指定日期之前的匿名 OAuth 日志</summary>
    /// <remarks>仅清理未关联任何用户的请求，例如失败的第三方登录和未完成授权。</remarks>
    /// <param name="date">保留时间点</param>
    /// <param name="maximumRows">最大删除行数，0 表示不限制</param>
    /// <returns>清理行数</returns>
    public static Int32 DeleteAnonymousBefore(DateTime date, Int32 maximumRows = 0)
    {
        var where = _.Id < Meta.Factory.Snow.GetId(date) & _.UserId <= 0 & _.ConnectId <= 0;

        using var scope = EntityFilterScope.SuppressAll();
        return Delete(where, maximumRows);
    }

    /// <summary>删除指定日期之前的用户 OAuth 日志</summary>
    /// <remarks>已关联用户或第三方绑定连接的记录按用户数据保留策略清理。</remarks>
    /// <param name="date">保留时间点</param>
    /// <param name="maximumRows">最大删除行数，0 表示不限制</param>
    /// <returns>清理行数</returns>
    public static Int32 DeleteUserBefore(DateTime date, Int32 maximumRows = 0)
    {
        var where = _.Id < Meta.Factory.Snow.GetId(date) & (_.UserId > 0 | _.ConnectId > 0);

        using var scope = EntityFilterScope.SuppressAll();
        return Delete(where, maximumRows);
    }

    /// <summary>删除指定日期之前的数据</summary>
    /// <param name="date">保留时间点</param>
    /// <param name="maximumRows">每次清理最多删除的行数，0 表示不限制</param>
    /// <returns></returns>
    [Obsolete("Use DeleteAnonymousBefore or DeleteUserBefore to apply the configured retention policy.")]
    public static Int32 DeleteBefore(DateTime date, Int32 maximumRows = 0)
    {
        var where = _.Id < Meta.Factory.Snow.GetId(date);
        if (maximumRows <= 0) return Delete(where);

        var rs = 0;
        while (true)
        {
            var count = Delete(where, maximumRows);
            if (count <= 0) break;
            rs += count;
        }
        return rs;
    }
    #endregion
}