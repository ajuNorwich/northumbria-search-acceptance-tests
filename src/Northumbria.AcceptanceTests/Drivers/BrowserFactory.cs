using Microsoft.Playwright;
using Northumbria.AcceptanceTests.Configuration;

namespace Northumbria.AcceptanceTests.Drivers;


public static class BrowserFactory
{
    public static Task<IBrowser> LaunchAsync(IPlaywright playwright, TestSettings settings)
    {
        var options = new BrowserTypeLaunchOptions
        {
            Headless = settings.Headless,
            SlowMo = settings.SlowMoMs
        };

        return settings.Browser.ToLowerInvariant() switch
        {
            "chromium" => playwright.Chromium.LaunchAsync(options),
            "chrome" => playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
            {
                Headless = settings.Headless,
                SlowMo = settings.SlowMoMs,
                Channel = "chrome"
            }),
            "firefox" => playwright.Firefox.LaunchAsync(options),
            "webkit" or "safari" => playwright.Webkit.LaunchAsync(options),
            "edge" => playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
            {
                Headless = settings.Headless,
                SlowMo = settings.SlowMoMs,
                Channel = "msedge"
            }),
            _ => throw new ArgumentException($"Unsupported browser '{settings.Browser}'.")
        };
    }
}
