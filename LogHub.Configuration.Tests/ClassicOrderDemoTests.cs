using LogHub.Configuration;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace LogHub.Configuration.Tests;

[TestClass]
[DoNotParallelize]
public sealed class ClassicOrderDemoTests
{
    private const string SharedKey = "order-demo.profile";

    [TestMethod]
    public void A_StoresProfileInSharedInstance()
    {
        ClassicConfigService.Instance().SetValue(SharedKey, "file");
        Assert.AreEqual("file", ClassicConfigService.Instance().GetValue(SharedKey));
    }

    [TestMethod]
#if !RUN_SINGLETON_DEMO
    [Ignore("После A_StoresProfileInSharedInstance остаётся общее состояние. Для демонстрации используйте RunSingletonDemo=true и singleton-demo.runsettings.")]
#endif
    public void B_ExpectsUnsetProfile()
    {
        Assert.IsNull(ClassicConfigService.Instance().GetValue(SharedKey));
    }
}
