using System.Collections.Specialized;
using System.IO.Compression;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace OhMyMetrics.Core.Tests.Exporters;

internal sealed class OtlpListener : IDisposable
{
    public sealed record Request(string Path, NameValueCollection Headers, byte[] Body)
    {
        public bool BodyContains(string text) =>
            Body.AsSpan().IndexOf(Encoding.UTF8.GetBytes(text)) >= 0;
    }

    private readonly HttpListener _listener = new();
    private readonly TaskCompletionSource<Request> _first = new();

    public OtlpListener()
    {
        Port = FreePort();
        _listener.Prefixes.Add($"http://localhost:{Port}/");
        _listener.Start();
        _ = AcceptAsync();
    }

    public int Port { get; }

    public string Url => $"http://localhost:{Port}";

    public static int FreePort()
    {
        using var socket = new TcpListener(IPAddress.Loopback, 0);
        socket.Start();
        return ((IPEndPoint)socket.LocalEndpoint).Port;
    }

    public async Task<Request> FirstRequest()
    {
        var completed = await Task.WhenAny(_first.Task, Task.Delay(TimeSpan.FromSeconds(15)));

        Assert.True(completed == _first.Task, "No OTLP request was received");
        return await _first.Task;
    }

    private async Task AcceptAsync()
    {
        try
        {
            while (_listener.IsListening)
            {
                var context = await _listener.GetContextAsync();
                var body = await ReadBody(context.Request);

                _first.TrySetResult(
                    new Request(context.Request.Url!.AbsolutePath, context.Request.Headers, body)
                );
                context.Response.StatusCode = 200;
                context.Response.Close();
            }
        }
        catch (Exception) when (!_listener.IsListening) { }
    }

    private static async Task<byte[]> ReadBody(HttpListenerRequest request)
    {
        await using var input =
            request.Headers["Content-Encoding"] == "gzip"
                ? new GZipStream(request.InputStream, CompressionMode.Decompress)
                : request.InputStream;
        using var buffer = new MemoryStream();
        await input.CopyToAsync(buffer);
        return buffer.ToArray();
    }

    public void Dispose() => _listener.Close();
}
