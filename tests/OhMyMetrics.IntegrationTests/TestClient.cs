using System.Buffers.Binary;
using System.Net;
using System.Net.Sockets;
using Vintagestory.API.Config;

namespace OhMyMetrics.IntegrationTests;

public sealed class TestClient : IAsyncDisposable
{
    private static readonly TimeSpan JoinTimeout = TimeSpan.FromSeconds(30);

    private readonly TcpClient _tcp = new() { NoDelay = true };
    private readonly CancellationTokenSource _closing = new();
    private readonly TaskCompletionSource _playing = new(
        TaskCreationOptions.RunContinuationsAsynchronously
    );
    private readonly string _playerName;
    private readonly string _playerUid;
    private Task _receiving = Task.CompletedTask;
    private bool _joinRequested;

    private TestClient(string playerName)
    {
        _playerName = playerName;
        _playerUid = $"test-{playerName}";
    }

    public static async Task<TestClient> Join(int port, string playerName)
    {
        var client = new TestClient(playerName);
        try
        {
            await client.Connect(port);
            return client;
        }
        catch
        {
            await client.DisposeAsync();
            throw;
        }
    }

    public async ValueTask DisposeAsync()
    {
        await _closing.CancelAsync();
        _tcp.Dispose();
        await _receiving;
        _closing.Dispose();
    }

    private async Task Connect(int port)
    {
        await _tcp.ConnectAsync(IPAddress.Loopback, port);
        await Send(
            new Packet_Client
            {
                Id = Packet_ClientIdEnum.PlayerIdentification,
                Identification = new Packet_ClientIdentification
                {
                    Playername = _playerName,
                    PlayerUID = _playerUid,
                    MpToken = "",
                    MdProtocolVersion = GameVersion.ShortGameVersion,
                    NetworkVersion = GameVersion.NetworkVersion,
                    ShortGameVersion = GameVersion.ShortGameVersion,
                    ViewDistance = 32,
                },
            }
        );
        _receiving = Receive();
        await _playing.Task.WaitAsync(JoinTimeout);
    }

    private async Task Receive()
    {
        var stream = _tcp.GetStream();
        var header = new byte[4];
        try
        {
            while (true)
            {
                await stream.ReadExactlyAsync(header, _closing.Token);
                var length = BinaryPrimitives.ReadInt32BigEndian(header);
                var compressed = length < 0;
                var payload = new byte[length & int.MaxValue];
                await stream.ReadExactlyAsync(payload, _closing.Token);
                if (compressed)
                    continue;

                await Handle(
                    Packet_ServerSerializer.DeserializeBuffer(
                        payload,
                        payload.Length,
                        new Packet_Server()
                    )
                );
            }
        }
        catch (Exception e)
            when (e is OperationCanceledException or IOException or ObjectDisposedException)
        {
            _playing.TrySetException(
                new InvalidOperationException(
                    $"The connection closed before {_playerName} was playing: {e.Message}"
                )
            );
        }
    }

    private async Task Handle(Packet_Server packet)
    {
        switch (packet.Id)
        {
            case Packet_ServerIdEnum.ServerReady when !_joinRequested:
                _joinRequested = true;
                await Send(
                    new Packet_Client
                    {
                        Id = Packet_ClientIdEnum.RequestJoin,
                        RequestJoin = new Packet_ClientRequestJoin { Language = "en" },
                    }
                );
                break;
            case Packet_ServerIdEnum.PlayerData
                when packet.PlayerData?.PlayerUID == _playerUid && !_playing.Task.IsCompleted:
                await Send(new Packet_Client { Id = Packet_ClientIdEnum.ClientLoaded });
                await Send(new Packet_Client { Id = Packet_ClientIdEnum.ClientPlaying });
                await Send(new Packet_Client { Id = Packet_ClientIdEnum.RequestPositionTCP });
                _playing.TrySetResult();
                break;
            case Packet_ServerIdEnum.Ping:
                await Send(
                    new Packet_Client
                    {
                        Id = Packet_ClientIdEnum.PingReply,
                        PingReply = new Packet_ClientPingReply(),
                    }
                );
                break;
            case Packet_ServerIdEnum.DisconnectPlayer:
                throw new IOException(
                    $"Disconnected by the server: {packet.DisconnectPlayer?.DisconnectReason}"
                );
        }
    }

    private async Task Send(Packet_Client packet)
    {
        var data = Packet_ClientSerializer.SerializeToBytes(packet);
        var frame = new byte[data.Length + 4];
        BinaryPrimitives.WriteInt32BigEndian(frame, data.Length);
        data.CopyTo(frame, 4);
        await _tcp.GetStream().WriteAsync(frame, _closing.Token);
    }
}
