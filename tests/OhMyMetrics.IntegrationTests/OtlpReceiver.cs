using System.Collections.Concurrent;
using System.IO.Compression;
using System.Net;
using System.Text;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Server.Kestrel.Core;

namespace OhMyMetrics.IntegrationTests;

public sealed record OtlpRequest(
    string Protocol,
    string Path,
    string? ContentType,
    IReadOnlyDictionary<string, string> Headers,
    bool Compressed,
    byte[] Body
)
{
    public const int Delta = 1;
    public const int Cumulative = 2;

    private const int ResourceMetricsField = 1;
    private const int ScopeMetricsField = 2;
    private const int MetricsField = 2;
    private const int NameField = 1;
    private const int SumField = 7;
    private const int HistogramField = 9;
    private const int TemporalityField = 2;

    public bool Contains(string text) => Body.AsSpan().IndexOf(Encoding.UTF8.GetBytes(text)) >= 0;

    public int? Temporality(string metricName) =>
        Protobuf
            .Messages(Body, ResourceMetricsField)
            .SelectMany(resource => Protobuf.Messages(resource, ScopeMetricsField))
            .SelectMany(scope => Protobuf.Messages(scope, MetricsField))
            .Where(metric =>
                Protobuf
                    .Messages(metric, NameField)
                    .Any(name => Encoding.UTF8.GetString(name.Span) == metricName)
            )
            .SelectMany(metric =>
                Protobuf
                    .Messages(metric, SumField)
                    .Concat(Protobuf.Messages(metric, HistogramField))
            )
            .SelectMany(data => Protobuf.Numbers(data, TemporalityField))
            .Select(temporality => (int?)temporality)
            .FirstOrDefault();
}

public sealed class OtlpReceiver : IAsyncDisposable
{
    public const string Http = "HttpProtobuf";
    public const string Grpc = "Grpc";

    private static readonly TimeSpan ReceiveTimeout = TimeSpan.FromSeconds(30);

    private readonly int _httpPort = TestEnvironment.FreePort();
    private readonly int _grpcPort = TestEnvironment.FreePort();
    private readonly ConcurrentQueue<OtlpRequest> _requests = new();
    private readonly WebApplication _app;

    public OtlpReceiver()
    {
        var builder = WebApplication.CreateEmptyBuilder(new WebApplicationOptions());
        builder
            .WebHost.UseKestrelCore()
            .ConfigureKestrel(kestrel =>
            {
                kestrel.Listen(IPAddress.Loopback, _httpPort, listen =>
                    listen.Protocols = HttpProtocols.Http1
                );
                kestrel.Listen(IPAddress.Loopback, _grpcPort, listen =>
                    listen.Protocols = HttpProtocols.Http2
                );
            });
        _app = builder.Build();
        _app.Run(Handle);
    }

    public TimeSpan ReplyDelay { get; set; }

    public string Url(string protocol) =>
        $"http://127.0.0.1:{(protocol == Grpc ? _grpcPort : _httpPort)}";

    public Task Start() => _app.StartAsync();

    public async ValueTask DisposeAsync()
    {
        await _app.StopAsync();
        await _app.DisposeAsync();
    }

    public void Clear() => _requests.Clear();

    public IReadOnlyList<OtlpRequest> Requests(string protocol) =>
        [.. _requests.Where(request => request.Protocol == protocol)];

    public async Task<OtlpRequest> Receive(string protocol)
    {
        var requests = await ReceiveUntil(protocol, requests => requests.Count > 0);
        return requests.Count > 0
            ? requests[0]
            : throw new TimeoutException($"No {protocol} export arrived");
    }

    public async Task<IReadOnlyList<OtlpRequest>> ReceiveUntil(
        string protocol,
        Func<IReadOnlyList<OtlpRequest>, bool> condition
    )
    {
        var deadline = DateTime.UtcNow + ReceiveTimeout;
        while (true)
        {
            var requests = Requests(protocol);
            if (condition(requests) || DateTime.UtcNow >= deadline)
                return requests;

            await Task.Delay(TimeSpan.FromMilliseconds(100));
        }
    }

    private async Task Handle(HttpContext context)
    {
        using var buffer = new MemoryStream();
        await context.Request.Body.CopyToAsync(buffer);

        var grpc = context.Connection.LocalPort == _grpcPort;
        var body = buffer.ToArray();
        var compressed = grpc
            ? body[0] == 1
            : context.Request.Headers.ContentEncoding.ToString() == "gzip";
        if (grpc)
            body = body[5..];
        if (compressed)
            body = Decompress(body);

        _requests.Enqueue(
            new OtlpRequest(
                grpc ? Grpc : Http,
                context.Request.Path,
                context.Request.ContentType,
                context.Request.Headers.ToDictionary(
                    header => header.Key,
                    header => header.Value.ToString(),
                    StringComparer.OrdinalIgnoreCase
                ),
                compressed,
                body
            )
        );

        try
        {
            await Task.Delay(ReplyDelay, context.RequestAborted);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        if (!grpc)
            return;

        context.Response.ContentType = "application/grpc";
        await context.Response.Body.WriteAsync(new byte[5]);
        context.Response.AppendTrailer("grpc-status", "0");
    }

    private static byte[] Decompress(byte[] body)
    {
        using var gzip = new GZipStream(new MemoryStream(body), CompressionMode.Decompress);
        using var decompressed = new MemoryStream();
        gzip.CopyTo(decompressed);
        return decompressed.ToArray();
    }
}

internal static class Protobuf
{
    private const int Varint = 0;
    private const int Fixed64 = 1;
    private const int LengthDelimited = 2;
    private const int Fixed32 = 5;

    public static IEnumerable<ReadOnlyMemory<byte>> Messages(
        ReadOnlyMemory<byte> message,
        int field
    ) =>
        Fields(message)
            .Where(entry => entry.Field == field && entry.Type == LengthDelimited)
            .Select(entry => entry.Bytes);

    public static IEnumerable<ulong> Numbers(ReadOnlyMemory<byte> message, int field) =>
        Fields(message)
            .Where(entry => entry.Field == field && entry.Type == Varint)
            .Select(entry => entry.Number);

    private static List<(int Field, int Type, ulong Number, ReadOnlyMemory<byte> Bytes)> Fields(
        ReadOnlyMemory<byte> message
    )
    {
        var fields = new List<(int, int, ulong, ReadOnlyMemory<byte>)>();
        var position = 0;
        while (position < message.Length)
        {
            var tag = ReadVarint(message.Span, ref position);
            var field = (int)(tag >> 3);
            var type = (int)(tag & 7);
            switch (type)
            {
                case Varint:
                    fields.Add((field, type, ReadVarint(message.Span, ref position), default));
                    break;
                case Fixed64:
                    position += 8;
                    break;
                case LengthDelimited:
                    var length = (int)ReadVarint(message.Span, ref position);
                    fields.Add((field, type, 0, message.Slice(position, length)));
                    position += length;
                    break;
                case Fixed32:
                    position += 4;
                    break;
                default:
                    throw new FormatException($"Unsupported protobuf wire type {type}");
            }
        }

        return fields;
    }

    private static ulong ReadVarint(ReadOnlySpan<byte> bytes, ref int position)
    {
        var value = 0UL;
        var shift = 0;
        while (true)
        {
            var next = bytes[position++];
            value |= (ulong)(next & 0x7F) << shift;
            if ((next & 0x80) == 0)
                return value;

            shift += 7;
        }
    }
}
