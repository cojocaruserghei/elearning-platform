using EducationPlatform.Application.Recordings.Models;
using EducationPlatform.Infrastructure.Recordings;
using Microsoft.Extensions.Options;
using Moq;

namespace EducationPlatform.UnitTests.Infrastructure.Recordings;

/// <summary>Research R7.</summary>
public sealed class PlaybackTokenSignerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 6, 10, 0, 0, TimeSpan.Zero);
    private static readonly string KeyA = Convert.ToBase64String(Enumerable.Repeat((byte)1, 32).ToArray());
    private static readonly string KeyB = Convert.ToBase64String(Enumerable.Repeat((byte)2, 32).ToArray());

    private readonly Mock<TimeProvider> time = new();
    private DateTimeOffset now = Now;
    private readonly PlaybackToken token = new(Guid.NewGuid(), Guid.NewGuid(), Now.AddMinutes(10));

    public PlaybackTokenSignerTests() =>
        time.Setup(provider => provider.GetUtcNow()).Returns(() => now);

    [Fact]
    public void RoundTrip_ReturnsTheSameToken()
    {
        var signer = Create((1, KeyA));

        Assert.True(signer.TryRead(signer.Sign(token), out var read));
        Assert.Equal(token, read);
    }

    [Fact]
    public void Expired_IsRefused()
    {
        var signer = Create((1, KeyA));
        var signed = signer.Sign(token);
        now = token.ExpiresAt;

        Assert.False(signer.TryRead(signed, out _));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(5)]
    [InlineData(-1)]
    public void Tampered_IsRefused(int position)
    {
        var signer = Create((1, KeyA));
        var signed = signer.Sign(token).ToCharArray();
        var index = position < 0 ? signed.Length - 1 : position;
        signed[index] = signed[index] == 'A' ? 'B' : 'A';

        Assert.False(signer.TryRead(new string(signed), out _));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("abc")]
    [InlineData("a.b.c")]
    public void Malformed_IsRefused(string? value)
    {
        Assert.False(Create((1, KeyA)).TryRead(value, out _));
    }

    [Fact]
    public void ForAnotherRecording_ReadsItsOwnRecordingId()
    {
        // The playlist query compares the ID; the signer only proves which recording it was issued for.
        var signer = Create((1, KeyA));
        signer.TryRead(signer.Sign(token), out var read);

        Assert.NotEqual(Guid.NewGuid(), read.RecordingId);
        Assert.Equal(token.RecordingId, read.RecordingId);
    }

    [Fact]
    public void KeyRotation_TheFirstKeySignsAndEveryKeyVerifies()
    {
        var oldSigner = Create((1, KeyA));
        var rotated = Create((2, KeyB), (1, KeyA));
        var newOnly = Create((2, KeyB));

        var oldToken = oldSigner.Sign(token);
        var newToken = rotated.Sign(token);

        Assert.True(rotated.TryRead(oldToken, out _));
        Assert.True(newOnly.TryRead(newToken, out _));
        Assert.False(newOnly.TryRead(oldToken, out _));
    }

    [Fact]
    public void UnknownKey_IsRefused()
    {
        Assert.False(Create((2, KeyB)).TryRead(Create((1, KeyA)).Sign(token), out _));
    }

    [Fact]
    public void NoKey_CannotSign()
    {
        Assert.Throws<InvalidOperationException>(() => Create().Sign(token));
    }

    private PlaybackTokenSigner Create(params (int Id, string Secret)[] keys)
    {
        var settings = new RecordingSettings();
        settings.Playback.Keys.AddRange(keys.Select(key => new PlaybackKey { Id = key.Id, Secret = key.Secret }));
        return new PlaybackTokenSigner(Options.Create(settings), time.Object);
    }
}
