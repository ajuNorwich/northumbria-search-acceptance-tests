using Northumbria.AcceptanceTests.Configuration;
using Reqnroll;
using Reqnroll.UnitTestProvider;

namespace Northumbria.AcceptanceTests.Hooks;

/// <summary>
/// Scenarios tagged @demo fail deliberately to demonstrate the failure evidence.
/// They are reported as Skipped in normal runs, and only run when
/// TestSettings__RunDemoScenarios=true. Runs before the browser starts.
/// </summary>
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
