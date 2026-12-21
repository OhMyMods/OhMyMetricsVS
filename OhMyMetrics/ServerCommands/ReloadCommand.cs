using OhMyMetrics.Core.Config;
using Vintagestory.API.Common;
using Vintagestory.API.Server;

namespace OhMyMetrics.ServerCommands;

internal sealed class ReloadCommand(
    ICoreServerAPI api,
    string modId,
    SettingsFile settingsFile,
    System.Func<Settings, IReadOnlyList<string>> apply,
    GameLogger log
) : IServerCommand
{
    private int _reloading;

    public string Name => "reload";

    public string Description => "Reload the settings file and restart the exporters";

    public TextCommandResult Handle(TextCommandCallingArgs args)
    {
        if (Interlocked.Exchange(ref _reloading, 1) == 1)
            return TextCommandResult.Error("A reload is already in progress");

        _ = Reload(args.Caller.Player as IServerPlayer, args.Caller.FromChatGroupId);
        return TextCommandResult.Success("Reloading the settings...");
    }

    internal static string Message(bool loaded, IReadOnlyList<string> exporters)
    {
        if (!loaded)
            return "The settings could not be loaded, see the server log.";

        return exporters.Count == 0
            ? "Settings reloaded, no exporter is running"
            : $"Settings reloaded, exporting via {string.Join(", ", exporters)}";
    }

    private async Task Reload(IServerPlayer? caller, int groupId)
    {
        IReadOnlyList<string>? exporters = null;
        try
        {
            exporters = await Task.Run(() =>
                settingsFile.Load() is { } settings ? apply(settings) : null
            );
        }
        catch (Exception e)
        {
            log.Error($"Reloading the settings failed: {e.Message}");
        }
        finally
        {
            Interlocked.Exchange(ref _reloading, 0);
        }

        var loaded = exporters is not null;
        var message = Message(loaded, exporters ?? []);
        log.Info(message);
        api.Event.EnqueueMainThreadTask(
            () =>
                caller?.SendMessage(
                    groupId,
                    message,
                    loaded ? EnumChatType.CommandSuccess : EnumChatType.CommandError
                ),
            $"{modId}-reload"
        );
    }
}
