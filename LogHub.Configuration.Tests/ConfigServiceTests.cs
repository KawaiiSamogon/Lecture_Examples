using LogHub.Abstractions;
using LogHub.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;

[assembly: DoNotParallelize]

namespace LogHub.Configuration.Tests;

[TestClass]
public sealed class ConfigServiceTests
{
    [TestMethod]
    public void ClassicInstancesShareWrites()
    {
        var config = ClassicConfigService.Instance();
        var key = Guid.NewGuid().ToString();
        Assert.IsNull(config.GetValue(key));

        config.SetValue(key, "file");
        Assert.AreSame(config, ClassicConfigService.Instance());
        Assert.AreEqual("file", ClassicConfigService.Instance().GetValue(key));
    }

    [TestMethod]
    public void LazyInstancesShareWrites()
    {
        var config = LazyConfigService.Instance();
        var key = Guid.NewGuid().ToString();
        Assert.IsNull(config.GetValue(key));

        config.SetValue(key, "console");
        Assert.AreSame(config, LazyConfigService.Instance());
        Assert.AreEqual("console", LazyConfigService.Instance().GetValue(key));
    }

    [TestMethod]
    public void PlainInstancesHaveIndependentState()
    {
        var first = new ConfigService([]);
        var second = new ConfigService([]);

        first.SetValue("profile", "file");

        Assert.AreEqual("file", first.GetValue("profile"));
        Assert.IsNull(second.GetValue("profile"));
    }

    [TestMethod]
    public void AddSingletonSharesOneInstanceWithinProvider()
    {
        using var provider = CreateProvider();
        using var scope = provider.CreateScope();
        var config = provider.GetRequiredService<IConfigService>();

        config.SetValue("profile", "file");

        var fromScope = scope.ServiceProvider.GetRequiredService<IConfigService>();
        Assert.AreSame(config, fromScope);
        Assert.AreEqual("file", fromScope.GetValue("profile"));
    }

    [TestMethod]
    public void AddSingletonDoesNotShareStateBetweenProviders()
    {
        using var first = CreateProvider();
        first.GetRequiredService<IConfigService>().SetValue("profile", "file");

        using var second = CreateProvider();
        var other = second.GetRequiredService<IConfigService>();

        Assert.AreNotSame(first.GetRequiredService<IConfigService>(), other);
        Assert.IsNull(other.GetValue("profile"));
    }

    private static ServiceProvider CreateProvider()
    {
        return new ServiceCollection()
            .AddSingleton<IConfigService>(_ => new ConfigService([]))
            .BuildServiceProvider();
    }
}
