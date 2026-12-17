using Microsoft.Playwright;
using Northumbria.AcceptanceTests.Configuration;
using Northumbria.AcceptanceTests.Drivers;
using NUnit.Framework;
using Reqnroll;
using Reqnroll.BoDi;

namespace Northumbria.AcceptanceTests.Hooks;

/// <summary>
/// Wires the fixtures into the Reqnroll lifecycle:
///   * BeforeTestRun / AfterTestRun   - shared browser (BrowserProvider)
///   * BeforeScenario / AfterScenario - isolated context and page (PlaywrightDriver)
///   * AfterStep                      - screenshot at the exact step that failed
/// The IPage is registered in the scenario container, so page objects and step
/// definitions receive it through constructor injection.
/// Evidence is attached to both the NUnit/TRX result and the Allure report.
/// </summary>
[Binding]
public sealed class PlaywrightHooks(
    IObjectContainer container,
    ScenarioContext scenarioContext,
    PlaywrightDriver driver)
{
    private bool _failureScreenshotCaptured;

    [BeforeTestRun]
    public static void ConfigureTestRun()
    {
        var settings = TestSettings.Current;
        Assertions.SetDefaultExpectTimeout(settings.DefaultTimeoutMs);
        TestContext.Progress.WriteLine($"[Test run] {settings}");
    }

    [AfterTestRun]
    public static Task CloseBrowserAsync() => BrowserProvider.DisposeAsync();

    [BeforeScenario(Order = 0)]
    public async Task StartBrowserSessionAsync()
    {
        await driver.StartAsync(scenarioContext.ScenarioInfo.Title);
        container.RegisterInstanceAs(driver.Page);
    }

    /// <summary>
    /// Runs after every step. When a step has just failed, capture the page as it looked
    /// at that moment, so the screenshot sits next to the failing step in the report.
    /// </summary>
    [AfterStep]
    public async Task CaptureScreenshotOnFailedStepAsync()
    {
        if (scenarioContext.TestError is null || _failureScreenshotCaptured)
        {
            return;
        }

        var stepText = scenarioContext.StepContext.StepInfo.Text;
        await CaptureFailureScreenshotAsync($"Screenshot at failed step - {stepText}");
    }

    [AfterScenario(Order = 0)]
    public async Task StopBrowserSessionAsync()
    {
        var failed = scenarioContext.TestError is not null;

        // Fallback: a failure outside a step (e.g. in a hook) still gets a screenshot.
        if (failed && !_failureScreenshotCaptured)
        {
            await CaptureFailureScreenshotAsync("Screenshot at failure");
        }

        var artifacts = await driver.StopAsync(scenarioContext.ScenarioInfo.Title, failed);
        Attach(artifacts.TracePath, "Playwright trace (open with: playwright.ps1 show-trace <file>)", "application/zip");
        Attach(artifacts.VideoPath, "Video of the scenario", "video/webm");
    }

    private async Task CaptureFailureScreenshotAsync(string name)
    {
        try
        {
            var path = await driver.CaptureScreenshotAsync($"{scenarioContext.ScenarioInfo.Title} {name}");
            Attach(path, name, "image/png");
            _failureScreenshotCaptured = path is not null;
        }
        catch (Exception exception)
        {
            // Evidence capture must never hide the real failure.
            TestContext.Progress.WriteLine($"Screenshot skipped: {exception.Message}");
        }
    }

    /// <summary>Attaches evidence to both the NUnit/TRX result and the Allure report.</summary>
    private static void Attach(string? path, string name, string mimeType)
    {
        if (path is null || !File.Exists(path))
        {
            return;
        }

        TestContext.AddTestAttachment(path, name);

        try
        {
            Allure.Net.Commons.AllureApi.AddAttachment(name, mimeType, path);
        }
        catch (Exception exception)
        {
            // Reporting must never fail a test.
            TestContext.Progress.WriteLine($"Allure attachment skipped: {exception.Message}");
        }
    }
}
