using OhMyMetrics.ServerCommands;

namespace OhMyMetrics.Tests.ServerCommands;

public sealed class ReloadCommandTest : IDisposable
{
    private readonly TempDirectory _directory = new();
    private readonly ReloadCommand _command;

    public ReloadCommandTest()
    {
        var log = new GameLogger(new RecordingLogger());
        _command = new ReloadCommand(
            null!,
            "ohmymetrics",
            new SettingsFile(_directory.File("settings.json"), log),
            _ => [],
            log
        );
    }

    [Fact]
    public void Is_the_reload_subcommand()
    {
        Assert.Equal("reload", _command.Name);
        Assert.NotEmpty(_command.Description);
    }

    [Fact]
    public void Message_lists_the_exporters_after_a_successful_reload() =>
        Assert.Equal(
            "Settings reloaded, exporting via Prometheus[localhost:10300], OpenTelemetry[Grpc]",
            ReloadCommand.Message(
                loaded: true,
                ["Prometheus[localhost:10300]", "OpenTelemetry[Grpc]"]
            )
        );

    [Fact]
    public void Message_says_when_nothing_is_exported() =>
        Assert.Equal(
            "Settings reloaded, no exporter is running",
            ReloadCommand.Message(loaded: true, [])
        );

    [Fact]
    public void Message_points_to_the_log_when_the_settings_are_invalid() =>
        Assert.Equal(
            "The settings could not be loaded, see the server log.",
            ReloadCommand.Message(loaded: false, ["Prometheus[localhost:10300]"])
        );

    public void Dispose() => _directory.Dispose();
}
