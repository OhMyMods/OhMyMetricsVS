using OhMyMetrics.Core.Config;
using Vintagestory.API.Common;

namespace OhMyMetrics.Tests;

public sealed class SettingsFileTest : IDisposable
{
    private readonly TempDirectory _directory = new();
    private readonly RecordingLogger _logger = new();

    private const string FileName = "settings.json";

    private string ConfigPath => _directory.File(FileName);

    private Settings? Load(string? path = null) =>
        new SettingsFile(path ?? ConfigPath, new GameLogger(_logger)).Load();

    private static void AssertDefaults(Settings? settings) =>
        Assert.Equal(
            SettingsSerializer.Serialize(new Settings()),
            SettingsSerializer.Serialize(settings!)
        );

    [Fact]
    public void Missing_file_is_written_with_the_defaults_and_loaded()
    {
        var settings = Load();

        AssertDefaults(settings);
        Assert.Equal(SettingsSerializer.Serialize(new Settings()), File.ReadAllText(ConfigPath));
        Assert.Empty(_logger.Entries);
    }

    [Fact]
    public void Existing_file_is_loaded()
    {
        File.WriteAllText(ConfigPath, """{ "Prometheus": { "Port": 9000 } }""");

        Assert.Equal(9000, Load()!.Prometheus.Port);
        Assert.Empty(_logger.Entries);
    }

    [Fact]
    public void An_empty_server_name_is_left_empty()
    {
        File.WriteAllText(ConfigPath, """{ "ServerInfo": { "Name": "" } }""");

        Assert.Equal("", Load()!.ServerInfo.Name);
    }

    [Fact]
    public void Invalid_json_is_reported_and_nothing_is_loaded()
    {
        File.WriteAllText(ConfigPath, "{ not json");

        Assert.Null(Load());
        var entry = Assert.Single(_logger.Entries);
        Assert.Equal(EnumLogType.Error, entry.Type);
        Assert.StartsWith("Could not load mod settings", entry.Message);
    }

    [Fact]
    public void Each_validation_error_is_reported()
    {
        File.WriteAllText(ConfigPath, """{ "Prometheus": { "Port": 0, "Host": "not a host" } }""");

        Assert.Null(Load());
        Assert.Equal(2, _logger.Entries.Count);
        Assert.All(_logger.Entries, entry => Assert.Equal(EnumLogType.Error, entry.Type));
        Assert.Contains(_logger.Entries, entry =>
            entry.Message.StartsWith("[Prometheus.Port]:", StringComparison.Ordinal)
        );
        Assert.Contains(_logger.Entries, entry =>
            entry.Message.StartsWith("[Prometheus.Host]:", StringComparison.Ordinal)
        );
    }

    [Fact]
    public void Unwritable_default_file_is_a_warning_and_the_defaults_still_apply()
    {
        var settings = Load(_directory.File(Path.Combine("does-not-exist", FileName)));

        AssertDefaults(settings);
        var entry = Assert.Single(_logger.Entries);
        Assert.Equal(EnumLogType.Warning, entry.Type);
        Assert.StartsWith("Could not write the default settings", entry.Message);
    }

    public void Dispose() => _directory.Dispose();
}
