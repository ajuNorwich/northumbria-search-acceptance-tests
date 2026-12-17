using Microsoft.Playwright;
using Northumbria.AcceptanceTests.Configuration;

namespace Northumbria.AcceptanceTests.Drivers;

/// <summary>
/// Run-level fixture: one Playwright instance and one browser process for the whole
/// test run. Launching a browser is the slowest step, so it is done once and shared.
/// Thread-safe, because NUnit workers start scenarios in parallel.
/// </summary>
public static class BrowserProvider
{
    private static readonly SemaphoreSlim Gate = new(1, 1);
    private static IPlaywright? _playwright;
    private static IBrowser? _browser;

    public static async Task<IBrowser> GetBrowserAsync(TestSettings settings)
    {
        if (_browser is { IsConnected: true })
        {
            return _browser;
        }

        await Gate.WaitAsync();
        try
        {
            if (_browser is { IsConnected: true })
            {
                return _browser;
            }

            _playwright ??= await Playwright.CreateAsync();
            _browser = await BrowserFactory.LaunchAsync(_playwright, settings);
            return _browser;
        }
        finally
        {
            Gate.Release();
        }
    }

    public static async Task DisposeAsync()
    {
        if (_browser is not null)
        {
            await _browser.CloseAsync();
            _browser = null;
        }

        _playwright?.Dispose();
        _playwright = null;
    }
}
