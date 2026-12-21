using Vintagestory.API.Common;

namespace OhMyMetrics.Tests;

public sealed class ServerIdTest : IDisposable
{
    private readonly TempDirectory _directory = new();
    private readonly RecordingLogger _logger = new();

    private string Resolve(string directory) =>
        ServerId.Resolve(directory, new GameLogger(_logger));

    private string IdFile => _directory.File(ServerId.FileName);

    [Fact]
    public void Missing_file_is_created_with_a_new_guid()
    {
        var id = Resolve(_directory.Path);

        Assert.True(Guid.TryParseExact(id, "D", out _));
        Assert.Equal(id, File.ReadAllText(IdFile));
        Assert.Empty(_logger.Entries);
    }

    [Fact]
    public void Existing_id_is_returned_trimmed_and_left_alone()
    {
        File.WriteAllText(IdFile, "  survival-1 \n");

        Assert.Equal("survival-1", Resolve(_directory.Path));
        Assert.Equal("  survival-1 \n", File.ReadAllText(IdFile));
    }

    [Fact]
    public void Second_run_returns_the_same_id()
    {
        var first = Resolve(_directory.Path);

        Assert.Equal(first, Resolve(_directory.Path));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" \n\t")]
    public void Empty_file_gets_a_new_id(string content)
    {
        File.WriteAllText(IdFile, content);

        var id = Resolve(_directory.Path);

        Assert.True(Guid.TryParseExact(id, "D", out _));
        Assert.Equal(id, File.ReadAllText(IdFile));
    }

    [Fact]
    public void Unwritable_location_gives_a_temporary_id_and_a_warning()
    {
        var missing = _directory.File("does-not-exist");

        var id = Resolve(missing);

        Assert.True(Guid.TryParseExact(id, "D", out _));
        Assert.False(Directory.Exists(missing));
        var entry = Assert.Single(_logger.Entries);
        Assert.Equal(EnumLogType.Warning, entry.Type);
        Assert.Contains(Path.Combine(missing, ServerId.FileName), entry.Message);
    }

    public void Dispose() => _directory.Dispose();
}
