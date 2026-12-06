using System.Security.Cryptography;
using System.Text;
using EducationPlatform.Application.Recordings.Models;
using EducationPlatform.Infrastructure.LiveKit;
using Livekit.Server.Sdk.Dotnet;
using Microsoft.Extensions.Options;

namespace EducationPlatform.IntegrationTests.Recordings;

/// <summary>
/// Research R3 with the real SDK: a webhook signed as LiveKit signs it (the API key as issuer, the body's
/// SHA-256 in the <c>sha256</c> claim) verifies; anything else returns null.
/// </summary>
public sealed class LiveKitWebhookVerifierTests
{
    private const string ApiKey = "testkey";
    private const string ApiSecret = "test-secret-that-is-at-least-32-bytes-long";

    private const string EndedBody = """
        {
          "event": "egress_ended",
          "id": "EV_1",
          "createdAt": "1765015200",
          "egressInfo": {
            "egressId": "EG_1",
            "roomName": "classroom-1",
            "status": "EGRESS_COMPLETE",
            "startedAt": "1765011600000000000",
            "endedAt": "1765015200000000000",
            "segmentResults": [
              {
                "playlistName": "recordings/a/b/c/playlist.m3u8",
                "duration": "3600400000000",
                "size": "1000000",
                "segmentCount": "600"
              }
            ]
          }
        }
        """;

    private readonly LiveKitWebhookVerifier verifier = new(Options.Create(new LiveKitOptions
    {
        Url = "http://localhost:7880",
        ApiKey = ApiKey,
        ApiSecret = ApiSecret
    }));

    [Fact]
    public void SignedEgressEvent_VerifiesAndMaps()
    {
        var body = Encoding.UTF8.GetBytes(EndedBody);

        var egress = verifier.Verify(body, Sign(body));

        Assert.NotNull(egress);
        Assert.Equal(EgressKind.Ended, egress.Kind);
        Assert.Equal("EG_1", egress.EgressId);
        Assert.Equal(EgressState.Complete, egress.Status);
        Assert.Equal("recordings/a/b/c/playlist.m3u8", egress.PlaylistName);
        Assert.Equal(3_600_400_000_000, egress.DurationNanoseconds);
        Assert.Equal(1_000_000, egress.SizeBytes);
        Assert.Equal(600, egress.SegmentCount);
        Assert.Equal(DateTimeOffset.FromUnixTimeSeconds(1765011600), egress.StartedAt);
        Assert.Equal(DateTimeOffset.FromUnixTimeSeconds(1765015200), egress.EndedAt);
        Assert.True(egress.HasEnded);
    }

    [Fact]
    public void SignedRoomEvent_IsNotEgress()
    {
        var body = """{"event":"room_started","id":"EV_2","room":{"name":"classroom-1"}}"""u8.ToArray();

        Assert.Same(LiveKitEgressEvent.NotEgress, verifier.Verify(body, Sign(body)));
    }

    [Fact]
    public void TamperedBody_ReturnsNull()
    {
        var body = Encoding.UTF8.GetBytes(EndedBody);
        var token = Sign(body);
        var tampered = Encoding.UTF8.GetBytes(EndedBody.Replace("EG_1", "EG_2", StringComparison.Ordinal));

        Assert.Null(verifier.Verify(tampered, token));
    }

    [Fact]
    public void WrongSecret_ReturnsNull()
    {
        var body = Encoding.UTF8.GetBytes(EndedBody);

        Assert.Null(verifier.Verify(body, Sign(body, secret: "another-secret-that-is-at-least-32-bytes")));
    }

    [Fact]
    public void WrongKey_ReturnsNull()
    {
        var body = Encoding.UTF8.GetBytes(EndedBody);

        Assert.Null(verifier.Verify(body, Sign(body, key: "otherkey")));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not-a-jwt")]
    public void MissingOrMalformedHeader_ReturnsNull(string? authorization)
    {
        Assert.Null(verifier.Verify(Encoding.UTF8.GetBytes(EndedBody), authorization));
    }

    private static string Sign(byte[] body, string key = ApiKey, string secret = ApiSecret) =>
        new AccessToken(key, secret)
            .WithSha256(Convert.ToBase64String(SHA256.HashData(body)))
            .WithTtl(TimeSpan.FromMinutes(5))
            .ToJwt();
}
