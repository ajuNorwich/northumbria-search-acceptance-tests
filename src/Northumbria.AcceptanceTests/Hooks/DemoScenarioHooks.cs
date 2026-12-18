using Northumbria.AcceptanceTests.Configuration;
using Reqnroll;
using Reqnroll.UnitTestProvider;

namespace Northumbria.AcceptanceTests.Hooks;

[Binding]
public sealed class DemoScenarioHooks(IUnitTestRuntimeProvider unitTestRuntimeProvider)
{
    [BeforeScenario("demo", Order = -100)]
    public void SkipDemoScenariosUnlessEnabled()
    {
        if (!TestSettings.Current.RunDemoScenarios)
        {
            unitTestRuntimeProvider.TestIgnore(
                "Demo scenario (fails on purpose). Enable with TestSettings__RunDemoScenarios=true");
        }
    }
}
