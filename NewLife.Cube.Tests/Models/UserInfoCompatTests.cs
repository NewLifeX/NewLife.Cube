using NewLife.Cube.Areas.Admin.Models;
using NewLife.Serialization;
using Xunit;

namespace NewLife.Cube.Tests;

/// <summary>用户资料 DTO 兼容字段测试</summary>
public class UserInfoCompatTests
{
    [Fact(DisplayName = "用户资料同时输出新旧字段名")]
    public void SerializeLegacyAndNewKeys()
    {
        var info = new UserInfo
        {
            Id = 1,
            Name = "test",
            RoleId = 2,
            DepartmentId = 3,
            UpdateUserId = 4,
        };

        var json = new SystemJson().Write(info.ToCompatDictionary(), new JsonOptions { PropertyNaming = PropertyNaming.CamelCase });

        Assert.Contains("\"roleId\":2", json);
        Assert.Contains("\"roleID\":2", json);
        Assert.Contains("\"departmentId\":3", json);
        Assert.Contains("\"departmentID\":3", json);
        Assert.Contains("\"updateUserId\":4", json);
        Assert.Contains("\"updateUserID\":4", json);
    }
}
