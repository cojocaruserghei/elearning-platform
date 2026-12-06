using System.Buffers.Binary;
using System.Net.Sockets;
using System.Text;
using EducationPlatform.Application.Common.Interfaces;
using Microsoft.Extensions.Options;

namespace EducationPlatform.Infrastructure.Scanning;

/// <summary>
/// A clamd client for the <c>INSTREAM</c> and <c>PING</c> commands over TCP (spec 012 research R6). Every
/// failure to get an answer becomes <see cref="MalwareScannerUnavailableException"/>, so scans fail closed.
/// </summary>
public sealed class ClamAvScanner(IOptions<ClamAvOptions> options) : IMalwareScanner
{
    private const int ChunkSize = 64 * 1024;
    private const string CleanReply = "stream: OK";
    private const string FoundSuffix = " FOUND";

    public async Task<ScanResult> ScanAsync(Stream content, CancellationToken cancellationToken)
    {
        var reply = await SendAsync(
            async (stream, ct) =>
            {
                await stream.WriteAsync("zINSTREAM\0"u8.ToArray(), ct);

                var buffer = new byte[4 + ChunkSize];
                int read;
                while ((read = await content.ReadAsync(buffer.AsMemory(4, ChunkSize), ct)) > 0)
                {
                    BinaryPrimitives.WriteUInt32BigEndian(buffer, (uint)read);
                    await stream.WriteAsync(buffer.AsMemory(0, 4 + read), ct);
                }

                await stream.WriteAsync(new byte[4], ct);
            },
            cancellationToken);

        return Parse(reply);
    }

    /// <summary>True when clamd answers <c>PONG</c> (health check).</summary>
    public async Task<bool> PingAsync(CancellationToken cancellationToken)
    {
        var reply = await SendAsync(
            (stream, ct) => stream.WriteAsync("zPING\0"u8.ToArray(), ct).AsTask(),
            cancellationToken);

        return reply == "PONG";
    }

    public static ScanResult Parse(string reply)
    {
        if (reply == CleanReply)
        {
            return ScanResult.Clean;
        }

        if (reply.StartsWith("stream: ", StringComparison.Ordinal) && reply.EndsWith(FoundSuffix, StringComparison.Ordinal))
        {
            return ScanResult.Infected(reply["stream: ".Length..^FoundSuffix.Length]);
        }

        // "... ERROR", for example "INSTREAM size limit exceeded. ERROR": no verdict, so retry later.
        throw new MalwareScannerUnavailableException($"ClamAV returned no verdict: {reply}");
    }

    private async Task<string> SendAsync(
        Func<NetworkStream, CancellationToken, Task> write,
        CancellationToken cancellationToken)
    {
        var settings = options.Value;
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(settings.TimeoutSeconds));

        try
        {
            using var client = new TcpClient();
            await client.ConnectAsync(settings.Host, settings.Port, timeout.Token);
            await using var stream = client.GetStream();

            await write(stream, timeout.Token);
            await stream.FlushAsync(timeout.Token);

            return await ReadReplyAsync(stream, timeout.Token);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new MalwareScannerUnavailableException("ClamAV did not answer in time.");
        }
        catch (Exception exception) when (exception is SocketException or IOException)
        {
            throw new MalwareScannerUnavailableException("ClamAV could not be reached.", exception);
        }
    }

    private static async Task<string> ReadReplyAsync(NetworkStream stream, CancellationToken cancellationToken)
    {
        using var reply = new MemoryStream();
        var buffer = new byte[256];

        while (true)
        {
            var read = await stream.ReadAsync(buffer, cancellationToken);
            if (read == 0)
            {
                break;
            }

            var end = Array.IndexOf(buffer, (byte)0, 0, read);
            reply.Write(buffer, 0, end >= 0 ? end : read);
            if (end >= 0 || reply.Length > 4096)
            {
                break;
            }
        }

        if (reply.Length == 0)
        {
            throw new MalwareScannerUnavailableException("ClamAV closed the connection without a reply.");
        }

        return Encoding.ASCII.GetString(reply.ToArray()).Trim();
    }
}
