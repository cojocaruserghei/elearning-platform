using EducationPlatform.Application.CourseInvitations;

namespace EducationPlatform.UnitTests.Application.CourseInvitations;

public sealed class InvitationTokensTests
{
    [Fact]
    public void Create_Returns43Base64UrlCharactersAndTheirHash()
    {
        var (token, hash) = InvitationTokens.Create();

        Assert.Equal(43, token.Length);
        Assert.True(InvitationTokens.IsWellFormed(token));
        Assert.Equal(InvitationTokens.Hash(token), hash);
        Assert.Matches("^[0-9a-f]{64}$", hash);
    }

    [Fact]
    public void Create_IsDifferentEveryTime()
    {
        var tokens = Enumerable.Range(0, 100).Select(_ => InvitationTokens.Create().Token).ToHashSet();

        Assert.Equal(100, tokens.Count);
    }

    [Fact]
    public void Hash_IsStable()
    {
        Assert.Equal(InvitationTokens.Hash("abc"), InvitationTokens.Hash("abc"));
        Assert.Equal("ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad", InvitationTokens.Hash("abc"));
    }

    public static TheoryData<string?> BadTokens => new()
    {
        null,
        "",
        "short",
        new string('A', 42),
        new string('A', 44),
        new string('A', 42) + "=",
        new string('A', 42) + "+",
        new string('A', 42) + "/"
    };

    [Theory]
    [MemberData(nameof(BadTokens))]
    public void IsWellFormed_RejectsOtherShapes(string? token)
    {
        Assert.False(InvitationTokens.IsWellFormed(token));
    }

    [Fact]
    public void IsWellFormed_AcceptsBase64UrlAlphabet()
    {
        Assert.True(InvitationTokens.IsWellFormed("Az09-_Az09-_Az09-_Az09-_Az09-_Az09-_Az09-_A"));
    }
}
