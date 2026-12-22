using NewLife.Cube;
using Xunit;

namespace XUnitTest;

public class CubeSettingObjectStoragePrefixTests
{
    [Fact]
    public void ObjectStoragePrefix_CanBeConfigured()
    {
        var set = new CubeSetting();
        Assert.Null(set.ObjectStoragePrefix);

        set.ObjectStoragePrefix = "app/uploads";
        Assert.Equal("app/uploads", set.ObjectStoragePrefix);
    }
}
