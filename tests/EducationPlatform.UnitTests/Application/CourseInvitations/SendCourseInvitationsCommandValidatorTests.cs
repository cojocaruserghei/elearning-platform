using EducationPlatform.Application.CourseInvitations.UseCases.Commands.SendCourseInvitations;

namespace EducationPlatform.UnitTests.Application.CourseInvitations;

public sealed class SendCourseInvitationsCommandValidatorTests
{
    private readonly SendCourseInvitationsCommandValidator validator = new();

    [Fact]
    public void Validate_AcceptsOneToFiftyRecipients()
    {
        Assert.True(validator.Validate(Command([Guid.NewGuid()], [])).IsValid);
        Assert.True(validator.Validate(Command([], ["not-an-email"])).IsValid);
        Assert.True(validator.Validate(Command(Ids(25), Addresses(25))).IsValid);
    }

    [Fact]
    public void Validate_RejectsNoRecipients()
    {
        Assert.False(validator.Validate(Command([], [])).IsValid);
    }

    [Fact]
    public void Validate_RejectsMoreThanFifty_CountingDuplicates()
    {
        var id = Guid.NewGuid();

        Assert.False(validator.Validate(Command(Ids(26), Addresses(25))).IsValid);
        Assert.False(validator.Validate(Command(Enumerable.Repeat(id, 51).ToArray(), [])).IsValid);
    }

    [Fact]
    public void Validate_RejectsEmptyGuidsAndEmptyCourse()
    {
        Assert.False(validator.Validate(Command([Guid.Empty], [])).IsValid);
        Assert.False(validator.Validate(new SendCourseInvitationsCommand(Guid.Empty, [Guid.NewGuid()], [])).IsValid);
    }

    [Fact]
    public void Validate_RejectsAnEntryOver320Characters()
    {
        Assert.True(validator.Validate(Command([], [new string('a', 320)])).IsValid);
        Assert.False(validator.Validate(Command([], [new string('a', 321)])).IsValid);
    }

    private static SendCourseInvitationsCommand Command(Guid[] ids, string[] emails) =>
        new(Guid.NewGuid(), ids, emails);

    private static Guid[] Ids(int count) => Enumerable.Range(0, count).Select(_ => Guid.NewGuid()).ToArray();

    private static string[] Addresses(int count) => Enumerable.Range(0, count).Select(i => $"p{i}@example.com").ToArray();
}
