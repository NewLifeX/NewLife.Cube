using System.Runtime.Serialization;
using System.Web.Script.Serialization;
using System.Xml.Serialization;
using NewLife.Data;
using NewLife.Log;
using XCode;
using XCode.Exceptions;

namespace NewLife.Cube.Entity;

/// <summary>应用日志。用于OAuthServer的子系统</summary>
public partial class AppLog : Entity<AppLog>
{
    #region 对象操作
    static AppLog()
    {
        // 累加字段
        //Meta.Factory.AdditionalFields.Add(__.Logins);

        // 过滤器 UserFilter、TimeFilter、IPFilter
        Meta.Filters.Add<UserFilter>();
        Meta.Filters.Add<TimeFilter>();
        Meta.Filters.Add<IPFilter>();

        //Meta.Table.DataTable.InsertOnly = true;
    }
    #endregion

    #region 扩展属性
    /// <summary>应用</summary>
    [XmlIgnore, ScriptIgnore, IgnoreDataMember]
    public App App => Extends.Get(nameof(App), k => App.FindById(AppId));

    /// <summary>应用</summary>
    [Map(__.AppId, typeof(App), "Id")]
    public String AppName => App + "";
    #endregion

    #region 扩展查询
    /// <summary>根据编号查找</summary>
    /// <param name="id">编号</param>
    /// <returns>实体对象</returns>
    public static AppLog FindById(Int64 id)
    {
        if (id <= 0) return null;

        //// 实体缓存
        //if (Meta.Session.Count < 1000) return Meta.Cache.Find(e => e.Id == id);

        // 单对象缓存
        return Meta.SingleCache[id];

        //return Find(_.Id == id);
    }

    /// <summary>根据应用查找</summary>
    /// <param name="appId">应用</param>
    /// <returns>实体列表</returns>
    public static IList<AppLog> FindAllByAppId(Int32 appId)
    {
        if (appId <= 0) return new List<AppLog>();

        // 实体缓存
        if (Meta.Session.Count < 1000) return Meta.Cache.FindAll(e => e.AppId == appId);

        return FindAll(_.AppId == appId);
    }
    #endregion

    #region 高级查询
    /// <summary>高级搜索</summary>
    /// <param name="appId"></param>
    /// <param name="start"></param>
    /// <param name="end"></param>
    /// <param name="key"></param>
    /// <param name="page"></param>
    /// <returns></returns>
    public static IList<AppLog> Search(Int32 appId, DateTime start, DateTime end, String key, PageParameter page)
    {
        var exp = new WhereExpression();

        if (appId >= 0) exp &= _.AppId == appId;
        exp &= _.Id.Between(start, end, Meta.Factory.Snow);

        return FindAll(exp, page);
    }
    #endregion

    #region 业务操作
    /// <summary>创建日志</summary>
    /// <param name="appid"></param>
    /// <param name="action"></param>
    /// <param name="success"></param>
    /// <param name="remark"></param>
    /// <returns></returns>
    public static AppLog Create(Int32 appid, String action, Boolean success, String remark)
    {
        var log = new AppLog
        {
            AppId = appid,
            Action = action,
            Success = success,
            TraceId = DefaultSpan.Current?.TraceId,
            Remark = remark,
            CreateTime = DateTime.Now,
        };
        log.SaveAsync();

        return log;
    }

    /// <summary>删除指定日期之前的系统应用日志</summary>
    /// <remarks>包括未完成的匿名授权、外部请求留下的空动作和应用凭证日志，不依赖会被自动填充的创建者字段。</remarks>
    /// <param name="date">保留时间点</param>
    /// <param name="maximumRows">最大删除行数，0 表示不限制</param>
    /// <returns>清理行数</returns>
    public static Int32 DeleteSystemBefore(DateTime date, Int32 maximumRows = 0)
    {
        var where = _.Id < Meta.Factory.Snow.GetId(date)
            & (_.Action.IsNullOrEmpty() | _.Action == "Authorize" | _.Action == "ClientCredentials");

        using var scope = EntityFilterScope.SuppressAll();
        return Delete(where, maximumRows);
    }

    /// <summary>删除指定日期之前的用户应用日志</summary>
    /// <remarks>除明确的未完成授权、应用凭证和空动作外均视为用户相关，未知的新动作不会被提前清理。</remarks>
    /// <param name="date">保留时间点</param>
    /// <param name="maximumRows">最大删除行数，0 表示不限制</param>
    /// <returns>清理行数</returns>
    public static Int32 DeleteUserBefore(DateTime date, Int32 maximumRows = 0)
    {
        var where = _.Id < Meta.Factory.Snow.GetId(date)
            & _.Action.NotIsNullOrEmpty() & _.Action != "Authorize" & _.Action != "ClientCredentials";

        using var scope = EntityFilterScope.SuppressAll();
        return Delete(where, maximumRows);
    }

    /// <summary>删除指定日期之前的数据</summary>
    /// <param name="date"></param>
    /// <returns></returns>
    [Obsolete("Use DeleteSystemBefore or DeleteUserBefore to apply the configured retention policy.")]
    public static Int32 DeleteBefore(DateTime date) => Delete(_.Id < Meta.Factory.Snow.GetId(date) & _.Action == "Authorize" & _.CreateUser.IsNull());
    #endregion
}