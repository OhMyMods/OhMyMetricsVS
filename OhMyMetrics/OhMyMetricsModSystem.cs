using OhMyMetrics.Core;
using OhMyMetrics.Core.Config;
using OhMyMetrics.Core.Samplers;
using OhMyMetrics.Samplers;
using OhMyMetrics.ServerCommands;
using Vintagestory.API.Common;
using Vintagestory.API.Server;

namespace OhMyMetrics;

public class OhMyMetricsModSystem : ModSystem, IDisposable
{
    private readonly Lock _sync = new();
    private IReadOnlyList<SamplerBase> _samplers = [];
    private MetricPipeline? _pipeline;
    private bool _disposed;

    public override bool ShouldLoad(EnumAppSide forSide) => forSide == EnumAppSide.Server;

    public override void StartServerSide(ICoreServerAPI api)
    {
        var log = new GameLogger(Mod.Logger);

        var settingsFile = new SettingsFile(
            Path.Combine(api.GetOrCreateDataPath("ModConfig"), $"{Mod.Info.ModID}.json"),
            log
        );
        var serverId = ServerId.Resolve(
            api.GetOrCreateDataPath(Path.Combine("ModData", Mod.Info.ModID)),
            log
        );
        var platform = new PlatformInfo(
            Mod.Info.Version,
            api.ModLoader.GetMod("game").Info.Version,
            serverId
        );
        GameScheduler scheduler = new TickScheduler(api.Event, Mod.Info.ModID).Schedule;
        _samplers =
        [
            new TickDurationSampler(api.World),
            new UptimeSampler(api.Server),
            new TickBudgetSampler(api.Server),
            new SuspendDurationSampler(api.Event, TimeProvider.System),
            new LogEntrySampler(api.World.Logger),
            new MemoryLimitSampler(api.World),
            new ErrorLimitSampler(api.World),
            new ChunkCountSampler(api.World),
            new ChunkQueueLengthSampler(api.WorldManager),
            new ChunkGenerationSampler(api.Event, api.WorldManager),
            new ChunkGenerationPassSampler(api.Event, api.WorldManager),
            new ChunkLoadSampler(api.Event),
            new ChunkUnloadSampler(api.Event, api.WorldManager),
            new EntityCountSampler(api.World),
            new EntitySpawnSampler(api.Event),
            new EntityDespawnSampler(api.Event),
            new BlockChangeSampler(api.Event),
            new BlockEntityCountSampler(api.World),
            new SaveSampler(api.Event),
            new SaveLastTimestampSampler(api.Event, TimeProvider.System),
            new SaveSizeSampler(api.WorldManager),
            new PlayerCountSampler(api.World),
            new PlayerLimitSampler(api.Server),
            new PlayerJoinSampler(api.Event),
            new PlayerDeathSampler(api.Event),
            new PlayerPingSampler(api.World),
            new NetworkIoSampler(api.World),
        ];

        new ModCommand(
            api,
            Mod.Info.ModID,
            Mod.Info.Name,
            [new ReloadCommand(api, Mod.Info.ModID, settingsFile, Apply, log)]
        ).Register();

        var settings = settingsFile.Load();
        if (settings is null)
            log.Error(
                $"{Mod.Info.Name} is disabled until the configuration is fixed. Run /{Mod.Info.ModID} reload afterwards"
            );
        else
            Apply(settings);

        IReadOnlyList<string> Apply(Settings applied)
        {
            lock (_sync)
            {
                if (_disposed)
                    return [];

                _pipeline?.Dispose();
                _pipeline = null;
                _pipeline = new MetricPipeline(applied, platform, _samplers, scheduler, log.Write);
                return _pipeline.ActiveExporters;
            }
        }
    }

    public override void Dispose()
    {
        lock (_sync)
        {
            _disposed = true;
            _pipeline?.Dispose();
            _pipeline = null;
        }

        foreach (var sampler in _samplers)
            sampler.Dispose();
    }
}
