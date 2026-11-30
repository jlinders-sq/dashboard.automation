using DotNetEnv;
using Microsoft.Playwright;
using Reqnroll;
using Reqnroll.BoDi;
using System.Diagnostics;

namespace Dashboard.Tests.Hooks;

[Binding]
public class PlaywrightHooks
{
    private readonly IObjectContainer _container;
    private static IPlaywright? _playwright;
    private static IBrowser? _browser;
    private IBrowserContext? _context;
    private static Process? _npmProcess;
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

        // 3. Start de NPM-applicatie als deze naar localhost (of 127.0.0.1) verwijst en wacht tot deze bereikbaar is op _baseUrl
        if (IsLocalhost(_baseUrl))
        {
            var frontendPath = Environment.GetEnvironmentVariable("FRONTEND_PATH");
            if (string.IsNullOrWhiteSpace(frontendPath))
            {
                throw new InvalidOperationException(
                    "CRITICAL: 'FRONTEND_PATH' ontbreekt of is leeg in het .env bestand (of environment variables). Testrun wordt afgebroken.");
            }

            await StartNpmAppAsync(_baseUrl, frontendPath);
        }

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

        // 2. Sluit de NPM-applicatie (inclusief onderliggende node-processen) af
        if (_npmProcess != null && !_npmProcess.HasExited)
        {
            _npmProcess.Kill(entireProcessTree: true);
            _npmProcess.Dispose();
        }
    }
    private static bool IsLocalhost(string url)
    {
        if (Uri.TryCreate(url, UriKind.Absolute, out var uri))
        {
            return uri.IsLoopback; // Geeft true terug voor 'localhost', '127.0.0.1' en '[::1]'
        }

        return url.Contains("localhost", StringComparison.OrdinalIgnoreCase)
               || url.Contains("127.0.0.1");
    }
    private static async Task StartNpmAppAsync(string url, string frontendPath)
    {
        // Optioneel: als de app lokaal al handmatig draait, start hem dan niet nogmaals op
        if (await IsServerReachableAsync(url))
            return;

        var startInfo = new ProcessStartInfo
        {
            FileName = OperatingSystem.IsWindows() ? "cmd.exe" : "/bin/bash",
            Arguments = OperatingSystem.IsWindows() ? "/c npm run start" : "-c \"npm run start\"",
            WorkingDirectory = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, frontendPath)),
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };

        startInfo.Environment["BROWSER"] = "none";

        _npmProcess = Process.Start(startInfo);

        // Wacht maximaal 30 seconden tot de server reageert
        var timeout = TimeSpan.FromSeconds(30);
        var endTime = DateTime.UtcNow + timeout;

        while (DateTime.UtcNow < endTime)
        {
            if (await IsServerReachableAsync(url))
                return;

            // Controleer of het proces niet vroegtijdig is gecrasht (bijv. door een fout in package.json)
            if (_npmProcess == null || _npmProcess.HasExited)
            {
                var errorOutput = _npmProcess != null ? await _npmProcess.StandardError.ReadToEndAsync() : "";
                throw new InvalidOperationException($"NPM-proces is onverwacht gestopt. Foutmelding: {errorOutput}");
            }

            await Task.Delay(500);
        }

        throw new TimeoutException($"De NPM-applicatie op {url} was niet binnen {timeout.TotalSeconds}s bereikbaar.");
    }

    private static async Task<bool> IsServerReachableAsync(string url)
    {
        using var handler = new HttpClientHandler
        {
            // Accepteer self-signed certificaten op localhost
            ServerCertificateCustomValidationCallback = HttpClientHandler.DangerousAcceptAnyServerCertificateValidator
        };
        using var client = new HttpClient(handler);
        try
        {
            var response = await client.GetAsync(url);
            return response.IsSuccessStatusCode;
        }
        catch
        {
            return false;
        }
    }
}

