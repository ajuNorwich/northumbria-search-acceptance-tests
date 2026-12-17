using Microsoft.Extensions.Configuration;

namespace Northumbria.AcceptanceTests.Configuration;

/// <summary>
/// Centralised, strongly typed test settings. Values are layered, last one wins:
///   1. appsettings.json                      - shared defaults
///   2. appsettings.{TEST_ENVIRONMENT}.json   - per environment (Local, CI, Staging, Production)
///   3. Environment variables                 - per run / pipeline, e.g. TestSettings__Browser=firefox
/// TEST_ENVIRONMENT defaults to "Local". The .runsettings files set it, so choosing a
/// runsettings file picks the environment, the browser defaults and the worker count together.
/// </summary>
public sealed class TestSettings
{
    public const string EnvironmentVariableName = "TEST_ENVIRONMENT";
    public const string DefaultEnvironment = "Local";

    public string EnvironmentName { get; private set; } = DefaultEnvironment;
    public string BaseUrl { get; init; } = "https://www.northumbria.nhs.uk";
    public string Browser { get; init; } = "chromium";
    public bool Headless { get; init; } = true;
    public int SlowMoMs { get; init; }
    public int DefaultTimeoutMs { get; init; } = 15000;
    public int ViewportWidth { get; init; } = 1366;
    public int ViewportHeight { get; init; } = 768;
    public string Locale { get; init; } = "en-GB";
    public bool TraceOnFailure { get; init; } = true;
    public bool ScreenshotOnFailure { get; init; } = true;
    public bool RecordVideo { get; init; }
    public string ArtifactsDirectory { get; init; } = "TestResults/artifacts";

    /// <summary>
    /// Scenarios tagged @demo fail on purpose to show the failure evidence. They are
    /// skipped unless this is true (TestSettings__RunDemoScenarios=true).
    /// </summary>
    public bool RunDemoScenarios { get; init; }

    private static readonly Lazy<TestSettings> Instance = new(Load, LazyThreadSafetyMode.ExecutionAndPublication);

    public static TestSettings Current => Instance.Value;

    private static TestSettings Load()
    {
        var environmentName = Environment.GetEnvironmentVariable(EnvironmentVariableName);
        if (string.IsNullOrWhiteSpace(environmentName))
        {
            environmentName = DefaultEnvironment;
        }

        var configuration = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: false)
            .AddJsonFile($"appsettings.{environmentName}.json", optional: true)
            .AddEnvironmentVariables()
            .Build();

        var settings = configuration.GetSection("TestSettings").Get<TestSettings>() ?? new TestSettings();
        settings.EnvironmentName = environmentName;
        return settings;
    }

    public override string ToString() =>
        $"Environment={EnvironmentName}, BaseUrl={BaseUrl}, Browser={Browser}, Headless={Headless}";
}
