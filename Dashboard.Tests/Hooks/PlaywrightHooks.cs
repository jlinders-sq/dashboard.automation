using DotNetEnv;
using Microsoft.Playwright;
using Reqnroll;
using Reqnroll.BoDi;

namespace Dashboard.Tests.Hooks;

[Binding]
public class PlaywrightHooks
{
    private readonly IObjectContainer _container;
    private static IPlaywright? _playwright;
    private static IBrowser? _browser;
    private IBrowserContext? _context;
    private static LocalNpmApplication? _localNpmApplication;
    private static string _baseUrl = string.Empty;

    public PlaywrightHooks(IObjectContainer container)
    {
        _container = container;
    }

    [BeforeTestRun]
    public static async Task BeforeTestRun()
    {
        // <-- 1. Laad het .env bestand in vóórdat Playwright start
        Env.TraversePath().Load();

        // 2. Controleer direct of BASE_URL bestaat; zo niet, stop de gehele testrun
        var baseUrl = Environment.GetEnvironmentVariable("BASE_URL");
        if (string.IsNullOrWhiteSpace(baseUrl))
        {
            throw new InvalidOperationException(
                "CRITICAL: 'BASE_URL' ontbreekt of is leeg in het .env bestand (of environment variables). Testrun wordt afgebroken.");
        }
        _baseUrl = baseUrl;

        _localNpmApplication = new LocalNpmApplication();
        await _localNpmApplication.StartIfLocalAsync(_baseUrl);

        _playwright = await Playwright.CreateAsync();
        _browser = await _playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
        {
            Headless = true, // Zet op true voor CI/CD for snellere achtergrondruns
            SlowMo = 0       // Optioneel: vertraagt acties met 50ms zodat je kunt meekijken
        });
    }

    [BeforeScenario]
    public async Task BeforeScenario()
    {
        if (_browser == null) return;


        // Maak per scenario een geïsoleerde browser-sessie (schone cookies/cache)
        _context = await _browser.NewContextAsync(new BrowserNewContextOptions
        {
            BaseURL = _baseUrl,
            ViewportSize = new ViewportSize { Width = 1920, Height = 1080 }
        });

        var page = await _context.NewPageAsync();

        page.Request += (_, request) =>
        {
            if (IsConsultantSettingsRequest(request.Url))
                Console.WriteLine($"[Playwright {DateTimeOffset.UtcNow:O}] REQUEST {request.Method} {LoggableUrl(request.Url)}");
        };
        page.Response += (_, response) =>
        {
            if (IsConsultantSettingsRequest(response.Url))
                Console.WriteLine($"[Playwright {DateTimeOffset.UtcNow:O}] RESPONSE {response.Status} {response.Request.Method} {LoggableUrl(response.Url)}");
        };
        page.RequestFailed += (_, request) =>
        {
            if (IsConsultantSettingsRequest(request.Url))
                Console.WriteLine($"[Playwright {DateTimeOffset.UtcNow:O}] REQUEST FAILED {request.Method} {LoggableUrl(request.Url)}");
        };

        // Registreer IPage zodat Reqnroll deze automatisch injecteert in je Pages en Steps
        _container.RegisterInstanceAs(page);
    }

    [AfterScenario]
    public async Task AfterScenario()
    {
        if (_context != null)
        {
            await _context.CloseAsync();
        }
    }

    [AfterTestRun]
    public static async Task AfterTestRun()
    {
        if (_browser != null)
        {
            await _browser.CloseAsync();
        }
        _playwright?.Dispose();

        _localNpmApplication?.Dispose();
    }

    private static bool IsConsultantSettingsRequest(string url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var uri)
        && uri.AbsolutePath.Equals("/api/consultant/settings", StringComparison.OrdinalIgnoreCase);

    private static string LoggableUrl(string url)
    {
        var uri = new Uri(url);
        return uri.GetLeftPart(UriPartial.Path);
    }
}

