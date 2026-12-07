using NewLife.Cube.Entity;
using XCode.Membership;

namespace NewLife.Cube.Services;

/// <summary>当前用户的个人数据导出。只投影这一个用户，令牌截断，不含密码</summary>
public static class PersonalDataExport
{
    /// <summary>组装导出内容</summary>
    /// <param name="user">当前登录用户。必须是本人，调用方不得传入别人的用户</param>
    /// <returns>可序列化的字典</returns>
    public static IDictionary<String, Object> Build(User user)
    {
        if (user == null) throw new ArgumentNullException(nameof(user));

        return new Dictionary<String, Object>
        {
            ["说明"] = "本文件为您的个人数据导出，依据《中华人民共和国个人信息保护法》第四十五条提供数据可携带权。",
            ["导出时间"] = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
            ["个人资料"] = new Dictionary<String, Object>
            {
                ["id"] = user.Id,
                ["name"] = user.Name,
                ["displayName"] = user.DisplayName,
                ["sex"] = user.Sex,
                ["mail"] = user.Mail,
                ["mailVerified"] = user.MailVerified,
                ["mobile"] = user.Mobile,
                ["mobileVerified"] = user.MobileVerified,
                ["code"] = user.Code,
                ["avatar"] = user.Avatar,
                ["roleId"] = user.RoleId,
                ["departmentId"] = user.DepartmentId,
                ["enable"] = user.Enable,
                ["birthday"] = user.Birthday,
                ["logins"] = user.Logins,
                ["lastLogin"] = user.LastLogin,
                ["lastLoginIP"] = user.LastLoginIP,
                ["registerTime"] = user.RegisterTime,
                ["registerIP"] = user.RegisterIP,
            },
            ["第三方绑定"] = UserConnect.FindAllByUserId(user.Id).Select(e => new Dictionary<String, Object>
            {
                ["provider"] = e.Provider,
                ["openId"] = e.OpenId,
                ["nickName"] = e.NickName,
                ["enable"] = e.Enable,
                ["createTime"] = e.CreateTime,
                ["updateTime"] = e.UpdateTime,
            }).ToList(),
            ["令牌记录"] = UserToken.FindAllByUserId(user.Id).Select(e => new Dictionary<String, Object>
            {
                ["token"] = MaskToken(e.Token),
                ["expire"] = e.Expire,
                ["createTime"] = e.CreateTime,
                ["createIP"] = e.CreateIP,
            }).ToList(),
        };
    }

    /// <summary>令牌只保留前 8 位，避免把可登录凭据写进下载文件</summary>
    /// <param name="token">原始令牌</param>
    /// <returns>截断后的文本</returns>
    public static String MaskToken(String token)
    {
        if (token.IsNullOrEmpty()) return "";
        return token.Length > 8 ? token[..8] + "..." : "****";
    }
}
