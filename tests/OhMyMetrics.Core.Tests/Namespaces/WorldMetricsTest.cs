using OhMyMetrics.Core.Config;
using OhMyMetrics.Core.Measurements;
using OhMyMetrics.Core.Metrics;
using OhMyMetrics.Core.Namespaces;

namespace OhMyMetrics.Core.Tests.Namespaces;

public sealed class WorldMetricsTest
{
    public static TheoryData<MetricBase> All =>
        new()
        {
            WorldMetrics.ChunkCount,
            WorldMetrics.ChunkQueueLength,
            WorldMetrics.ChunkGenerated,
            WorldMetrics.ChunkGenerationPasses,
            WorldMetrics.ChunkLoaded,
            WorldMetrics.ChunkUnloaded,
            WorldMetrics.EntityCount,
            WorldMetrics.EntitySpawned,
            WorldMetrics.EntityDespawned,
            WorldMetrics.BlockChanges,
            WorldMetrics.BlockEntityCount,
            WorldMetrics.Saves,
            WorldMetrics.SaveLastTimestamp,
            WorldMetrics.SaveSize,
        };

    public static TheoryData<MetricBase> WithoutAttributes =>
        new()
        {
            WorldMetrics.ChunkCount,
            WorldMetrics.ChunkQueueLength,
            WorldMetrics.ChunkGenerated,
            WorldMetrics.ChunkLoaded,
            WorldMetrics.ChunkUnloaded,
            WorldMetrics.Saves,
            WorldMetrics.SaveLastTimestamp,
            WorldMetrics.SaveSize,
        };

    [Theory]
    [MemberData(nameof(All))]
    public void Every_metric_belongs_to_the_world_meter_and_is_described(MetricBase metric)
    {
        Assert.Equal("OhMyMetrics.World", metric.MeterName);
        Assert.False(string.IsNullOrWhiteSpace(metric.Description));
    }

    [Theory]
    [MemberData(nameof(WithoutAttributes))]
    public void Metrics_without_attributes_declare_none(MetricBase metric)
    {
        Assert.Empty(metric.Attributes);
        Assert.Null(metric.DetailAttribute);
        Assert.Null(metric.Detailed);
    }

    [Fact]
    public void Chunk_count_is_an_up_down_counter_counted_in_chunks()
    {
        UpDownCounterMetric metric = WorldMetrics.ChunkCount;

        Assert.Equal("vintagestory.world.chunk.count", metric.Name);
        Assert.Equal("{chunk}", metric.Unit);
    }

    [Fact]
    public void Chunk_queue_length_is_an_up_down_counter_counted_in_chunks()
    {
        UpDownCounterMetric metric = WorldMetrics.ChunkQueueLength;

        Assert.Equal("vintagestory.world.chunk.queue.length", metric.Name);
        Assert.Equal("{chunk}", metric.Unit);
    }

    [Fact]
    public void Chunk_generated_is_a_counter_counted_in_chunks()
    {
        CounterMetric metric = WorldMetrics.ChunkGenerated;

        Assert.Equal("vintagestory.world.chunk.generated", metric.Name);
        Assert.Equal("{chunk}", metric.Unit);
    }

    [Fact]
    public void Chunk_generated_starts_at_zero()
    {
        Assert.Equal(0L, WorldMetrics.ChunkGenerated.Initial);
    }

    [Fact]
    public void Chunk_loaded_is_a_counter_counted_in_chunks()
    {
        CounterMetric metric = WorldMetrics.ChunkLoaded;

        Assert.Equal("vintagestory.world.chunk.loaded", metric.Name);
        Assert.Equal("{chunk}", metric.Unit);
    }

    [Fact]
    public void Chunk_loaded_starts_at_zero()
    {
        Assert.Equal(0L, WorldMetrics.ChunkLoaded.Initial);
    }

    [Fact]
    public void Chunk_unloaded_is_a_counter_counted_in_chunks()
    {
        CounterMetric metric = WorldMetrics.ChunkUnloaded;

        Assert.Equal("vintagestory.world.chunk.unloaded", metric.Name);
        Assert.Equal("{chunk}", metric.Unit);
    }

    [Fact]
    public void Chunk_unloaded_starts_at_zero()
    {
        Assert.Equal(0L, WorldMetrics.ChunkUnloaded.Initial);
    }

    [Fact]
    public void Chunk_generation_passes_is_a_counter_counted_in_passes()
    {
        CounterMetric<ChunkGenerationPasses> metric = WorldMetrics.ChunkGenerationPasses;

        Assert.Equal("vintagestory.world.chunk.generation.passes", metric.Name);
        Assert.Equal("{pass}", metric.Unit);
    }

    [Fact]
    public void Chunk_generation_passes_export_the_pass_and_have_no_detail()
    {
        Assert.Equal(["vintagestory.worldgen.pass"], WorldMetrics.ChunkGenerationPasses.Attributes);
        Assert.Null(WorldMetrics.ChunkGenerationPasses.DetailAttribute);
        Assert.Null(WorldMetrics.ChunkGenerationPasses.Detailed);
    }

    [Fact]
    public void A_chunk_generation_passes_sample_sends_exactly_the_declared_keys() =>
        SampleAssert.SendsExactlyTheDeclaredKeys(
            WorldMetrics.ChunkGenerationPasses,
            new ChunkGenerationPasses(Terrain: 8, PreDone: 8)
        );

    [Fact]
    public void Chunk_generation_passes_start_every_pass_at_zero()
    {
        var initial = Assert.NotNull(WorldMetrics.ChunkGenerationPasses.Initial);

        var measurements = initial.ToMeasurements();

        Assert.Equal(5, measurements.Length);
        Assert.All(measurements, measurement => Assert.Equal(0, measurement.Value));
    }

    [Fact]
    public void Block_changes_is_a_counter_counted_in_changes()
    {
        CounterMetric<BlockChanges> metric = WorldMetrics.BlockChanges;

        Assert.Equal("vintagestory.world.block.changes", metric.Name);
        Assert.Equal("{change}", metric.Unit);
    }

    [Fact]
    public void Block_changes_export_the_action_and_have_no_detail()
    {
        Assert.Equal(["vintagestory.block.action"], WorldMetrics.BlockChanges.Attributes);
        Assert.Null(WorldMetrics.BlockChanges.DetailAttribute);
        Assert.Null(WorldMetrics.BlockChanges.Detailed);
    }

    [Fact]
    public void A_block_changes_sample_sends_exactly_the_declared_keys() =>
        SampleAssert.SendsExactlyTheDeclaredKeys(
            WorldMetrics.BlockChanges,
            new BlockChanges(Placed: 1, Broken: 2)
        );

    [Fact]
    public void Block_changes_start_every_action_at_zero()
    {
        var initial = Assert.NotNull(WorldMetrics.BlockChanges.Initial);

        var measurements = initial.ToMeasurements();

        Assert.Equal(2, measurements.Length);
        Assert.All(measurements, measurement => Assert.Equal(0, measurement.Value));
    }

    [Fact]
    public void Block_entity_count_is_an_up_down_counter_counted_in_block_entities()
    {
        UpDownCounterMetric<BlockEntityCounts> metric = WorldMetrics.BlockEntityCount;

        Assert.Equal("vintagestory.world.block_entity.count", metric.Name);
        Assert.Equal("{block_entity}", metric.Unit);
    }

    [Fact]
    public void Block_entity_count_exports_the_domain_and_keeps_the_block_code_as_detail()
    {
        Assert.Equal(["vintagestory.domain"], WorldMetrics.BlockEntityCount.Attributes);
        Assert.Equal("vintagestory.block.code", WorldMetrics.BlockEntityCount.DetailAttribute);
    }

    [Fact]
    public void Block_entity_count_detail_is_switched_by_its_own_setting()
    {
        var detailed = Assert.IsType<Func<DetailedMonitoringSettings, bool>>(
            WorldMetrics.BlockEntityCount.Detailed
        );

        Assert.True(detailed(new DetailedMonitoringSettings { BlockEntityCount = true }));
        Assert.False(
            detailed(
                new DetailedMonitoringSettings
                {
                    EntityCount = true,
                    EntitySpawned = true,
                    EntityDespawned = true,
                }
            )
        );
    }

    [Fact]
    public void Counted_block_entities_are_exported_with_their_block_code_only_when_monitored_in_detail()
    {
        Assert.Equal(
            ["vintagestory.domain"],
            WorldMetrics.BlockEntityCount.ExportedAttributes(new DetailedMonitoringSettings())
        );
        Assert.Equal(
            ["vintagestory.domain", "vintagestory.block.code"],
            WorldMetrics.BlockEntityCount.ExportedAttributes(
                new DetailedMonitoringSettings { BlockEntityCount = true }
            )
        );
    }

    [Fact]
    public void Block_entity_counts_send_exactly_the_declared_keys() =>
        SampleAssert.SendsExactlyTheDeclaredKeys(
            WorldMetrics.BlockEntityCount,
            new BlockEntityCounts(
                new Dictionary<BlockEntityCountKey, long> { [new("game", "game:chest-east")] = 3 }
            )
        );

    [Fact]
    public void Saves_is_a_counter_counted_in_saves()
    {
        CounterMetric metric = WorldMetrics.Saves;

        Assert.Equal("vintagestory.world.saves", metric.Name);
        Assert.Equal("{save}", metric.Unit);
    }

    [Fact]
    public void Saves_start_at_zero()
    {
        Assert.Equal(0L, WorldMetrics.Saves.Initial);
    }

    [Fact]
    public void Save_last_timestamp_is_a_timestamp_gauge_in_seconds()
    {
        TimestampGaugeMetric metric = WorldMetrics.SaveLastTimestamp;

        Assert.Equal("vintagestory.world.save.last.timestamp", metric.Name);
        Assert.Equal("s", metric.Unit);
    }

    [Fact]
    public void Save_size_is_an_up_down_counter_in_bytes()
    {
        UpDownCounterMetric metric = WorldMetrics.SaveSize;

        Assert.Equal("vintagestory.world.save.size", metric.Name);
        Assert.Equal("By", metric.Unit);
    }

    [Fact]
    public void Entity_count_is_an_up_down_counter_counted_in_entities()
    {
        UpDownCounterMetric<EntityCounts> metric = WorldMetrics.EntityCount;

        Assert.Equal("vintagestory.world.entity.count", metric.Name);
        Assert.Equal("{entity}", metric.Unit);
    }

    [Fact]
    public void Entity_count_exports_domain_and_kind_and_keeps_the_code_as_detail()
    {
        Assert.Equal(
            ["vintagestory.domain", "vintagestory.entity.kind"],
            WorldMetrics.EntityCount.Attributes
        );
        Assert.Equal("vintagestory.entity.code", WorldMetrics.EntityCount.DetailAttribute);
    }

    [Fact]
    public void Entity_count_detail_is_switched_by_its_own_setting()
    {
        var detailed = Assert.IsType<Func<DetailedMonitoringSettings, bool>>(
            WorldMetrics.EntityCount.Detailed
        );

        Assert.True(detailed(new DetailedMonitoringSettings { EntityCount = true }));
        Assert.False(
            detailed(
                new DetailedMonitoringSettings
                {
                    EntitySpawned = true,
                    EntityDespawned = true,
                    BlockEntityCount = true,
                }
            )
        );
    }

    [Fact]
    public void Counted_entities_are_exported_with_their_code_only_when_monitored_in_detail()
    {
        Assert.Equal(
            ["vintagestory.domain", "vintagestory.entity.kind"],
            WorldMetrics.EntityCount.ExportedAttributes(new DetailedMonitoringSettings())
        );
        Assert.Equal(
            ["vintagestory.domain", "vintagestory.entity.kind", "vintagestory.entity.code"],
            WorldMetrics.EntityCount.ExportedAttributes(
                new DetailedMonitoringSettings { EntityCount = true }
            )
        );
    }

    [Fact]
    public void Entity_counts_send_exactly_the_declared_keys() =>
        SampleAssert.SendsExactlyTheDeclaredKeys(
            WorldMetrics.EntityCount,
            new EntityCounts(
                new Dictionary<EntityCountKey, long>
                {
                    [new("game", "creature", "game:wolf-male")] = 3,
                }
            )
        );

    [Fact]
    public void Entity_spawned_is_a_counter_counted_in_entities()
    {
        CounterMetric<EntitySpawn> metric = WorldMetrics.EntitySpawned;

        Assert.Equal("vintagestory.world.entity.spawned", metric.Name);
        Assert.Equal("{entity}", metric.Unit);
        Assert.Null(metric.Initial);
    }

    [Fact]
    public void Entity_spawned_exports_domain_kind_and_reason_and_keeps_the_code_as_detail()
    {
        Assert.Equal(
            ["vintagestory.domain", "vintagestory.entity.kind", "vintagestory.spawn.reason"],
            WorldMetrics.EntitySpawned.Attributes
        );
        Assert.Equal("vintagestory.entity.code", WorldMetrics.EntitySpawned.DetailAttribute);
    }

    [Fact]
    public void Entity_spawned_detail_is_switched_by_its_own_setting()
    {
        var detailed = Assert.IsType<Func<DetailedMonitoringSettings, bool>>(
            WorldMetrics.EntitySpawned.Detailed
        );

        Assert.True(detailed(new DetailedMonitoringSettings { EntitySpawned = true }));
        Assert.False(
            detailed(new DetailedMonitoringSettings { EntityCount = true, EntityDespawned = true })
        );
    }

    [Fact]
    public void Spawned_entities_are_exported_with_their_code_only_when_monitored_in_detail()
    {
        Assert.Equal(
            ["vintagestory.domain", "vintagestory.entity.kind", "vintagestory.spawn.reason"],
            WorldMetrics.EntitySpawned.ExportedAttributes(new DetailedMonitoringSettings())
        );
        Assert.Equal(
            [
                "vintagestory.domain",
                "vintagestory.entity.kind",
                "vintagestory.spawn.reason",
                "vintagestory.entity.code",
            ],
            WorldMetrics.EntitySpawned.ExportedAttributes(
                new DetailedMonitoringSettings { EntitySpawned = true }
            )
        );
    }

    [Fact]
    public void An_entity_spawn_sends_exactly_the_declared_keys() =>
        SampleAssert.SendsExactlyTheDeclaredKeys(
            WorldMetrics.EntitySpawned,
            new EntitySpawn("game", "creature", "created", "game:wolf-male")
        );

    [Fact]
    public void Entity_despawned_is_a_counter_counted_in_entities()
    {
        CounterMetric<EntityDespawn> metric = WorldMetrics.EntityDespawned;

        Assert.Equal("vintagestory.world.entity.despawned", metric.Name);
        Assert.Equal("{entity}", metric.Unit);
        Assert.Null(metric.Initial);
    }

    [Fact]
    public void Entity_despawned_exports_domain_kind_and_reason_and_keeps_the_code_as_detail()
    {
        Assert.Equal(
            ["vintagestory.domain", "vintagestory.entity.kind", "vintagestory.despawn.reason"],
            WorldMetrics.EntityDespawned.Attributes
        );
        Assert.Equal("vintagestory.entity.code", WorldMetrics.EntityDespawned.DetailAttribute);
    }

    [Fact]
    public void Entity_despawned_detail_is_switched_by_its_own_setting()
    {
        var detailed = Assert.IsType<Func<DetailedMonitoringSettings, bool>>(
            WorldMetrics.EntityDespawned.Detailed
        );

        Assert.True(detailed(new DetailedMonitoringSettings { EntityDespawned = true }));
        Assert.False(
            detailed(new DetailedMonitoringSettings { EntityCount = true, EntitySpawned = true })
        );
    }

    [Fact]
    public void Despawned_entities_are_exported_with_their_code_only_when_monitored_in_detail()
    {
        Assert.Equal(
            ["vintagestory.domain", "vintagestory.entity.kind", "vintagestory.despawn.reason"],
            WorldMetrics.EntityDespawned.ExportedAttributes(new DetailedMonitoringSettings())
        );
        Assert.Equal(
            [
                "vintagestory.domain",
                "vintagestory.entity.kind",
                "vintagestory.despawn.reason",
                "vintagestory.entity.code",
            ],
            WorldMetrics.EntityDespawned.ExportedAttributes(
                new DetailedMonitoringSettings { EntityDespawned = true }
            )
        );
    }

    [Fact]
    public void An_entity_despawn_sends_exactly_the_declared_keys() =>
        SampleAssert.SendsExactlyTheDeclaredKeys(
            WorldMetrics.EntityDespawned,
            new EntityDespawn("game", "creature", "death", "game:wolf-male")
        );
}
