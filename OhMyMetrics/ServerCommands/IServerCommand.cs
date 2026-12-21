using Vintagestory.API.Common;

namespace OhMyMetrics.ServerCommands;

internal interface IServerCommand
{
    string Name { get; }

    string Description { get; }

    TextCommandResult Handle(TextCommandCallingArgs args);
}
