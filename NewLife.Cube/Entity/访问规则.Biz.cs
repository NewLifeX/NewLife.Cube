using System.ComponentModel;
using NewLife.Data;
using NewLife.Log;
using XCode;
using System.Runtime.Serialization;
using System.Web.Script.Serialization;
using System.Xml.Serialization;

namespace NewLife.Cube.Entity;

/// <summary>安全访问动作类型</summary>
public enum AccessActionKinds
{
    /// <summary>放行</summary>
    [Description("放行")]
    Pass = 1,

    /// <summary>拦截</summary>
    [Description("拦截")]
    Block = 2,

    /// <summary>限流</summary>
    [Description("限流")]
    Limit = 3,
}

/// <summary>限流维度</summary>
public enum LimitDimensions
{
    /// <summary>按IP</summary>
    [Description("按IP")]
    IP = 1,

    /// <summary>按用户</summary>
    [Description("按用户")]
    User = 2,
}

public partial class AccessRule : Entity<AccessRule>
{

    #region 对象操作
    static AccessRule()
    {
        // 累加字段，生成 Update xx Set Count=Count+1234 Where xxx
        //var df = Meta.Factory.AdditionalFields;
        //df.Add(nameof(Priority));

        // 过滤器 UserFilter、TimeFilter、IPFilter
        Meta.Filters.Add(new UserFilter { AllowEmpty = false });
        Meta.Filters.Add<TimeFilter>();
        Meta.Filters.Add(new IPFilter { AllowEmpty = false });

        // 实体缓存
        // var ec = Meta.Cache;
        // ec.Expire = 60;
        // 缓存刷新属于后台例行查询，填充时关闭 SQL 日志，避免 Select * From AccessRule 刷屏
        Meta.Cache.FillListMethod = FindAllForCache;

        // 单对象缓存
        var sc = Meta.SingleCache;
        // sc.Expire = 60;
        sc.FindSlaveKeyMethod = k => Find(_.Name == k);
        sc.GetSlaveKeyMethod = e => e.Name;
    }

    /// <summary>验证并修补数据，返回验证结果，或者通过抛出异常的方式提示验证失败。</summary>
    /// <param name="method">添删改方法</param>
    public override Boolean Valid(DataMethod method)
    {
        //if (method == DataMethod.Delete) return true;
        // 如果没有脏数据，则不需要进行任何处理
        if (!HasDirty) return true;

        // 这里验证参数范围，建议抛出参数异常，指定参数名，前端用户界面可以捕获参数异常并聚焦到对应的参数输入框
        if (Name.IsNullOrEmpty()) throw new ArgumentNullException(nameof(Name), L.T("Name is required."));

        // 建议先调用基类方法，基类方法会做一些统一处理
        if (!base.Valid(method)) return false;

        // 在新插入数据或者修改了指定字段时进行修正

        // 处理当前已登录用户信息，可以由UserFilter过滤器代劳
        /*var user = ManageProvider.User;
        if (user != null)
        {
            if (method == DataMethod.Insert && !Dirtys[nameof(CreateUserId)]) CreateUserId = user.Id;
            if (!Dirtys[nameof(UpdateUserId)]) UpdateUserId = user.Id;
        }*/
        //if (method == DataMethod.Insert && !Dirtys[nameof(CreateTime)]) CreateTime = DateTime.Now;
        //if (!Dirtys[nameof(UpdateTime)]) UpdateTime = DateTime.Now;
        //if (method == DataMethod.Insert && !Dirtys[nameof(CreateIP)]) CreateIP = ManageProvider.UserHost;
        //if (!Dirtys[nameof(UpdateIP)]) UpdateIP = ManageProvider.UserHost;

        // 检查唯一索引
        // CheckExist(method == DataMethod.Insert, nameof(Name));

        return true;
    }

    /// <summary>首次连接数据库时初始化数据，仅用于实体类重载，用户不应该调用该方法</summary>
    [EditorBrowsable(EditorBrowsableState.Never)]
    protected override void InitData()
    {
        // InitData一般用于当数据表没有数据时添加一些默认数据，该实体类的任何第一次数据库操作都会触发该方法，默认异步调用
        if (Meta.Session.Count > 0) return;

        if (XTrace.Debug) XTrace.WriteLine("Start initializing AccessRule data...");

        var entity = new AccessRule
        {
            Name = "封禁IP",
            Enable = false,
            Url = "*",
            UserAgent = "*",
            IP = "10.0.*",
            ActionKind = AccessActionKinds.Block,
            BlockCode = 302,
            BlockContent = "https://newlifex.com",
            Remark = "指定IP段访问时，直接跳转目标Url",
        };
        entity.Insert();

        entity = new AccessRule
        {
            Name = "封禁爬虫",
            Enable = false,
            Url = "!/Admin/*,!/Cube/*",
            UserAgent = "*bot*,*spider*",
            IP = "",
            ActionKind = AccessActionKinds.Block,
            BlockCode = 302,
            BlockContent = "https://newlifex.com",
            Remark = "蜘蛛访问Admin和Cube以外路径时，直接跳转目标Url",
        };
        entity.Insert();

        entity = new AccessRule
        {
            Name = "IP访问太快",
            Enable = false,
            Url = "!*.js,*.css,*.ico,*.jpg,*.png",
            UserAgent = "",
            IP = "",
            ActionKind = AccessActionKinds.Limit,
            BlockCode = 200,
            BlockContent = "<h1>访问太频繁啦，坐下来喝杯咖啡吧！</h1>",
            LimitDimension = LimitDimensions.IP,
            LimitCycle = 60,
            LimitTimes = 100,
            Remark = "单个IP访问过快时（60秒超100次），给出友好提示！",
        };
        entity.Insert();

        entity = new AccessRule
        {
            Name = "内网优先",
            Enable = false,
            Priority = 999,
            IP = "192.*",
            ActionKind = AccessActionKinds.Pass,
            Remark = "内网可信来源访问，直接放行！",
        };
        entity.Insert();

        entity = new AccessRule
        {
            Name = "404扫描检测",
            Enable = false,
            Url = "",
            ResponseCodes = "404",
            ActionKind = AccessActionKinds.Block,
            BlockCode = 403,
            BlockContent = "<h1>您的IP已因频繁触发404被暂时封禁，请稍后再试！</h1>",
            LimitDimension = LimitDimensions.IP,
            LimitCycle = 60,
            LimitTimes = 20,
            Remark = "60秒内触发404超过20次，视为爱虹虫或web扫描攻击，封禁IP一个限流周期（60秒）。可调高LimitCycle延长封禁时长。仅统计非静态资源的404响应。",
        };
        entity.Insert();

        if (XTrace.Debug) XTrace.WriteLine("AccessRule data initialization completed.");
    }
    #endregion

    #region 扩展属性
    #endregion

    #region 扩展查询
    /// <summary>根据编号查找</summary>
    /// <param name="id">编号</param>
    /// <returns>实体对象</returns>
    public static AccessRule FindById(Int32 id)
    {
        if (id <= 0) return null;

        // 实体缓存
        if (Meta.Session.Count < 1000) return Meta.Cache.Find(e => e.Id == id);

        // 单对象缓存
        return Meta.SingleCache[id];

        //return Find(_.Id == id);
    }

    /// <summary>根据名称查找</summary>
    /// <param name="name">名称</param>
    /// <returns>实体对象</returns>
    public static AccessRule FindByName(String name)
    {
        if (name.IsNullOrEmpty()) return null;

        // 实体缓存
        if (Meta.Session.Count < 1000) return Meta.Cache.Find(e => e.Name.EqualIgnoreCase(name));

        // 单对象缓存
        //return Meta.SingleCache.GetItemWithSlaveKey(name) as AccessRule;

        return Find(_.Name == name);
    }
    #endregion

    #region 高级查询
    /// <summary>高级查询</summary>
    /// <param name="name">名称</param>
    /// <param name="start">更新时间开始</param>
    /// <param name="end">更新时间结束</param>
    /// <param name="key">关键字</param>
    /// <param name="page">分页参数信息。可携带统计和数据权限扩展查询等信息</param>
    /// <returns>实体列表</returns>
    public static IList<AccessRule> Search(String name, DateTime start, DateTime end, String key, PageParameter page)
    {
        var exp = new WhereExpression();

        if (!name.IsNullOrEmpty()) exp &= _.Name == name;
        exp &= _.UpdateTime.Between(start, end);
        if (!key.IsNullOrEmpty()) exp &= _.Name.Contains(key) | _.Url.Contains(key) | _.UserAgent.Contains(key) | _.IP.Contains(key) | _.LoginedUser.Contains(key) | _.BlockContent.Contains(key) | _.CreateIP.Contains(key) | _.UpdateIP.Contains(key) | _.Remark.Contains(key);

        return FindAll(exp, page);
    }

    // Select Count(Id) as Id,Category From AccessRule Where CreateTime>'2020-01-24 00:00:00' Group By Category Order By Id Desc limit 20
    //static readonly FieldCache<AccessRule> _CategoryCache = new FieldCache<AccessRule>(nameof(Category))
    //{
    //Where = _.CreateTime > DateTime.Today.AddDays(-30) & Expression.Empty
    //};

    ///// <summary>获取类别列表，字段缓存10分钟，分组统计数据最多的前20种，用于魔方前台下拉选择</summary>
    ///// <returns></returns>
    //public static IDictionary<String, String> GetCategoryList() => _CategoryCache.FindAllName();
    #endregion

    #region 业务操作
    /// <summary>自动封禁规则名称前缀。系统生成的封禁规则以"前缀+IP"命名，用于与管理员配置的规则区分</summary>
    public const String AutoBlockPrefix = "自动封禁";

    /// <summary>自动封禁规则优先级。确保封禁规则优先于普通规则</summary>
    public const Int32 AutoBlockPriority = 10000;

    /// <summary>是否系统自动封禁规则。按名称前缀识别，不参与常规规则匹配，仅通过封禁快照生效</summary>
    public Boolean IsAutoBlock => Name?.StartsWith(AutoBlockPrefix) == true;

    /// <summary>查询全部自动封禁规则。包含已过期尚未清理的记录</summary>
    /// <returns>自动封禁规则列表</returns>
    public static IList<AccessRule> FindAllAutoBlocks()
    {
        // 快照刷新是后台例行查询，关闭当前线程数据库会话的 SQL 日志，退出作用域自动恢复。
        // 按名称前缀在内存中过滤，不能翻译成 StartsWith 条件：XCode 的 StartsWith 生成 Like '前缀%'，
        // 前缀以中文开头时按字节比较命中不了，自动封禁规则将永远读不到
        using var showSql = Meta.Session.Dal.Session.SetShowSql(false);
        return FindAll().Where(e => e.IsAutoBlock).ToList();
    }

    /// <summary>填充实体缓存。缓存刷新在后台线程执行，关闭该次查询的 SQL 日志</summary>
    /// <returns></returns>
    private static IList<AccessRule> FindAllForCache()
    {
        using var showSql = Meta.Session.Dal.Session.SetShowSql(false);
        return FindAll();
    }

    /// <summary>写入自动封禁。同一IP已存在封禁规则时延长有效期</summary>
    /// <param name="ip">被封禁的IP地址，支持*通配</param>
    /// <param name="reason">封禁原因</param>
    /// <param name="expireTime">解封时间</param>
    /// <returns>封禁规则</returns>
    public static AccessRule WriteAutoBlock(String ip, String reason, DateTime expireTime)
    {
        if (ip.IsNullOrEmpty()) throw new ArgumentNullException(nameof(ip));

        var name = $"{AutoBlockPrefix} {ip}";
        var rule = FindByName(name) ?? new AccessRule();
        rule.Name = name;
        rule.Enable = true;
        rule.Priority = AutoBlockPriority;
        rule.Url = null;
        rule.UserAgent = null;
        rule.IP = ip;
        rule.LoginedUser = null;
        rule.ActionKind = AccessActionKinds.Block;
        rule.BlockCode = 403;
        rule.BlockContent = "<h1>访问被拒绝</h1><p>您的网络行为异常，已被暂时限制访问，请稍后重试！</p>";
        rule.ExpireTime = expireTime;
        rule.Remark = reason;
        rule.Save();

        return rule;
    }

    /// <summary>解除自动封禁</summary>
    /// <param name="ip">IP地址</param>
    /// <returns>受影响行数</returns>
    public static Int32 RemoveAutoBlock(String ip)
    {
        if (ip.IsNullOrEmpty()) return 0;

        return FindByName($"{AutoBlockPrefix} {ip}")?.Delete() ?? 0;
    }

    /// <summary>清理已过期的自动封禁</summary>
    /// <param name="time">截止时间，早于该时间的封禁视为过期</param>
    /// <returns>清理行数</returns>
    public static Int32 RemoveExpiredAutoBlocks(DateTime time)
    {
        var rs = 0;
        foreach (var rule in FindAllAutoBlocks())
        {
            // 仅清理设置了到期时间且已过期的记录
            if (rule.ExpireTime.Year > 2000 && rule.ExpireTime <= time) rs += rule.Delete();
        }

        return rs;
    }
    #endregion
}

