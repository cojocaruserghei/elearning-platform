using EducationPlatform.Application.Recordings.Interfaces;
using EducationPlatform.Application.Recordings.Models;
using EducationPlatform.Infrastructure.Recordings;
using EducationPlatform.Infrastructure.Storage;
using Livekit.Server.Sdk.Dotnet;
using Microsoft.Extensions.Options;

namespace EducationPlatform.Infrastructure.LiveKit;

/// <summary>
/// Records a classroom's room with a room composite egress writing HLS into the file storage bucket
/// (spec 013 research R1, R5). The storage credentials go to egress in the request and are never logged.
/// </summary>
public sealed class LiveKitSessionRecorder(
    IOptions<LiveKitOptions> liveKitOptions,
    IOptions<RecordingSettings> recordingSettings,
    IOptions<StorageOptions> storageOptions)
    : ISessionRecorder
{
    public const string PlaylistName = "playlist.m3u8";
    public const uint SegmentSeconds = 6;

    /// <summary>Long enough for the teacher to come back; the classroom deletes the room when the session ends.</summary>
    public const uint RoomEmptyTimeoutSeconds = 2 * 60 * 60;

    private readonly RoomServiceClient _rooms = new(
        liveKitOptions.Value.Url,
        liveKitOptions.Value.ApiKey,
        liveKitOptions.Value.ApiSecret);

    private readonly EgressServiceClient _egress = new(
        liveKitOptions.Value.Url,
        liveKitOptions.Value.ApiKey,
        liveKitOptions.Value.ApiSecret);

    public async Task<string> StartAsync(RecordingStartRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        cancellationToken.ThrowIfCancellationRequested();

        var roomName = LiveKitRoomNames.For(request.ClassroomId);

        // CreateRoom returns the existing room when it is already there.
        await _rooms.CreateRoom(new CreateRoomRequest
        {
            Name = roomName,
            EmptyTimeout = RoomEmptyTimeoutSeconds
        });

        var output = new SegmentedFileOutput
        {
            Protocol = SegmentedFileProtocol.HlsProtocol,
            FilenamePrefix = request.StorageKeyPrefix,
            PlaylistName = PlaylistName,
            SegmentDuration = SegmentSeconds
        };
        SetUpload(output);

        var egressRequest = new RoomCompositeEgressRequest
        {
            RoomName = roomName,
            CustomBaseUrl = recordingSettings.Value.LayoutUrl,
            Preset = EncodingOptionsPreset.H264720P30
        };
        egressRequest.SegmentOutputs.Add(output);

        var info = await _egress.StartRoomCompositeEgress(egressRequest);

        return info.EgressId;
    }

    public async Task<bool> StopAsync(string egressId, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(egressId);
        cancellationToken.ThrowIfCancellationRequested();

        try
        {
            await _egress.StopEgress(new StopEgressRequest { EgressId = egressId });
            return true;
        }
        catch (TwirpException exception) when (exception.Status is 404 or 412)
        {
            // Not found, or it has already ended: the webhook or the sweep records the result.
            return false;
        }
    }

    public async Task<LiveKitEgressEvent?> GetStatusAsync(string egressId, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(egressId);
        cancellationToken.ThrowIfCancellationRequested();

        ListEgressResponse response;
        try
        {
            response = await _egress.ListEgress(new ListEgressRequest { EgressId = egressId });
        }
        catch (TwirpException exception) when (exception.Status == 404)
        {
            return null;
        }

        var info = response.Items.FirstOrDefault(item => item.EgressId == egressId);
        return info is null ? null : LiveKitEgressMapping.ToEvent(info, EgressKind.Status);
    }

    private void SetUpload(SegmentedFileOutput output)
    {
        var storage = storageOptions.Value;

        if (string.Equals(storage.Provider, StorageOptions.AzureBlobProvider, StringComparison.OrdinalIgnoreCase))
        {
            var (accountName, accountKey) = ReadAzureAccount(storage.AzureBlob.ConnectionString);
            output.Azure = new AzureBlobUpload
            {
                AccountName = accountName,
                AccountKey = accountKey,
                ContainerName = storage.AzureBlob.Container
            };
            return;
        }

        var s3 = storage.S3;
        var endpoint = string.IsNullOrWhiteSpace(recordingSettings.Value.EgressStorageEndpoint)
            ? s3.ServiceUrl
            : recordingSettings.Value.EgressStorageEndpoint;

        output.S3 = new S3Upload
        {
            AccessKey = s3.AccessKey ?? string.Empty,
            Secret = s3.SecretKey ?? string.Empty,
            Region = s3.Region,
            Endpoint = endpoint ?? string.Empty,
            Bucket = s3.Bucket ?? string.Empty,
            ForcePathStyle = s3.ForcePathStyle
        };
    }

    internal static (string AccountName, string AccountKey) ReadAzureAccount(string? connectionString)
    {
        string? name = null;
        string? key = null;

        foreach (var part in (connectionString ?? string.Empty).Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            var separator = part.IndexOf('=', StringComparison.Ordinal);
            if (separator <= 0)
            {
                continue;
            }

            var partName = part[..separator].Trim();
            var value = part[(separator + 1)..].Trim();

            if (partName.Equals("AccountName", StringComparison.OrdinalIgnoreCase))
            {
                name = value;
            }
            else if (partName.Equals("AccountKey", StringComparison.OrdinalIgnoreCase))
            {
                key = value;
            }
        }

        if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(key))
        {
            throw new InvalidOperationException(
                "Storage:AzureBlob:ConnectionString must contain an account name and key for recordings.");
        }

        return (name, key);
    }
}
