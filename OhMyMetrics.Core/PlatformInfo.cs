using System.Runtime.InteropServices;

namespace OhMyMetrics.Core;

public sealed record PlatformInfo(string ModVersion, string GameVersion, string ServerId)
{
    public string RuntimeName { get; init; } = ".NET";
    public string RuntimeVersion { get; init; } = Environment.Version.ToString();
    public string OsType { get; init; } =
        OperatingSystem.IsWindows() ? "windows"
        : OperatingSystem.IsMacOS() ? "darwin"
        : "linux";
    public string OsDescription { get; init; } = RuntimeInformation.OSDescription;
}
