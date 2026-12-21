using OhMyMetrics.Core.Measurements;
using OhMyMetrics.Core.Metrics;

namespace OhMyMetrics.Core.Namespaces;

public static class WorldMetrics
{
    public const string MeterName = "OhMyMetrics.World";

    public static readonly UpDownCounterMetric ChunkCount = new(
        MeterName,
        "vintagestory.world.chunk.count",
        "{chunk}",
        "Chunks the server has loaded"
    );

    public static readonly UpDownCounterMetric ChunkQueueLength = new(
        MeterName,
        "vintagestory.world.chunk.queue.length",
        "{chunk}",
        "Chunks waiting to be loaded or generated"
    );

    public static readonly CounterMetric ChunkGenerated = new(
        MeterName,
        "vintagestory.world.chunk.generated",
        "{chunk}",
        "Chunks the server has generated"
    )
    {
        Initial = 0,
    };

    public static readonly CounterMetric<ChunkGenerationPasses> ChunkGenerationPasses = new(
        MeterName,
        "vintagestory.world.chunk.generation.passes",
        "{pass}",
        "Generation passes the server has completed on chunks, including chunks it has not finished generating"
    )
    {
        Attributes = [AttributeKeys.WorldgenPass],
        Initial = new ChunkGenerationPasses(),
    };

    public static readonly CounterMetric ChunkLoaded = new(
        MeterName,
        "vintagestory.world.chunk.loaded",
        "{chunk}",
        "Chunks the server has brought into memory, read from the savegame or newly generated"
    )
    {
        Initial = 0,
    };

    public static readonly CounterMetric ChunkUnloaded = new(
        MeterName,
        "vintagestory.world.chunk.unloaded",
        "{chunk}",
        "Chunks the server has removed from memory"
    )
    {
        Initial = 0,
    };

    public static readonly UpDownCounterMetric<EntityCounts> EntityCount = new(
        MeterName,
        "vintagestory.world.entity.count",
        "{entity}",
        "Entities the server has loaded, players excluded"
    )
    {
        Attributes = [AttributeKeys.Domain, AttributeKeys.EntityKind],
        DetailAttribute = AttributeKeys.EntityCode,
        Detailed = detailed => detailed.EntityCount,
    };

    public static readonly CounterMetric<EntitySpawn> EntitySpawned = new(
        MeterName,
        "vintagestory.world.entity.spawned",
        "{entity}",
        "Entities that were created or loaded with their chunk, players excluded"
    )
    {
        Attributes = [AttributeKeys.Domain, AttributeKeys.EntityKind, AttributeKeys.SpawnReason],
        DetailAttribute = AttributeKeys.EntityCode,
        Detailed = detailed => detailed.EntitySpawned,
    };

    public static readonly CounterMetric<EntityDespawn> EntityDespawned = new(
        MeterName,
        "vintagestory.world.entity.despawned",
        "{entity}",
        "Entities that died, were removed or were unloaded with their chunk, players excluded"
    )
    {
        Attributes = [AttributeKeys.Domain, AttributeKeys.EntityKind, AttributeKeys.DespawnReason],
        DetailAttribute = AttributeKeys.EntityCode,
        Detailed = detailed => detailed.EntityDespawned,
    };

    public static readonly CounterMetric<BlockChanges> BlockChanges = new(
        MeterName,
        "vintagestory.world.block.changes",
        "{change}",
        "Blocks that players have placed or broken"
    )
    {
        Attributes = [AttributeKeys.BlockAction],
        Initial = new BlockChanges(),
    };

    public static readonly UpDownCounterMetric<BlockEntityCounts> BlockEntityCount = new(
        MeterName,
        "vintagestory.world.block_entity.count",
        "{block_entity}",
        "Block entities in the chunks the server has loaded"
    )
    {
        Attributes = [AttributeKeys.Domain],
        DetailAttribute = AttributeKeys.BlockCode,
        Detailed = detailed => detailed.BlockEntityCount,
    };

    public static readonly CounterMetric Saves = new(
        MeterName,
        "vintagestory.world.saves",
        "{save}",
        "Times the server has saved the world"
    )
    {
        Initial = 0,
    };

    public static readonly TimestampGaugeMetric SaveLastTimestamp = new(
        MeterName,
        "vintagestory.world.save.last.timestamp",
        "Time the server last saved the world, as Unix time"
    );

    public static readonly UpDownCounterMetric SaveSize = new(
        MeterName,
        "vintagestory.world.save.size",
        "By",
        "Size of the savegame file on disk"
    );
}
