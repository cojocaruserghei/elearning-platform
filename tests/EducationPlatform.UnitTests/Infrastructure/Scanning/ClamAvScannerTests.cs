using System.Buffers.Binary;
using System.Net;
using System.Net.Sockets;
using System.Text;
using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Infrastructure.Scanning;
using Microsoft.Extensions.Options;

namespace EducationPlatform.UnitTests.Infrastructure.Scanning;

/// <summary>The clamd INSTREAM protocol against a fake listener (spec 012 research R6).</summary>
public sealed class ClamAvScannerTests
{
    [Fact]
    public async Task ScanAsync_CleanReply_SendsChunkedStreamAndReturnsClean()
    {
        var content = new byte[150_000];
        Random.Shared.NextBytes(content);

        await using var server = FakeClamd.Start("stream: OK");
        var scanner = CreateScanner(server.Port);

        var result = await scanner.ScanAsync(new MemoryStream(content), CancellationToken.None);

        Assert.True(result.IsClean);
        var request = await server.Request;
        Assert.Equal("zINSTREAM", request.Command);
        Assert.Equal(content, request.Payload);
        Assert.True(request.ChunkCount >= 3);
    }

    [Fact]
    public async Task ScanAsync_FoundReply_ReturnsInfectedWithSignature()
    {
        await using var server = FakeClamd.Start("stream: Win.Test.EICAR_HDB-1 FOUND");
        var scanner = CreateScanner(server.Port);

        var result = await scanner.ScanAsync(new MemoryStream("x"u8.ToArray()), CancellationToken.None);

        Assert.False(result.IsClean);
        Assert.Equal("Win.Test.EICAR_HDB-1", result.Signature);
    }

    [Fact]
    public async Task ScanAsync_ErrorReply_ThrowsUnavailable()
    {
        await using var server = FakeClamd.Start("INSTREAM size limit exceeded. ERROR");
        var scanner = CreateScanner(server.Port);

        await Assert.ThrowsAsync<MalwareScannerUnavailableException>(() =>
            scanner.ScanAsync(new MemoryStream("x"u8.ToArray()), CancellationToken.None));
    }

    [Fact]
    public async Task ScanAsync_ConnectionRefused_ThrowsUnavailable()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();

        var scanner = CreateScanner(port);

        await Assert.ThrowsAsync<MalwareScannerUnavailableException>(() =>
            scanner.ScanAsync(new MemoryStream("x"u8.ToArray()), CancellationToken.None));
    }

    [Fact]
    public async Task ScanAsync_NoReplyInTime_ThrowsUnavailable()
    {
        await using var server = FakeClamd.Start(reply: null);
        var scanner = CreateScanner(server.Port, timeoutSeconds: 1);

        await Assert.ThrowsAsync<MalwareScannerUnavailableException>(() =>
            scanner.ScanAsync(new MemoryStream("x"u8.ToArray()), CancellationToken.None));
    }

    [Fact]
    public async Task PingAsync_Pong_ReturnsTrue()
    {
        await using var server = FakeClamd.Start("PONG");
        var scanner = CreateScanner(server.Port);

        Assert.True(await scanner.PingAsync(CancellationToken.None));
        Assert.Equal("zPING", (await server.Request).Command);
    }

    private static ClamAvScanner CreateScanner(int port, int timeoutSeconds = 5) =>
        new(Options.Create(new ClamAvOptions { Host = "127.0.0.1", Port = port, TimeoutSeconds = timeoutSeconds }));

    private sealed record ReceivedRequest(string Command, byte[] Payload, int ChunkCount);

    /// <summary>Accepts one connection, reads a clamd command (and INSTREAM chunks), then answers.</summary>
    private sealed class FakeClamd : IAsyncDisposable
    {
        private readonly TcpListener listener;
        private readonly CancellationTokenSource stop = new();

        private FakeClamd(string? reply)
        {
            listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            Port = ((IPEndPoint)listener.LocalEndpoint).Port;
            Request = ServeAsync(reply);
        }

        public int Port { get; }

        public Task<ReceivedRequest> Request { get; }

        public static FakeClamd Start(string? reply) => new(reply);

        public async ValueTask DisposeAsync()
        {
            await stop.CancelAsync();
            listener.Stop();
            try
            {
                await Request;
            }
            catch (Exception)
            {
                // The fake's own failures surface through the assertions on Request.
            }
        }

        private async Task<ReceivedRequest> ServeAsync(string? reply)
        {
            using var client = await listener.AcceptTcpClientAsync(stop.Token);
            await using var stream = client.GetStream();

            var command = await ReadCommandAsync(stream);
            var payload = new MemoryStream();
            var chunks = 0;

            if (command == "zINSTREAM")
            {
                var header = new byte[4];
                while (true)
                {
                    await stream.ReadExactlyAsync(header, stop.Token);
                    var length = (int)BinaryPrimitives.ReadUInt32BigEndian(header);
                    if (length == 0)
                    {
                        break;
                    }

                    var chunk = new byte[length];
                    await stream.ReadExactlyAsync(chunk, stop.Token);
                    payload.Write(chunk);
                    chunks++;
                }
            }

            if (reply is null)
            {
                await Task.Delay(Timeout.Infinite, stop.Token);
            }
            else
            {
                await stream.WriteAsync(Encoding.ASCII.GetBytes(reply + "\0"), stop.Token);
            }

            return new ReceivedRequest(command, payload.ToArray(), chunks);
        }

        private async Task<string> ReadCommandAsync(NetworkStream stream)
        {
            var bytes = new List<byte>();
            var one = new byte[1];
            while (true)
            {
                await stream.ReadExactlyAsync(one, stop.Token);
                if (one[0] == 0)
                {
                    return Encoding.ASCII.GetString(bytes.ToArray());
                }

                bytes.Add(one[0]);
            }
        }
    }
}
