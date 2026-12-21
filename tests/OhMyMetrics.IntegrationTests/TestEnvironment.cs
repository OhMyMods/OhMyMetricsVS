using System.IO.Compression;
using System.Net;
using System.Net.Sockets;
using System.Text.Json;

namespace OhMyMetrics.IntegrationTests;

internal static class TestEnvironment
{
    private const int FirstPort = 20000;
    private const int LastPort = 29999;

    private static readonly HashSet<int> HandedOutPorts = [];

    public static string RepositoryPath { get; } = FindRepository();

    public static string GamePath { get; } =
        Environment.GetEnvironmentVariable("VINTAGE_STORY") is { Length: > 0 } path
            ? path
            : Path.Combine(RepositoryPath, ".vintagestory");

    public static string BundlePath { get; } =
        Environment.GetEnvironmentVariable("OHMYMETRICS_BUNDLE") is { Length: > 0 } path
            ? path
            : FindBundle();

    public static string BundleVersion { get; } = ReadBundleVersion();

    public static bool KeepServerData { get; } =
        Environment.GetEnvironmentVariable("OHMYMETRICS_KEEP_SERVER_DATA") is { Length: > 0 };

    public static string DotnetPath { get; } =
        Environment.GetEnvironmentVariable("DOTNET_HOST_PATH") is { Length: > 0 } path ? path
        : Path.GetFileNameWithoutExtension(Environment.ProcessPath) == "dotnet"
            ? Environment.ProcessPath!
        : "dotnet";

    public static int FreePort()
    {
        while (true)
        {
            var port = Random.Shared.Next(FirstPort, LastPort + 1);
            lock (HandedOutPorts)
            {
                if (!HandedOutPorts.Add(port))
                    continue;
            }

            if (IsFree(port))
                return port;
        }
    }

    private static bool IsFree(int port)
    {
        try
        {
            using var tcp = new TcpListener(IPAddress.Loopback, port);
            tcp.Start();
            using var udp = new UdpClient(new IPEndPoint(IPAddress.Loopback, port));
            return true;
        }
        catch (SocketException)
        {
            return false;
        }
    }

    private static string FindRepository()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (
            directory is not null
            && !File.Exists(Path.Combine(directory.FullName, "OhMyMetrics.slnx"))
        )
            directory = directory.Parent;

        return directory?.FullName
            ?? throw new InvalidOperationException(
                $"No OhMyMetrics.slnx found above {AppContext.BaseDirectory}"
            );
    }

    private static string FindBundle()
    {
        var directory = Path.Combine(RepositoryPath, "OhMyMetrics", "bin", "Release");
        var bundles = Directory.Exists(directory) ? Directory.GetFiles(directory, "*.zip") : [];
        return bundles.Length == 1
            ? bundles[0]
            : throw new InvalidOperationException(
                $"Expected one bundle in {directory}, found {bundles.Length}. "
                    + "Run 'dotnet build OhMyMetrics -c Release -t:PackageMod' or set OHMYMETRICS_BUNDLE."
            );
    }

    private static string ReadBundleVersion()
    {
        using var bundle = ZipFile.OpenRead(BundlePath);
        var entry = bundle.GetEntry("modinfo.json")
            ?? throw new InvalidOperationException($"{BundlePath} has no modinfo.json");
        using var stream = entry.Open();
        using var modInfo = JsonDocument.Parse(stream);
        return modInfo.RootElement.GetProperty("version").GetString()!;
    }
}
