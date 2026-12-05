using EducationPlatform.Infrastructure.Notifications;
using Microsoft.Extensions.Options;

namespace EducationPlatform.UnitTests.Infrastructure.Notifications;

public sealed class UnsubscribeTokenSignerTests
{
    private static readonly Guid UserId = Guid.Parse("0193a1b2-c3d4-7e5f-8a9b-0c1d2e3f4a5b");

    [Fact]
    public void SignThenVerify_ReturnsTheUser()
    {
        var signer = Signer((1, NotificationTestSettings.KeyOne));

        Assert.Equal(UserId, signer.Verify(signer.Sign(UserId)));
    }

    [Fact]
    public void Sign_IsUrlSafe()
    {
        var token = Signer((1, NotificationTestSettings.KeyOne)).Sign(UserId);

        Assert.DoesNotContain('+', token);
        Assert.DoesNotContain('/', token);
        Assert.DoesNotContain('=', token);
        Assert.Single(token, '.');
    }

    [Fact]
    public void Verify_EveryChangedCharacter_ReturnsNull()
    {
        var signer = Signer((1, NotificationTestSettings.KeyOne));
        var token = signer.Sign(UserId);

        for (var index = 0; index < token.Length; index++)
        {
            if (token[index] == '.')
            {
                continue;
            }

            var changed = token.ToCharArray();
            changed[index] = changed[index] == 'A' ? 'B' : 'A';

            Assert.Null(signer.Verify(new string(changed)));
        }
    }

    [Theory]
    [InlineData("")]
    [InlineData("abc")]
    [InlineData("abc.")]
    [InlineData(".abc")]
    [InlineData("a.b.c")]
    [InlineData("!!!!.????")]
    public void Verify_Malformed_ReturnsNull(string token)
    {
        Assert.Null(Signer((1, NotificationTestSettings.KeyOne)).Verify(token));
    }

    [Fact]
    public void Verify_Null_ReturnsNull()
    {
        Assert.Null(Signer((1, NotificationTestSettings.KeyOne)).Verify(null));
    }

    [Fact]
    public void Verify_Truncated_ReturnsNull()
    {
        var signer = Signer((1, NotificationTestSettings.KeyOne));
        var token = signer.Sign(UserId);

        Assert.Null(signer.Verify(token[..^2]));
    }

    [Fact]
    public void Verify_UnknownKey_ReturnsNull()
    {
        var token = Signer((2, NotificationTestSettings.KeyTwo)).Sign(UserId);

        Assert.Null(Signer((1, NotificationTestSettings.KeyOne)).Verify(token));
    }

    [Fact]
    public void Verify_SameKeyIdOtherSecret_ReturnsNull()
    {
        var token = Signer((1, NotificationTestSettings.KeyTwo)).Sign(UserId);

        Assert.Null(Signer((1, NotificationTestSettings.KeyOne)).Verify(token));
    }

    [Fact]
    public void Sign_UsesTheHighestKey_AndAnOlderKeyStillVerifies()
    {
        var oldSigner = Signer((1, NotificationTestSettings.KeyOne));
        var rotated = Signer((1, NotificationTestSettings.KeyOne), (2, NotificationTestSettings.KeyTwo));
        var onlyNew = Signer((2, NotificationTestSettings.KeyTwo));

        var oldToken = oldSigner.Sign(UserId);
        var newToken = rotated.Sign(UserId);

        Assert.Equal(UserId, rotated.Verify(oldToken));
        Assert.Equal(UserId, onlyNew.Verify(newToken));
        Assert.Null(oldSigner.Verify(newToken));
    }

    [Fact]
    public void Sign_WithoutKeys_Throws()
    {
        Assert.Throws<InvalidOperationException>(() => Signer().Sign(UserId));
    }

    private static UnsubscribeTokenSigner Signer(params (int Id, string Secret)[] keys) =>
        new(Options.Create(NotificationTestSettings.With(keys)));
}
