using EducationPlatform.Application.CourseInvitations;

namespace EducationPlatform.UnitTests.Application.CourseInvitations;

public sealed class InvitationEmailsTests
{
    [Theory]
    [InlineData("  Ana@Example.COM ", "ana@example.com")]
    [InlineData("bob@example.com", "bob@example.com")]
    public void Normalize_TrimsAndLowercases(string input, string expected)
    {
        Assert.Equal(expected, InvitationEmails.Normalize(input));
    }

    [Theory]
    [InlineData("ana@example.com")]
    [InlineData("a.b+c@sub.example.org")]
    public void IsValid_AcceptsPlainAddresses(string email)
    {
        Assert.True(InvitationEmails.IsValid(email));
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-an-email")]
    [InlineData("x@")]
    [InlineData("@example.com")]
    [InlineData("a@b@example.com")]
    [InlineData("ana smith@example.com")]
    [InlineData("Ana <ana@example.com>")]
    public void IsValid_RejectsMalformed(string email)
    {
        Assert.False(InvitationEmails.IsValid(email));
    }

    [Fact]
    public void IsValid_RejectsOverTheLimit()
    {
        var atLimit = new string('a', InvitationRules.MaxEmailLength - "@example.com".Length) + "@example.com";
        var overLimit = "a" + atLimit;

        Assert.True(InvitationEmails.IsValid(atLimit));
        Assert.False(InvitationEmails.IsValid(overLimit));
    }
}
