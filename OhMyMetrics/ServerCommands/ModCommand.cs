using Vintagestory.API.Server;

namespace OhMyMetrics.ServerCommands;

internal sealed class ModCommand(
    ICoreServerAPI api,
    string modId,
    string modName,
    IReadOnlyList<IServerCommand> commands
)
{
    public void Register()
    {
        var root = api
            .ChatCommands.Create(modId)
            .WithDescription($"Manage {modName}")
            .RequiresPrivilege(Privilege.controlserver);

        foreach (var command in commands)
            root.BeginSubCommand(command.Name)
                .WithDescription(command.Description)
                .HandleWith(command.Handle)
                .EndSubCommand();
    }
}
