using Microsoft.Playwright;
using Northumbria.AcceptanceTests.Configuration;

namespace Northumbria.AcceptanceTests.Drivers;

/// <summary>
/// Scenario-level fixture: a fresh BrowserContext (own cookies, storage, cache) and Page
/// for every scenario, created from the shared browser. Reqnroll creates one instance per
/// scenario and injects it wherever it is needed, so scenarios are fully isolated and can
/// run in parallel safely.
/// </summary>
public sealed class PlaywrightDriver
{
    private readonly TestSettings _settings = TestSettings.Current;
    private IBrowserContext? _context;
    private IPage? _page;

    public IPage Page => _page ?? throw new InvalidOperationException(
        "The page has not been started. PlaywrightHooks.StartBrowserSessionAsync must run first.");

    public async Task StartAsync(string scenarioTitle)
    {
        var browser = await BrowserProvider.GetBrowserAsync(_settings);

        var contextOptions = new BrowserNewContextOptions
        {
            BaseURL = _settings.BaseUrl,
            Locale = _settings.Locale,
            ViewportSize = new ViewportSize { Width = _settings.ViewportWidth, Height = _settings.ViewportHeight }
        };

        if (_settings.RecordVideo)
        {
            // Playwright's built-in recording: one .webm video per scenario, at the viewport size
            contextOptions.RecordVideoDir = Path.Combine(_settings.ArtifactsDirectory, "videos");
            contextOptions.RecordVideoSize = new RecordVideoSize
            {
                Width = _settings.ViewportWidth,
                Height = _settings.ViewportHeight
            };
        }

        _context = await browser.NewContextAsync(contextOptions);
        _context.SetDefaultTimeout(_settings.DefaultTimeoutMs);

        if (_settings.TraceOnFailure)
        {
            await _context.Tracing.StartAsync(new TracingStartOptions
            {
                Title = scenarioTitle,
                Screenshots = true,
                Snapshots = true,
                Sources = true
            });
        }

        _page = await _context.NewPageAsync();
    }

    /// <summary>
    /// Saves a full-page screenshot of the current page and returns its path,
    /// or null if screenshots are switched off or the page is not available.
    /// </summary>
    public async Task<string?> CaptureScreenshotAsync(string name)
    {
        if (!_settings.ScreenshotOnFailure || _page is null || _page.IsClosed)
        {
            return null;
        }

        Directory.CreateDirectory(_settings.ArtifactsDirectory);
        var path = Path.GetFullPath(Path.Combine(_settings.ArtifactsDirectory, $"{ToFileSafeName(name)}.png"));
        await _page.ScreenshotAsync(new PageScreenshotOptions { Path = path, FullPage = true });
        return path;
    }

    /// <summary>Stops the scenario and returns the path of the trace, if one was kept.</summary>
    public async Task<ScenarioArtifacts> StopAsync(string scenarioTitle, bool failed)
    {
        var artifacts = new ScenarioArtifacts();
        if (_context is null)
        {
            return artifacts;
        }

        var safeName = ToFileSafeName(scenarioTitle);
        Directory.CreateDirectory(_settings.ArtifactsDirectory);

        if (_settings.TraceOnFailure)
        {
            // Keep the trace only when it is useful.
            artifacts.TracePath = failed
                ? Path.GetFullPath(Path.Combine(_settings.ArtifactsDirectory, $"{safeName}.trace.zip"))
                : null;
            await _context.Tracing.StopAsync(new TracingStopOptions { Path = artifacts.TracePath });
        }

        var video = _page?.Video;
        await _context.CloseAsync(); // the video file is finished when the context closes

        if (video is not null)
        {
            // Give the video the scenario's name instead of Playwright's random one
            var recordedPath = await video.PathAsync();
            var namedPath = Path.Combine(Path.GetDirectoryName(recordedPath)!, $"{safeName}.webm");
            File.Move(recordedPath, namedPath, overwrite: true);
            artifacts.VideoPath = Path.GetFullPath(namedPath);
        }
        _context = null;
        _page = null;
        return artifacts;
    }

    private static string ToFileSafeName(string name)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var safe = string.Concat(name.Select(c => invalid.Contains(c) || c == ' ' ? '_' : c));
        if (safe.Length > 100)
        {
            safe = safe[..100];
        }

        // Unique suffix so parallel runs of the same outline never overwrite each other.
        return $"{safe}_{Guid.NewGuid().ToString("N")[..8]}";
    }
}

public sealed class ScenarioArtifacts
{
    public string? TracePath { get; set; }
    public string? VideoPath { get; set; }
}
