using System;
using System.Collections.Generic;
using System.Linq;
using NewLife;
using NewLife.Log;
using NewLife.Model;
using XCode;
using XCode.Membership;
using UserX = XCode.Membership.User;

namespace NewLife.Cube;

/// <summary>租户成员加入规则。按手机号或邮箱添加成员，不存在时依据 <see cref="TenantJoinModes"/> 决定是否建号或等待同意</summary>
public static class TenantJoinHelper
{
    /// <summary>把手机号或邮箱规范化为查询键。邮箱转小写，手机号去掉空格和横线</summary>
    /// <param name="input">手机号或邮箱</param>
    /// <returns>规范化后的键；无法识别时返回 null</returns>
    public static String? Normalize(String? input)
    {
        if (input.IsNullOrWhiteSpace()) return null;

        var text = input.Trim();

        // 邮箱优先：只要含 @ 且两侧非空就是邮箱，避免把带数字的邮箱误判为手机号
        var at = text.IndexOf('@');
        if (at > 0 && at < text.Length - 1 && text.IndexOf('@', at + 1) < 0) return text.ToLowerInvariant();

        // 手机号：允许空格、横线、括号、加号，其余必须是数字且不少于 6 位
        var digits = new String(text.Where(Char.IsDigit).ToArray());
        if (digits.Length < 6) return null;

        foreach (var ch in text)
        {
            if (!Char.IsDigit(ch) && ch is not (' ' or '-' or '+' or '(' or ')')) return null;
        }

        return digits;
    }

    /// <summary>判断规范化后的键是否为邮箱。手机号只含数字，邮箱必然含 @</summary>
    /// <param name="key">规范化后的键</param>
    /// <returns>邮箱返回 true</returns>
    public static Boolean IsEmail(String? key) => !key.IsNullOrEmpty() && key.Contains('@');

    /// <summary>按手机号或邮箱查找已有用户。键的形态决定查哪个字段，不需要单独存类型</summary>
    /// <param name="key">规范化后的键</param>
    /// <returns>用户；找不到返回 null</returns>
    public static UserX? FindUser(String key) => IsEmail(key) ? UserX.FindByMail(key) : UserX.FindByMobile(key);

    /// <summary>按手机号或邮箱查找未绑定的待加入成员</summary>
    /// <param name="tenantId">租户</param>
    /// <param name="key">规范化后的键</param>
    /// <returns>待加入的成员关系；没有返回 null</returns>
    public static TenantUser? FindPending(Int32 tenantId, String key)
    {
        if (tenantId <= 0 || key.IsNullOrEmpty()) return null;

        using var scope = FilterScope.Exit(FilterKinds.Tenant, FilterKinds.DataScope);
        var pending = TenantUser.FindByTenantIdAndInviteKey(tenantId, key);
        if (pending != null) return pending;

        // 库里可能存着未规范化的历史值（大小写、空格、横线），退回内存逐条比对
        return TenantUser.FindAllPending().FirstOrDefault(e => e.TenantId == tenantId && Normalize(e.InviteKey) == key);
    }

    /// <summary>创建自动建号所需的用户对象。先判重，命中已有用户时直接返回该用户</summary>
    /// <param name="key">规范化后的手机号或邮箱</param>
    /// <param name="passwordHash">随机密码的哈希值</param>
    /// <returns>已存在或新建的用户实体</returns>
    public static UserX EnsureUser(String key, String passwordHash)
    {
        var exist = FindUser(key);
        if (exist != null) return exist;

        var user = new UserX
        {
            Name = key,
            Password = passwordHash,
            Enable = true,
            RegisterTime = DateTime.Now,
            RegisterIP = "0.0.0.0",
        };
        if (IsEmail(key))
            user.Mail = key;
        else
            user.Mobile = key;

        user.Insert();

        return user;
    }

    /// <summary>接受邀请：用户登录后把本邮箱/手机下的待加入记录转为正式成员</summary>
    /// <remarks>待加入记录即 UserId=0 且 InviteKey 与用户手机/邮箱一致的成员关系，不区分创建时用的加入方式</remarks>
    /// <param name="user">已登录用户</param>
    /// <param name="ip">客户端IP</param>
    /// <returns>本次接受的成员关系数量</returns>
    public static Int32 AcceptPending(IManageUser user, String ip)
    {
        if (user is not UserX entity || entity.Id <= 0) return 0;

        var keys = new List<String>();
        var mail = Normalize(entity.Mail);
        if (mail != null && IsEmail(mail)) keys.Add(mail);
        var mobile = Normalize(entity.Mobile);
        if (mobile != null && !IsEmail(mobile)) keys.Add(mobile);
        if (keys.Count == 0) return 0;

        var count = 0;
        using var scope = FilterScope.Exit(FilterKinds.Tenant, FilterKinds.DataScope);
        var all = TenantUser.FindAllPending();
        foreach (var key in keys)
        {
            var list = all.Where(e => e.UserId == 0 && Normalize(e.InviteKey) == key).ToList();
            foreach (var item in list)
            {
                // 同一租户下已经绑定了同一个用户，待加入记录就多余了
                var bound = TenantUser.FindByTenantIdAndUserId(item.TenantId, entity.Id);
                if (bound != null && bound.Id != item.Id)
                {
                    item.Delete();
                    continue;
                }

                item.UserId = entity.Id;
                item.Enable = true;
                if (item.RoleId <= 0 && item.RoleIds.IsNullOrEmpty()) item.RoleId = ManagerProviderHelper.ResolveTenantRole(item.TenantId);
                // 成员关系表带租户过滤，登录流程里租户上下文可能还没建立，必须显式关闭过滤
                using (FilterScope.Exit(FilterKinds.Tenant, FilterKinds.DataScope))
                    item.Save();
                count++;

                LogProvider.Provider.WriteLog(typeof(TenantUser), L.TLog("Accept invitation"), true,
                    L.TLog("User [{0}] joined tenant [{1}]", entity.Id, item.TenantId), entity.Id, entity + "", ip);
            }
        }

        return count;
    }
}
