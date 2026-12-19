using System;
using System.Collections.Generic;
using System.Runtime.Serialization;
using System.Web.Script.Serialization;
using System.Xml.Serialization;
using NewLife.Web;
using XCode;
using XCode.Membership;

namespace NewLife.Cube.Entity
{
    /// <summary>用户令牌。授权其他人直接拥有指定用户的身份，支持有效期，支持数据接口</summary>
    public partial class UserToken : Entity<UserToken>
    {

        #region 对象操作
        static UserToken()
        {
            // 累加字段
            Meta.Factory.AdditionalFields.Add(__.Times);

            // 过滤器 UserFilter、TimeFilter、IPFilter
            Meta.Filters.Add<UserFilter>();
            Meta.Filters.Add<TimeFilter>();
            Meta.Filters.Add<IPFilter>();


            var sc = Meta.SingleCache;
            sc.FindSlaveKeyMethod = k => Find(_.Token == k);
            sc.GetSlaveKeyMethod = e => e.Token;
            sc.SlaveKeyIgnoreCase = true;
        }

        /// <summary>检查参数</summary>
        /// <param name="isNew"></param>
        public override void Valid(Boolean isNew)
        {
            if (UserId <= 0) throw new ArgumentNullException(nameof(UserId));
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
        /// <summary>根据编号查找（不走单对象缓存，供吊销等强一致场景使用）</summary>
        /// <param name="id">编号</param>
        /// <returns>实体对象</returns>
        public static UserToken FindByIdNoCache(Int32 id)
        {
            if (id <= 0) return null;

            // 实体缓存
            if (Meta.Session.Count < 1000) return Meta.Cache.Find(e => e.Id == id);

            // 单对象缓存
            //return Meta.SingleCache[id];

            return Find(_.Id == id);
        }

        /// <summary>根据令牌查找</summary>
        /// <param name="token">令牌</param>
        /// <returns>实体对象</returns>
        public static UserToken FindByToken(String token)
        {
            if (token.IsNullOrEmpty()) return null;

            // 实体缓存
            if (Meta.Session.Count < 1000) return Meta.Cache.Find(e => e.Token.EqualIgnoreCase(token));

            // return Find(_.Token == token);
            // return Meta.SingleCache[token];

            // Token 是从键；索引器按主键 Id 查询，必须显式走从键缓存。
            return Meta.SingleCache.GetItemWithSlaveKey(token) as UserToken;
        }

        #endregion

        #region 高级查询
        /// <summary>高级查询</summary>
        /// <param name="token">令牌</param>
        /// <param name="userid">用户</param>
        /// <param name="isEnable">启用</param>
        /// <param name="start">到期时间开始</param>
        /// <param name="end">到期时间结束</param>
        /// <param name="key">关键字</param>
        /// <param name="p">分页和筛选</param>
        /// <returns>实体列表</returns>
        public static IList<UserToken> Search(String token, Int32 userid, Boolean? isEnable, DateTime start, DateTime end, String key, Pager p)
        {
            var exp = _.Expire.Between(start, end);
            if (userid >= 0) exp &= _.UserId == userid;
            if (isEnable != null) exp &= _.Enable == isEnable;
            if (!token.IsNullOrEmpty()) exp &= _.Token == token;
            if (!key.IsNullOrEmpty()) exp &= SearchWhereByKeys(key);

            return FindAll(exp, p);
        }
        #endregion

        #region 业务操作
        /// <summary>验证token是否可用</summary>
        /// <param name="token"></param>
        /// <param name="ip"></param>
        /// <returns></returns>
        public static UserToken Valid(String token, String ip)
        {
            if (token.IsNullOrEmpty()) throw new Exception(L.T("Token is required."));

            var ut = FindByToken(token);
            if (ut == null) throw new Exception(L.T("Invalid token."));

            ut.Times++;
            if (ut.FirstTime.Year < 2000)
            {
                ut.FirstIP = ip;
                ut.FirstTime = DateTime.Now;
            }
            ut.LastIP = ip;
            ut.LastTime = DateTime.Now;
            ut.SaveAsync(5000);

            if (!ut.Enable || ut.UserId <= 0) throw new Exception(L.T("The token is disabled."));

            if (ut.Expire.Year > 2000 && ut.Expire < DateTime.Now) throw new Exception(L.T("The token has expired."));

            //var user = ManageProvider.Provider.FindById(ut.UserId) as IUser;
            var user = ut.User;
            if (user == null || !user.Enable) throw new Exception(L.T("Invalid token identity."));

            //// 拥有系统角色
            //if (!user.Roles.Any(r => r.IsSystem)) throw new Exception("无权查看该数据");

            return ut;
        }

        /// <summary>吊销指定用户的所有令牌。用于单设备模式注销或强制踢下线</summary>
        /// <param name="userId">用户编号</param>
        /// <returns>吊销的令牌数</returns>
        public static Int32 RevokeByUser(Int32 userId)
        {
            if (userId <= 0) return 0;

            var list = FindAllByUserId(userId);
            foreach (var item in list)
            {
                item.Enable = false;
                item.Update();
            }

            return list.Count;
        }

        /// <summary>吊销指定令牌</summary>
        /// <param name="tokenId">令牌编号</param>
        /// <returns>是否成功</returns>
        public static Boolean RevokeByTokenId(Int32 tokenId)
        {
            var ut = FindByIdNoCache(tokenId);
            if (ut == null) return false;

            ut.Enable = false;
            ut.Update();

            return true;
        }
        #endregion
    }
}

