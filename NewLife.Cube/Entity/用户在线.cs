#nullable disable
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.Serialization;
using System.Web.Script.Serialization;
using System.Xml.Serialization;
using NewLife;
using NewLife.Data;
using XCode;
using XCode.Cache;
using XCode.Configuration;
using XCode.DataAccessLayer;

namespace NewLife.Cube.Entity;

/// <summary>用户在线</summary>
[Serializable]
[DataObject]
[Description("用户在线")]
[BindIndex("IX_UserOnline_UserId", false, "UserId")]
[BindIndex("IX_UserOnline_SessionId", false, "SessionId")]
[BindIndex("IX_UserOnline_CreateTime", false, "CreateTime")]
[BindTable("UserOnline", Description = "用户在线", ConnName = "Log", DbType = DatabaseType.None)]
public partial class UserOnline : IEntity<UserOnlineModel>
{
    #region 属性
    private Int32 _Id;
    /// <summary>编号</summary>
    [DisplayName("编号")]
    [Description("编号")]
    [DataObjectField(true, true, false, 0)]
    [BindColumn("Id", "编号", "")]
    public Int32 Id { get => _Id; set { if (OnPropertyChanging("Id", value)) { _Id = value; OnPropertyChanged("Id"); } } }

    private Int32 _UserId;
    /// <summary>用户。当前登录人</summary>
    [DisplayName("用户")]
    [Description("用户。当前登录人")]
    [DataObjectField(false, false, false, 0)]
    [BindColumn("UserId", "用户。当前登录人", "")]
    public Int32 UserId { get => _UserId; set { if (OnPropertyChanging("UserId", value)) { _UserId = value; OnPropertyChanged("UserId"); } } }

    private Int32 _TenantId;
    /// <summary>租户</summary>
    [DisplayName("租户")]
    [Description("租户")]
    [DataObjectField(false, false, false, 0)]
    [BindColumn("TenantId", "租户", "")]
    public Int32 TenantId { get => _TenantId; set { if (OnPropertyChanging("TenantId", value)) { _TenantId = value; OnPropertyChanged("TenantId"); } } }

    private String _Name;
    /// <summary>名称。当前登录人，或根据设备标识推算出来的使用人</summary>
    [DisplayName("名称")]
    [Description("名称。当前登录人，或根据设备标识推算出来的使用人")]
    [DataObjectField(false, false, true, 50)]
    [BindColumn("Name", "名称。当前登录人，或根据设备标识推算出来的使用人", "", Master = true)]
    public String Name { get => _Name; set { if (OnPropertyChanging("Name", value)) { _Name = value; OnPropertyChanged("Name"); } } }

    private String _SessionId;
    /// <summary>会话。Web的SessionId或Server的会话编号</summary>
    [DisplayName("会话")]
    [Description("会话。Web的SessionId或Server的会话编号")]
    [DataObjectField(false, false, true, 50)]
    [BindColumn("SessionId", "会话。Web的SessionId或Server的会话编号", "")]
    public String SessionId { get => _SessionId; set { if (OnPropertyChanging("SessionId", value)) { _SessionId = value; OnPropertyChanged("SessionId"); } } }

    private String _OAuthProvider;
    /// <summary>登录方。OAuth提供商，从哪个渠道登录</summary>
    [DisplayName("登录方")]
    [Description("登录方。OAuth提供商，从哪个渠道登录")]
    [DataObjectField(false, false, true, 50)]
    [BindColumn("OAuthProvider", "登录方。OAuth提供商，从哪个渠道登录", "")]
    public String OAuthProvider { get => _OAuthProvider; set { if (OnPropertyChanging("OAuthProvider", value)) { _OAuthProvider = value; OnPropertyChanged("OAuthProvider"); } } }

    private String _Referer;
    /// <summary>来源。最近一次外部跳转来源，站内跳转不更新</summary>
    [DisplayName("来源")]
    [Description("来源。最近一次外部跳转来源，站内跳转不更新")]
    [DataObjectField(false, false, true, 200)]
    [BindColumn("Referer", "来源。最近一次外部跳转来源，站内跳转不更新", "")]
    public String Referer { get => _Referer; set { if (OnPropertyChanging("Referer", value)) { _Referer = value; OnPropertyChanged("Referer"); } } }

    private Int32 _Times;
    /// <summary>次数</summary>
    [DisplayName("次数")]
    [Description("次数")]
    [DataObjectField(false, false, false, 0)]
    [BindColumn("Times", "次数", "")]
    public Int32 Times { get => _Times; set { if (OnPropertyChanging("Times", value)) { _Times = value; OnPropertyChanged("Times"); } } }

    private String _Page;
    /// <summary>页面</summary>
    [DisplayName("页面")]
    [Description("页面")]
    [DataObjectField(false, false, true, 200)]
    [BindColumn("Page", "页面", "")]
    public String Page { get => _Page; set { if (OnPropertyChanging("Page", value)) { _Page = value; OnPropertyChanged("Page"); } } }

    private String _Platform;
    /// <summary>平台。操作系统平台，Windows/Linux/Android等</summary>
    [DisplayName("平台")]
    [Description("平台。操作系统平台，Windows/Linux/Android等")]
    [DataObjectField(false, false, true, 50)]
    [BindColumn("Platform", "平台。操作系统平台，Windows/Linux/Android等", "")]
    public String Platform { get => _Platform; set { if (OnPropertyChanging("Platform", value)) { _Platform = value; OnPropertyChanged("Platform"); } } }

    private String _OS;
    /// <summary>系统。操作系统，带版本</summary>
    [DisplayName("系统")]
    [Description("系统。操作系统，带版本")]
    [DataObjectField(false, false, true, 50)]
    [BindColumn("OS", "系统。操作系统，带版本", "")]
    public String OS { get => _OS; set { if (OnPropertyChanging("OS", value)) { _OS = value; OnPropertyChanged("OS"); } } }

    private String _Device;
    /// <summary>设备。手机品牌型号</summary>
    [DisplayName("设备")]
    [Description("设备。手机品牌型号")]
    [DataObjectField(false, false, true, 50)]
    [BindColumn("Device", "设备。手机品牌型号", "")]
    public String Device { get => _Device; set { if (OnPropertyChanging("Device", value)) { _Device = value; OnPropertyChanged("Device"); } } }

    private String _Brower;
    /// <summary>浏览器。浏览器名称，带版本</summary>
    [DisplayName("浏览器")]
    [Description("浏览器。浏览器名称，带版本")]
    [DataObjectField(false, false, true, 50)]
    [BindColumn("Brower", "浏览器。浏览器名称，带版本", "")]
    public String Brower { get => _Brower; set { if (OnPropertyChanging("Brower", value)) { _Brower = value; OnPropertyChanged("Brower"); } } }

    private String _NetType;
    /// <summary>网络。微信访问时，感知到WIFI或4G网络</summary>
    [DisplayName("网络")]
    [Description("网络。微信访问时，感知到WIFI或4G网络")]
    [DataObjectField(false, false, true, 50)]
    [BindColumn("NetType", "网络。微信访问时，感知到WIFI或4G网络", "")]
    public String NetType { get => _NetType; set { if (OnPropertyChanging("NetType", value)) { _NetType = value; OnPropertyChanged("NetType"); } } }

    private String _DeviceId;
    /// <summary>设备标识。唯一标识设备，位于浏览器Cookie，重装后改变</summary>
    [DisplayName("设备标识")]
    [Description("设备标识。唯一标识设备，位于浏览器Cookie，重装后改变")]
    [DataObjectField(false, false, true, 50)]
    [BindColumn("DeviceId", "设备标识。唯一标识设备，位于浏览器Cookie，重装后改变", "")]
    public String DeviceId { get => _DeviceId; set { if (OnPropertyChanging("DeviceId", value)) { _DeviceId = value; OnPropertyChanged("DeviceId"); } } }

    private String _AppId;
    /// <summary>客户端应用。X-App-Id，如微信小程序AppId</summary>
    [DisplayName("客户端应用")]
    [Description("客户端应用。X-App-Id，如微信小程序AppId")]
    [DataObjectField(false, false, true, 50)]
    [BindColumn("AppId", "客户端应用。X-App-Id，如微信小程序AppId", "")]
    public String AppId { get => _AppId; set { if (OnPropertyChanging("AppId", value)) { _AppId = value; OnPropertyChanged("AppId"); } } }

    private String _AppVersion;
    /// <summary>客户端版本。X-App-Version</summary>
    [DisplayName("客户端版本")]
    [Description("客户端版本。X-App-Version")]
    [DataObjectField(false, false, true, 50)]
    [BindColumn("AppVersion", "客户端版本。X-App-Version", "")]
    public String AppVersion { get => _AppVersion; set { if (OnPropertyChanging("AppVersion", value)) { _AppVersion = value; OnPropertyChanged("AppVersion"); } } }

    private String _AppPlatform;
    /// <summary>客户端平台。mp-weixin/app/web，来自X-App-Platform</summary>
    [DisplayName("客户端平台")]
    [Description("客户端平台。mp-weixin/app/web，来自X-App-Platform")]
    [DataObjectField(false, false, true, 20)]
    [BindColumn("AppPlatform", "客户端平台。mp-weixin/app/web，来自X-App-Platform", "")]
    public String AppPlatform { get => _AppPlatform; set { if (OnPropertyChanging("AppPlatform", value)) { _AppPlatform = value; OnPropertyChanged("AppPlatform"); } } }

    private String _Status;
    /// <summary>状态</summary>
    [DisplayName("状态")]
    [Description("状态")]
    [DataObjectField(false, false, true, 500)]
    [BindColumn("Status", "状态", "")]
    public String Status { get => _Status; set { if (OnPropertyChanging("Status", value)) { _Status = value; OnPropertyChanged("Status"); } } }

    private Int32 _OnlineTime;
    /// <summary>在线时间。本次在线总时间，秒</summary>
    [DisplayName("在线时间")]
    [Description("在线时间。本次在线总时间，秒")]
    [DataObjectField(false, false, false, 0)]
    [BindColumn("OnlineTime", "在线时间。本次在线总时间，秒", "", ItemType = "TimeSpan")]
    public Int32 OnlineTime { get => _OnlineTime; set { if (OnPropertyChanging("OnlineTime", value)) { _OnlineTime = value; OnPropertyChanged("OnlineTime"); } } }

    private DateTime _LastError;
    /// <summary>最后错误</summary>
    [DisplayName("最后错误")]
    [Description("最后错误")]
    [DataObjectField(false, false, true, 0)]
    [BindColumn("LastError", "最后错误", "")]
    public DateTime LastError { get => _LastError; set { if (OnPropertyChanging("LastError", value)) { _LastError = value; OnPropertyChanged("LastError"); } } }

    private String _Address;
    /// <summary>地址。根据IP计算</summary>
    [DisplayName("地址")]
    [Description("地址。根据IP计算")]
    [DataObjectField(false, false, true, 200)]
    [BindColumn("Address", "地址。根据IP计算", "")]
    public String Address { get => _Address; set { if (OnPropertyChanging("Address", value)) { _Address = value; OnPropertyChanged("Address"); } } }

    private String _TraceId;
    /// <summary>追踪。链路追踪，用于APM性能追踪定位，还原该事件的调用链</summary>
    [Category("扩展")]
    [DisplayName("追踪")]
    [Description("追踪。链路追踪，用于APM性能追踪定位，还原该事件的调用链")]
    [DataObjectField(false, false, true, 200)]
    [BindColumn("TraceId", "追踪。链路追踪，用于APM性能追踪定位，还原该事件的调用链", "")]
    public String TraceId { get => _TraceId; set { if (OnPropertyChanging("TraceId", value)) { _TraceId = value; OnPropertyChanged("TraceId"); } } }

    private String _CreateIP;
    /// <summary>创建地址</summary>
    [Category("扩展")]
    [DisplayName("创建地址")]
    [Description("创建地址")]
    [DataObjectField(false, false, true, 50)]
    [BindColumn("CreateIP", "创建地址", "")]
    public String CreateIP { get => _CreateIP; set { if (OnPropertyChanging("CreateIP", value)) { _CreateIP = value; OnPropertyChanged("CreateIP"); } } }

    private DateTime _CreateTime;
    /// <summary>创建时间</summary>
    [Category("扩展")]
    [DisplayName("创建时间")]
    [Description("创建时间")]
    [DataObjectField(false, false, false, 0)]
    [BindColumn("CreateTime", "创建时间", "")]
    public DateTime CreateTime { get => _CreateTime; set { if (OnPropertyChanging("CreateTime", value)) { _CreateTime = value; OnPropertyChanged("CreateTime"); } } }

    private String _UpdateIP;
    /// <summary>更新地址</summary>
    [Category("扩展")]
    [DisplayName("更新地址")]
    [Description("更新地址")]
    [DataObjectField(false, false, true, 50)]
    [BindColumn("UpdateIP", "更新地址", "")]
    public String UpdateIP { get => _UpdateIP; set { if (OnPropertyChanging("UpdateIP", value)) { _UpdateIP = value; OnPropertyChanged("UpdateIP"); } } }

    private DateTime _UpdateTime;
    /// <summary>修改时间</summary>
    [Category("扩展")]
    [DisplayName("修改时间")]
    [Description("修改时间")]
    [DataObjectField(false, false, false, 0)]
    [BindColumn("UpdateTime", "修改时间", "")]
    public DateTime UpdateTime { get => _UpdateTime; set { if (OnPropertyChanging("UpdateTime", value)) { _UpdateTime = value; OnPropertyChanged("UpdateTime"); } } }
    #endregion

    #region 拷贝
    /// <summary>拷贝模型对象</summary>
    /// <param name="model">模型</param>
    public void Copy(UserOnlineModel model)
    {
        Id = model.Id;
        UserId = model.UserId;
        TenantId = model.TenantId;
        Name = model.Name;
        SessionId = model.SessionId;
        OAuthProvider = model.OAuthProvider;
        Referer = model.Referer;
        Times = model.Times;
        Page = model.Page;
        Platform = model.Platform;
        OS = model.OS;
        Device = model.Device;
        Brower = model.Brower;
        NetType = model.NetType;
        DeviceId = model.DeviceId;
        AppId = model.AppId;
        AppVersion = model.AppVersion;
        AppPlatform = model.AppPlatform;
        Status = model.Status;
        OnlineTime = model.OnlineTime;
        LastError = model.LastError;
        Address = model.Address;
        TraceId = model.TraceId;
        CreateIP = model.CreateIP;
        CreateTime = model.CreateTime;
        UpdateIP = model.UpdateIP;
        UpdateTime = model.UpdateTime;
    }
    #endregion

    #region 获取/设置 字段值
    /// <summary>获取/设置 字段值</summary>
    /// <param name="name">字段名</param>
    /// <returns></returns>
    public override Object this[String name]
    {
        get => name switch
        {
            "Id" => _Id,
            "UserId" => _UserId,
            "TenantId" => _TenantId,
            "Name" => _Name,
            "SessionId" => _SessionId,
            "OAuthProvider" => _OAuthProvider,
            "Referer" => _Referer,
            "Times" => _Times,
            "Page" => _Page,
            "Platform" => _Platform,
            "OS" => _OS,
            "Device" => _Device,
            "Brower" => _Brower,
            "NetType" => _NetType,
            "DeviceId" => _DeviceId,
            "AppId" => _AppId,
            "AppVersion" => _AppVersion,
            "AppPlatform" => _AppPlatform,
            "Status" => _Status,
            "OnlineTime" => _OnlineTime,
            "LastError" => _LastError,
            "Address" => _Address,
            "TraceId" => _TraceId,
            "CreateIP" => _CreateIP,
            "CreateTime" => _CreateTime,
            "UpdateIP" => _UpdateIP,
            "UpdateTime" => _UpdateTime,
            _ => base[name]
        };
        set
        {
            switch (name)
            {
                case "Id": _Id = value.ToInt(); break;
                case "UserId": _UserId = value.ToInt(); break;
                case "TenantId": _TenantId = value.ToInt(); break;
                case "Name": _Name = value?.ToString() ?? ""; break;
                case "SessionId": _SessionId = value?.ToString() ?? ""; break;
                case "OAuthProvider": _OAuthProvider = value?.ToString() ?? ""; break;
                case "Referer": _Referer = value?.ToString() ?? ""; break;
                case "Times": _Times = value.ToInt(); break;
                case "Page": _Page = value?.ToString() ?? ""; break;
                case "Platform": _Platform = value?.ToString() ?? ""; break;
                case "OS": _OS = value?.ToString() ?? ""; break;
                case "Device": _Device = value?.ToString() ?? ""; break;
                case "Brower": _Brower = value?.ToString() ?? ""; break;
                case "NetType": _NetType = value?.ToString() ?? ""; break;
                case "DeviceId": _DeviceId = value?.ToString() ?? ""; break;
                case "AppId": _AppId = value?.ToString() ?? ""; break;
                case "AppVersion": _AppVersion = value?.ToString() ?? ""; break;
                case "AppPlatform": _AppPlatform = value?.ToString() ?? ""; break;
                case "Status": _Status = value?.ToString() ?? ""; break;
                case "OnlineTime": _OnlineTime = value.ToInt(); break;
                case "LastError": _LastError = value.ToDateTime(); break;
                case "Address": _Address = value?.ToString() ?? ""; break;
                case "TraceId": _TraceId = value?.ToString() ?? ""; break;
                case "CreateIP": _CreateIP = value?.ToString() ?? ""; break;
                case "CreateTime": _CreateTime = value.ToDateTime(); break;
                case "UpdateIP": _UpdateIP = value?.ToString() ?? ""; break;
                case "UpdateTime": _UpdateTime = value.ToDateTime(); break;
                default: base[name] = value; break;
            }
        }
    }
    #endregion

    #region 关联映射
    /// <summary>租户</summary>
    [XmlIgnore, IgnoreDataMember, ScriptIgnore]
    public XCode.Membership.Tenant Tenant => Extends.Get(nameof(Tenant), k => XCode.Membership.Tenant.FindById(TenantId));

    /// <summary>租户</summary>
    [Map(nameof(TenantId), typeof(XCode.Membership.Tenant), "Id")]
    public String TenantName => Tenant?.ToString();

    #endregion

    #region 扩展查询
    /// <summary>根据编号查找</summary>
    /// <param name="id">编号</param>
    /// <returns>实体对象</returns>
    public static UserOnline FindById(Int32 id)
    {
        if (id < 0) return null;

        // 实体缓存
        if (Meta.Session.Count < 1000) return Meta.Cache.Find(e => e.Id == id);

        // 单对象缓存
        return Meta.SingleCache[id];

        //return Find(_.Id == id);
    }

    /// <summary>根据用户查找</summary>
    /// <param name="userId">用户</param>
    /// <returns>实体列表</returns>
    public static IList<UserOnline> FindAllByUserId(Int32 userId)
    {
        if (userId < 0) return [];

        // 实体缓存
        if (Meta.Session.Count < 1000) return Meta.Cache.FindAll(e => e.UserId == userId);

        return FindAll(_.UserId == userId);
    }

    /// <summary>根据会话查找</summary>
    /// <param name="sessionId">会话</param>
    /// <returns>实体列表</returns>
    public static IList<UserOnline> FindAllBySessionId(String sessionId)
    {
        if (sessionId.IsNullOrEmpty()) return [];

        // 实体缓存
        if (Meta.Session.Count < 1000) return Meta.Cache.FindAll(e => e.SessionId.EqualIgnoreCase(sessionId));

        return FindAll(_.SessionId == sessionId);
    }
    #endregion

    #region 高级查询
    /// <summary>高级查询</summary>
    /// <param name="userId">用户。当前登录人</param>
    /// <param name="sessionId">会话。Web的SessionId或Server的会话编号</param>
    /// <param name="tenantId">租户</param>
    /// <param name="start">创建时间开始</param>
    /// <param name="end">创建时间结束</param>
    /// <param name="key">关键字</param>
    /// <param name="page">分页参数信息。可携带统计和数据权限扩展查询等信息</param>
    /// <returns>实体列表</returns>
    public static IList<UserOnline> Search(Int32 userId, String sessionId, Int32 tenantId, DateTime start, DateTime end, String key, PageParameter page)
    {
        var exp = new WhereExpression();

        if (userId >= 0) exp &= _.UserId == userId;
        if (!sessionId.IsNullOrEmpty()) exp &= _.SessionId == sessionId;
        if (tenantId >= 0) exp &= _.TenantId == tenantId;
        exp &= _.CreateTime.Between(start, end);
        if (!key.IsNullOrEmpty()) exp &= SearchWhereByKeys(key);

        return FindAll(exp, page);
    }
    #endregion

    #region 字段名
    /// <summary>取得用户在线字段信息的快捷方式</summary>
    public partial class _
    {
        /// <summary>编号</summary>
        public static readonly Field Id = FindByName("Id");

        /// <summary>用户。当前登录人</summary>
        public static readonly Field UserId = FindByName("UserId");

        /// <summary>租户</summary>
        public static readonly Field TenantId = FindByName("TenantId");

        /// <summary>名称。当前登录人，或根据设备标识推算出来的使用人</summary>
        public static readonly Field Name = FindByName("Name");

        /// <summary>会话。Web的SessionId或Server的会话编号</summary>
        public static readonly Field SessionId = FindByName("SessionId");

        /// <summary>登录方。OAuth提供商，从哪个渠道登录</summary>
        public static readonly Field OAuthProvider = FindByName("OAuthProvider");

        /// <summary>来源。最近一次外部跳转来源，站内跳转不更新</summary>
        public static readonly Field Referer = FindByName("Referer");

        /// <summary>次数</summary>
        public static readonly Field Times = FindByName("Times");

        /// <summary>页面</summary>
        public static readonly Field Page = FindByName("Page");

        /// <summary>平台。操作系统平台，Windows/Linux/Android等</summary>
        public static readonly Field Platform = FindByName("Platform");

        /// <summary>系统。操作系统，带版本</summary>
        public static readonly Field OS = FindByName("OS");

        /// <summary>设备。手机品牌型号</summary>
        public static readonly Field Device = FindByName("Device");

        /// <summary>浏览器。浏览器名称，带版本</summary>
        public static readonly Field Brower = FindByName("Brower");

        /// <summary>网络。微信访问时，感知到WIFI或4G网络</summary>
        public static readonly Field NetType = FindByName("NetType");

        /// <summary>设备标识。唯一标识设备，位于浏览器Cookie，重装后改变</summary>
        public static readonly Field DeviceId = FindByName("DeviceId");

        /// <summary>客户端应用。X-App-Id，如微信小程序AppId</summary>
        public static readonly Field AppId = FindByName("AppId");

        /// <summary>客户端版本。X-App-Version</summary>
        public static readonly Field AppVersion = FindByName("AppVersion");

        /// <summary>客户端平台。mp-weixin/app/web，来自X-App-Platform</summary>
        public static readonly Field AppPlatform = FindByName("AppPlatform");

        /// <summary>状态</summary>
        public static readonly Field Status = FindByName("Status");

        /// <summary>在线时间。本次在线总时间，秒</summary>
        public static readonly Field OnlineTime = FindByName("OnlineTime");

        /// <summary>最后错误</summary>
        public static readonly Field LastError = FindByName("LastError");

        /// <summary>地址。根据IP计算</summary>
        public static readonly Field Address = FindByName("Address");

        /// <summary>追踪。链路追踪，用于APM性能追踪定位，还原该事件的调用链</summary>
        public static readonly Field TraceId = FindByName("TraceId");

        /// <summary>创建地址</summary>
        public static readonly Field CreateIP = FindByName("CreateIP");

        /// <summary>创建时间</summary>
        public static readonly Field CreateTime = FindByName("CreateTime");

        /// <summary>更新地址</summary>
        public static readonly Field UpdateIP = FindByName("UpdateIP");

        /// <summary>修改时间</summary>
        public static readonly Field UpdateTime = FindByName("UpdateTime");

        static Field FindByName(String name) => Meta.Table.FindByName(name);
    }

    /// <summary>取得用户在线字段名称的快捷方式</summary>
    public partial class __
    {
        /// <summary>编号</summary>
        public const String Id = "Id";

        /// <summary>用户。当前登录人</summary>
        public const String UserId = "UserId";

        /// <summary>租户</summary>
        public const String TenantId = "TenantId";

        /// <summary>名称。当前登录人，或根据设备标识推算出来的使用人</summary>
        public const String Name = "Name";

        /// <summary>会话。Web的SessionId或Server的会话编号</summary>
        public const String SessionId = "SessionId";

        /// <summary>登录方。OAuth提供商，从哪个渠道登录</summary>
        public const String OAuthProvider = "OAuthProvider";

        /// <summary>来源。最近一次外部跳转来源，站内跳转不更新</summary>
        public const String Referer = "Referer";

        /// <summary>次数</summary>
        public const String Times = "Times";

        /// <summary>页面</summary>
        public const String Page = "Page";

        /// <summary>平台。操作系统平台，Windows/Linux/Android等</summary>
        public const String Platform = "Platform";

        /// <summary>系统。操作系统，带版本</summary>
        public const String OS = "OS";

        /// <summary>设备。手机品牌型号</summary>
        public const String Device = "Device";

        /// <summary>浏览器。浏览器名称，带版本</summary>
        public const String Brower = "Brower";

        /// <summary>网络。微信访问时，感知到WIFI或4G网络</summary>
        public const String NetType = "NetType";

        /// <summary>设备标识。唯一标识设备，位于浏览器Cookie，重装后改变</summary>
        public const String DeviceId = "DeviceId";

        /// <summary>客户端应用。X-App-Id，如微信小程序AppId</summary>
        public const String AppId = "AppId";

        /// <summary>客户端版本。X-App-Version</summary>
        public const String AppVersion = "AppVersion";

        /// <summary>客户端平台。mp-weixin/app/web，来自X-App-Platform</summary>
        public const String AppPlatform = "AppPlatform";

        /// <summary>状态</summary>
        public const String Status = "Status";

        /// <summary>在线时间。本次在线总时间，秒</summary>
        public const String OnlineTime = "OnlineTime";

        /// <summary>最后错误</summary>
        public const String LastError = "LastError";

        /// <summary>地址。根据IP计算</summary>
        public const String Address = "Address";

        /// <summary>追踪。链路追踪，用于APM性能追踪定位，还原该事件的调用链</summary>
        public const String TraceId = "TraceId";

        /// <summary>创建地址</summary>
        public const String CreateIP = "CreateIP";

        /// <summary>创建时间</summary>
        public const String CreateTime = "CreateTime";

        /// <summary>更新地址</summary>
        public const String UpdateIP = "UpdateIP";

        /// <summary>修改时间</summary>
        public const String UpdateTime = "UpdateTime";
    }
    #endregion
}
