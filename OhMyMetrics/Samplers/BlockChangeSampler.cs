using OhMyMetrics.Core.Measurements;
using OhMyMetrics.Core.Namespaces;
using OhMyMetrics.Core.Samplers;
using Vintagestory.API.Common;
using Vintagestory.API.Server;

namespace OhMyMetrics.Samplers;

internal sealed class BlockChangeSampler : EventSampler<BlockChanges>
{
    private readonly IServerEventAPI _events;

    public BlockChangeSampler(IServerEventAPI events)
        : base(WorldMetrics.BlockChanges)
    {
        _events = events;
        _events.DidPlaceBlock += OnPlaced;
        _events.DidBreakBlock += OnBroken;
    }

    public override void Dispose()
    {
        _events.DidPlaceBlock -= OnPlaced;
        _events.DidBreakBlock -= OnBroken;
        base.Dispose();
    }

    private void OnPlaced(
        IServerPlayer player,
        int oldBlockId,
        BlockSelection selection,
        ItemStack withItemStack
    ) => Record(new BlockChanges(Placed: 1));

    private void OnBroken(IServerPlayer player, int oldBlockId, BlockSelection selection) =>
        Record(new BlockChanges(Broken: 1));
}
