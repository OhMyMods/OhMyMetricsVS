using System.Collections.Concurrent;
using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace OhMyMetrics.IntegrationTests;

public sealed class GameServer : IAsyncLifetime, IAsyncDisposable
{
    private const string RunningMarker = "Dedicated Server now running";
    private const string ReloadedMarker = "Settings reloaded";
    private const string NotLoadedMarker = "The settings could not be loaded";

    private static readonly TimeSpan StartTimeout = TimeSpan.FromMinutes(2);
    private static readonly TimeSpan StopTimeout = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan MetricsTimeout = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan ReloadTimeout = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan CommandSpacing = TimeSpan.FromSeconds(1.5);

    private readonly HttpClient _http = new();
    private readonly ConcurrentQueue<string> _output = new();
    private readonly TaskCompletionSource _running = new(
        TaskCreationOptions.RunContinuationsAsynchronously
    );
    private Process? _process;
    private DateTime _lastCommand = DateTime.MinValue;

    public string DataPath { get; } =
        Path.Combine(Path.GetTempPath(), $"ohmymetrics-{Guid.NewGuid():N}");

    public int GamePort { get; } = TestEnvironment.FreePort();

    public int PrometheusPort { get; } = TestEnvironment.FreePort();

    public string MetricsUrl => $"http://localhost:{PrometheusPort}/metrics";

    public Dictionary<string, string> EnvironmentVariables { get; } = [];

    public IReadOnlyCollection<string> Output => _output;

    public IEnumerable<string> ModWarnings => _output.Where(IsModWarning);

    private string SettingsPath => Path.Combine(DataPath, "ModConfig", "ohmymetrics.json");

    public static bool IsModWarning(string line) =>
        IsFromMod(line)
        && (
            line.Contains("[Server Warning]", StringComparison.Ordinal)
            || line.Contains("[Server Error]", StringComparison.Ordinal)
        );

    public async Task InitializeAsync()
    {
        var mods = Directory.CreateDirectory(Path.Combine(DataPath, "Mods"));
        File.Copy(
            TestEnvironment.BundlePath,
            Path.Combine(mods.FullName, Path.GetFileName(TestEnvironment.BundlePath))
        );
        Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
        await File.WriteAllTextAsync(SettingsPath, SettingsJson([]));

        var start = new ProcessStartInfo(TestEnvironment.DotnetPath)
        {
            WorkingDirectory = DataPath,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        start.ArgumentList.Add(Path.Combine(TestEnvironment.GamePath, "VintagestoryServer.dll"));
        start.ArgumentList.Add("--dataPath");
        start.ArgumentList.Add(DataPath);
        start.ArgumentList.Add("--port");
        start.ArgumentList.Add(GamePort.ToString(CultureInfo.InvariantCulture));
        start.ArgumentList.Add("--withconfig");
        start.ArgumentList.Add(
            "{ VerifyPlayerAuth: false, WhitelistMode: 1, AdvertiseServer: false, "
                + "WorldConfig: { WorldName: 'test', PlayStyle: 'creativebuilding', WorldType: 'superflat' } }"
        );
        foreach (var (name, value) in EnvironmentVariables)
            start.Environment[name] = value;

        _process = new Process { StartInfo = start, EnableRaisingEvents = true };
        _process.OutputDataReceived += (_, line) => OnOutput(line.Data);
        _process.ErrorDataReceived += (_, line) => OnOutput(line.Data);
        _process.Exited += (_, _) =>
            _running.TrySetException(new InvalidOperationException("The server exited"));
        _process.Start();
        _process.BeginOutputReadLine();
        _process.BeginErrorReadLine();

        try
        {
            await _running.Task.WaitAsync(StartTimeout);
        }
        catch (Exception e) when (e is TimeoutException or InvalidOperationException)
        {
            throw new InvalidOperationException(
                $"The server did not start: {e.Message}{Environment.NewLine}{string.Join(Environment.NewLine, _output.TakeLast(40))}"
            );
        }
    }

    public async Task DisposeAsync()
    {
        if (_process is not null)
        {
            if (!_process.HasExited)
            {
                try
                {
                    await Stop();
                }
                catch (TimeoutException)
                {
                    _process.Kill(entireProcessTree: true);
                }
            }

            _process.Dispose();
        }

        _http.Dispose();
        if (!TestEnvironment.KeepServerData && Directory.Exists(DataPath))
            Directory.Delete(DataPath, recursive: true);
    }

    ValueTask IAsyncDisposable.DisposeAsync() => new(DisposeAsync());

    public async Task<Scrape> ReadMetrics(string? accept = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, MetricsUrl);
        if (accept is not null)
            request.Headers.TryAddWithoutValidation("Accept", accept);

        using var response = await _http.SendAsync(request);
        response.EnsureSuccessStatusCode();
        return Scrape.Parse(await response.Content.ReadAsStringAsync());
    }

    public async Task<Scrape> ReadMetricsUntil(Func<Scrape, bool> condition, string? accept = null)
    {
        var deadline = DateTime.UtcNow + MetricsTimeout;
        while (true)
        {
            var scrape = await ReadMetrics(accept);
            if (condition(scrape) || DateTime.UtcNow >= deadline)
                return scrape;

            await Task.Delay(TimeSpan.FromMilliseconds(500));
        }
    }

    public IReadOnlyList<string> ReadLogs() =>
        [
            .. Directory
                .GetFiles(Path.Combine(DataPath, "Logs"), "*.log")
                .SelectMany(File.ReadAllLines),
        ];

    public async Task<IReadOnlyList<string>> ModWarningsAfter(int known)
    {
        var deadline = DateTime.UtcNow + MetricsTimeout;
        while (true)
        {
            var warnings = ModWarnings.Skip(known).ToList();
            if (warnings.Count > 0 || DateTime.UtcNow >= deadline)
                return warnings;

            await Task.Delay(TimeSpan.FromMilliseconds(100));
        }
    }

    public async Task<string> Reload(params (string Path, object Value)[] settings)
    {
        var lines = await ReloadLines(settings);
        if (
            lines.Any(IsModWarning) || !lines[^1].Contains(ReloadedMarker, StringComparison.Ordinal)
        )
            throw new InvalidOperationException(
                $"The reload did not go cleanly:{Environment.NewLine}{string.Join(Environment.NewLine, lines)}"
            );

        return lines[^1];
    }

    public async Task<IReadOnlyList<string>> ReloadLines(
        params (string Path, object Value)[] settings
    )
    {
        await File.WriteAllTextAsync(SettingsPath, SettingsJson(settings));
        var mark = _output.Count;
        await Run("/ohmymetrics reload");

        var deadline = DateTime.UtcNow + ReloadTimeout;
        while (true)
        {
            var lines = _output.Skip(mark).Where(IsFromMod).ToList();
            var result = lines.FindIndex(IsReloadResult);
            if (result >= 0)
                return lines[..(result + 1)];
            if (DateTime.UtcNow >= deadline)
                throw new TimeoutException("The reload did not finish");

            await Task.Delay(TimeSpan.FromMilliseconds(100));
        }
    }

    public async Task Run(string command)
    {
        var wait = _lastCommand + CommandSpacing - DateTime.UtcNow;
        if (wait > TimeSpan.Zero)
            await Task.Delay(wait);

        await _process!.StandardInput.WriteLineAsync(command);
        await _process.StandardInput.FlushAsync();
        _lastCommand = DateTime.UtcNow;
    }

    public async Task<int> Stop()
    {
        await Run("/stop");
        await _process!.WaitForExitAsync().WaitAsync(StopTimeout);
        return _process.ExitCode;
    }

    private void OnOutput(string? line)
    {
        if (line is null)
            return;

        _output.Enqueue(line);
        if (line.Contains(RunningMarker, StringComparison.Ordinal))
            _running.TrySetResult();
    }

    private string SettingsJson((string Path, object Value)[] settings)
    {
        var root = new JsonObject();
        Set(root, "Prometheus.Port", PrometheusPort);
        foreach (var (path, value) in settings)
            Set(root, path, value);

        return root.ToJsonString();
    }

    private static void Set(JsonObject root, string path, object value)
    {
        var keys = path.Split('.');
        var node = root;
        foreach (var key in keys[..^1])
            node = (JsonObject)(node[key] ??= new JsonObject());

        node[keys[^1]] = JsonSerializer.SerializeToNode(value, value.GetType());
    }

    private static bool IsFromMod(string line) =>
        line.Contains("[ohmymetrics]", StringComparison.Ordinal);

    private static bool IsReloadResult(string line) =>
        line.Contains(ReloadedMarker, StringComparison.Ordinal)
        || line.Contains(NotLoadedMarker, StringComparison.Ordinal);
}
