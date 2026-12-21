namespace OhMyMetrics.Core.Tests;

internal static class TestPlatform
{
    public static readonly PlatformInfo Info = new("0.1.0", "1.22.0", "generated-server-id")
    {
        RuntimeName = ".NET",
        RuntimeVersion = "10.0.0",
        OsType = "linux",
        OsDescription = "Test OS 1.0",
    };
}
