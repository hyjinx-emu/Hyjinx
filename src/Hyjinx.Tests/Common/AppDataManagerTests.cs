using Hyjinx.Common.Configuration;

namespace Hyjinx.Tests.Common.Configuration;

internal class AppDataManagerTests
{
    private static readonly string RootPath =
        Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "../../../TestData"));

    [OneTimeSetUp]
    public void Init()
    {
        AppDataManager.Initialize(RootPath);
    }

    [Test]
    public void InitializeWorks()
    {
        Assert.That(AppDataManager.BaseDirPath, Is.EqualTo(RootPath));
        Assert.That(AppDataManager.GamesDirPath, Is.EqualTo(Path.Combine(RootPath, "games")));
        Assert.That(AppDataManager.ProfilesDirPath, Is.EqualTo(Path.Combine(RootPath, "profiles")));
        Assert.That(AppDataManager.KeysDirPath, Is.EqualTo(Path.Combine(RootPath, "system")));
    }

    [Test]
    public void PublicConstantsAreSet()
    {
        Assert.That(AppDataManager.DefaultNandDir, Is.EqualTo("bis"));
        Assert.That(AppDataManager.DefaultSdcardDir, Is.EqualTo("sdcard"));
    }

    [Test]
    public void GetsTheProfileConfigFile()
    {
        var result = AppDataManager.GetProfileConfigPath("Custom");
        Assert.That(File.Exists(result), Is.True);
    }

    [Test]
    public void GetsTheUserConfigFile()
    {
        var result = AppDataManager.GetUserConfigPath();
        Assert.That(File.Exists(result), Is.True);
    }

    [Test]
    public void GetsTheGameConfigFile()
    {
        var result1 = AppDataManager.GetGameConfigPath("123456abcd123456");
        Assert.That(File.Exists(result1), Is.True);

        var result2 = AppDataManager.GetGameConfigPath("doesnotexist");
        Assert.That(File.Exists(result2), Is.False);
    }
}