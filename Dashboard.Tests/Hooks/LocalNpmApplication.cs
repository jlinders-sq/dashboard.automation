using System.Diagnostics;

namespace Dashboard.Tests.Hooks;

public sealed class LocalNpmApplication : IDisposable
{
    private Process? _npmProcess;

    public async Task StartIfLocalAsync(string url)
    {
        if (!IsLocalhost(url))
            return;

        var frontendPath = Environment.GetEnvironmentVariable("FRONTEND_PATH");
        if (string.IsNullOrWhiteSpace(frontendPath))
        {
            throw new InvalidOperationException(
                "CRITICAL: 'FRONTEND_PATH' ontbreekt of is leeg in het .env bestand (of environment variables). Testrun wordt afgebroken.");
        }

        await StartAsync(url, frontendPath);
    }

    public void Dispose()
    {
        if (_npmProcess == null)
            return;

        try
        {
            if (!_npmProcess.HasExited)
                _npmProcess.Kill(entireProcessTree: true);
        }
        finally
        {
            _npmProcess.Dispose();
            _npmProcess = null;
        }
    }

    private static bool IsLocalhost(string url)
    {
        if (Uri.TryCreate(url, UriKind.Absolute, out var uri))
            return uri.IsLoopback;

        return url.Contains("localhost", StringComparison.OrdinalIgnoreCase)
               || url.Contains("127.0.0.1");
    }

    private async Task StartAsync(string url, string frontendPath)
    {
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

        var timeout = TimeSpan.FromSeconds(30);
        var endTime = DateTime.UtcNow + timeout;

        while (DateTime.UtcNow < endTime)
        {
            if (await IsServerReachableAsync(url))
                return;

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
