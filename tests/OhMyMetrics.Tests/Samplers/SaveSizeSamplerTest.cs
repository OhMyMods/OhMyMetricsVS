using NSubstitute;
using OhMyMetrics.Core.Namespaces;
using OhMyMetrics.Samplers;
using Vintagestory.API.Server;

namespace OhMyMetrics.Tests.Samplers;

public sealed class SaveSizeSamplerTest : IDisposable
{
    private readonly TempDirectory _directory = new();
    private readonly IWorldManagerAPI _worldManager = Substitute.For<IWorldManagerAPI>();

    public SaveSizeSamplerTest()
    {
        _worldManager.CurrentWorldFilepath.Returns(_directory.File("world.vcdbs"));
    }

    [Fact]
    public void Feeds_the_save_size_metric()
    {
        Assert.Same(WorldMetrics.SaveSize, new SaveSizeSampler(null!).Metric);
    }

    [Fact]
    public void Samples_every_thirty_seconds()
    {
        Assert.Equal(TimeSpan.FromSeconds(30), new SaveSizeSampler(null!).Interval);
    }

    [Fact]
    public void Samples_twenty_seconds_after_the_entity_count()
    {
        Assert.Equal(TimeSpan.FromSeconds(20), new SaveSizeSampler(null!).Delay);
    }

    [Fact]
    public void Reports_the_size_of_the_savegame_file_in_bytes()
    {
        File.WriteAllBytes(_directory.File("world.vcdbs"), new byte[4096]);
        var sampler = new SaveSizeSampler(_worldManager);

        Assert.Equal(4096, sampler.Read());
    }

    [Fact]
    public void Reports_the_current_size_after_the_file_has_grown()
    {
        var sampler = new SaveSizeSampler(_worldManager);
        File.WriteAllBytes(_directory.File("world.vcdbs"), new byte[4096]);
        sampler.Read();
        File.WriteAllBytes(_directory.File("world.vcdbs"), new byte[10_000]);

        Assert.Equal(10_000, sampler.Read());
    }

    [Fact]
    public void Reports_zero_when_the_savegame_file_no_longer_exists()
    {
        var sampler = new SaveSizeSampler(_worldManager);
        File.WriteAllBytes(_directory.File("world.vcdbs"), new byte[4096]);
        sampler.Read();
        File.Delete(_directory.File("world.vcdbs"));

        Assert.Equal(0, sampler.Read());
    }

    public void Dispose() => _directory.Dispose();
}
