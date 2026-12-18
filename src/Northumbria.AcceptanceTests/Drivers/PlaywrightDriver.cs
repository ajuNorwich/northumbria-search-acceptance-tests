using Microsoft.Playwright;
using Northumbria.AcceptanceTests.Configuration;

namespace Northumbria.AcceptanceTests.Drivers;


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
         
            artifacts.TracePath = failed
                ? Path.GetFullPath(Path.Combine(_settings.ArtifactsDirectory, $"{safeName}.trace.zip"))
                : null;
            await _context.Tracing.StopAsync(new TracingStopOptions { Path = artifacts.TracePath });
        }

        var video = _page?.Video;
        await _context.CloseAsync(); 

        if (video is not null)
        {
           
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

      
        return $"{safe}_{Guid.NewGuid().ToString("N")[..8]}";
    }
}

public sealed class ScenarioArtifacts
{
    public string? TracePath { get; set; }
    public string? VideoPath { get; set; }
}
