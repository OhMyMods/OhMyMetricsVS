namespace OhMyMetrics.IntegrationTests;

public sealed class ServerWithPlayer : IAsyncLifetime
{
    private TestClient? _client;

    public GameServer Server { get; } = new();

    public async Task InitializeAsync()
    {
        await Server.InitializeAsync();
        _client = await TestClient.Join(Server.GamePort, "ConnectedPlayer");
        await Server.ReadMetricsUntil(scrape => scrape.Get(PlayerTest.PlayerJoined).Count == 1);
    }

    public async Task DisposeAsync()
    {
        if (_client is not null)
            await _client.DisposeAsync();

        await Server.DisposeAsync();
    }
}

public sealed class PlayerTest(ServerWithPlayer fixture) : IClassFixture<ServerWithPlayer>
{
    internal const string PlayerJoined = "vintagestory_player_joined_total";

    private const string PlayerCount = "vintagestory_player_count";
    private const string PlayerPing = "vintagestory_player_ping_seconds_count";
    private const string NetworkIo = "vintagestory_network_io_bytes_total";

    private readonly GameServer _server = fixture.Server;

    [Fact]
    public async Task Connected_player_is_counted()
    {
        var scrape = await _server.ReadMetricsUntil(scrape => scrape.Get(PlayerCount).Count == 1);

        Assert.Equal(1, scrape.Get(PlayerCount).Count);
    }

    [Fact]
    public async Task Player_who_left_is_no_longer_counted()
    {
        var client = await TestClient.Join(_server.GamePort, "LeavingPlayer");
        var joined = await _server.ReadMetricsUntil(scrape => scrape.Get(PlayerCount).Count == 2);
        await client.DisposeAsync();

        var left = await _server.ReadMetricsUntil(scrape => scrape.Get(PlayerCount).Count == 1);

        Assert.Equal(2, joined.Get(PlayerCount).Count);
        Assert.Equal(1, left.Get(PlayerCount).Count);
    }

    [Fact]
    public async Task Join_is_counted()
    {
        var before = (await _server.ReadMetrics()).Get(PlayerJoined).Count;

        await using var client = await TestClient.Join(_server.GamePort, "JoiningPlayer");
        var scrape = await _server.ReadMetricsUntil(scrape =>
            scrape.Get(PlayerJoined).Count == before + 1
        );

        Assert.Equal(before + 1, scrape.Get(PlayerJoined).Count);
    }

    [Fact]
    public async Task Ping_is_recorded()
    {
        var scrape = await _server.ReadMetricsUntil(scrape => scrape.Names.Contains(PlayerPing));

        Assert.True(scrape.Get(PlayerPing).Count > 0);
    }

    [Theory]
    [InlineData("transmit")]
    [InlineData("receive")]
    public async Task Tcp_traffic_is_counted(string direction)
    {
        var scrape = await _server.ReadMetricsUntil(scrape => TcpBytes(scrape, direction) > 0);

        Assert.True(TcpBytes(scrape, direction) > 0);
    }

    private static long TcpBytes(Scrape scrape, string direction) =>
        scrape
            .Samples.Single(sample =>
                sample.Name == NetworkIo
                && sample.Labels["network_transport"] == "tcp"
                && sample.Labels["network_io_direction"] == direction
            )
            .Count;
}
