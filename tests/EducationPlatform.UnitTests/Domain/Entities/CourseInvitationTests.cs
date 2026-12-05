using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;

namespace EducationPlatform.UnitTests.Domain.Entities;

public sealed class CourseInvitationTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 6, 9, 0, 0, TimeSpan.Zero);
    private static readonly string Hash = new('a', 64);

    [Fact]
    public void CreateForStudent_StartsPending()
    {
        var courseId = Guid.NewGuid();
        var teacherId = Guid.NewGuid();
        var studentId = Guid.NewGuid();

        var invitation = CourseInvitation.CreateForStudent(courseId, teacherId, studentId, Hash, Now);

        Assert.NotEqual(Guid.Empty, invitation.Id);
        Assert.Equal(courseId, invitation.CourseId);
        Assert.Equal(teacherId, invitation.InvitedByTeacherId);
        Assert.Equal(studentId, invitation.StudentId);
        Assert.Null(invitation.Email);
        Assert.Equal(Hash, invitation.TokenHash);
        Assert.Equal(InvitationStatus.Pending, invitation.Status);
        Assert.Equal(Now, invitation.CreatedAt);
        Assert.Null(invitation.RespondedAt);
    }

    [Fact]
    public void CreateForEmail_StartsPending()
    {
        var invitation = CourseInvitation.CreateForEmail(Guid.NewGuid(), Guid.NewGuid(), "ana@example.com", Hash, Now);

        Assert.Null(invitation.StudentId);
        Assert.Equal("ana@example.com", invitation.Email);
        Assert.Equal(InvitationStatus.Pending, invitation.Status);
        Assert.Null(invitation.RespondedAt);
    }

    [Fact]
    public void Factories_RejectEmptyIds()
    {
        Assert.Throws<ArgumentException>(() =>
            CourseInvitation.CreateForStudent(Guid.Empty, Guid.NewGuid(), Guid.NewGuid(), Hash, Now));
        Assert.Throws<ArgumentException>(() =>
            CourseInvitation.CreateForStudent(Guid.NewGuid(), Guid.Empty, Guid.NewGuid(), Hash, Now));
        Assert.Throws<ArgumentException>(() =>
            CourseInvitation.CreateForStudent(Guid.NewGuid(), Guid.NewGuid(), Guid.Empty, Hash, Now));
        Assert.Throws<ArgumentException>(() =>
            CourseInvitation.CreateForEmail(Guid.Empty, Guid.NewGuid(), "a@b.c", Hash, Now));
    }

    [Theory]
    [InlineData("")]
    [InlineData("abc")]
    [InlineData("AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA")]
    [InlineData("gggggggggggggggggggggggggggggggggggggggggggggggggggggggggggggggg")]
    public void Factories_RejectBadTokenHash(string tokenHash)
    {
        Assert.Throws<ArgumentException>(() =>
            CourseInvitation.CreateForStudent(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), tokenHash, Now));
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("a@")]
    [InlineData("Ana@example.com")]
    [InlineData(" ana@example.com")]
    public void CreateForEmail_RejectsBlankShortOrNotNormalized(string email)
    {
        Assert.Throws<ArgumentException>(() =>
            CourseInvitation.CreateForEmail(Guid.NewGuid(), Guid.NewGuid(), email, Hash, Now));
    }

    [Fact]
    public void CreateForEmail_RejectsTooLong()
    {
        var email = new string('a', 251) + "@x.com";

        Assert.Throws<ArgumentException>(() =>
            CourseInvitation.CreateForEmail(Guid.NewGuid(), Guid.NewGuid(), email, Hash, Now));
    }

    public static TheoryData<Action<CourseInvitation>, InvitationStatus> Transitions => new()
    {
        { invitation => invitation.Accept(Now.AddHours(1)), InvitationStatus.Accepted },
        { invitation => invitation.Decline(Now.AddHours(1)), InvitationStatus.Declined },
        { invitation => invitation.Revoke(Now.AddHours(1)), InvitationStatus.Revoked },
        { invitation => invitation.Expire(Now.AddHours(1)), InvitationStatus.Expired }
    };

    [Theory]
    [MemberData(nameof(Transitions))]
    public void Transition_FromPending_SetsStatusAndRespondedAt(Action<CourseInvitation> transition, InvitationStatus expected)
    {
        var invitation = CourseInvitation.CreateForStudent(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Hash, Now);

        transition(invitation);

        Assert.Equal(expected, invitation.Status);
        Assert.Equal(Now.AddHours(1), invitation.RespondedAt);
        Assert.False(invitation.IsPending);
    }

    [Theory]
    [MemberData(nameof(Transitions))]
    public void Transition_WhenNotPending_Throws(Action<CourseInvitation> transition, InvitationStatus _)
    {
        var invitation = CourseInvitation.CreateForStudent(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Hash, Now);
        invitation.Decline(Now);

        Assert.Throws<InvalidOperationException>(() => transition(invitation));
        Assert.Equal(InvitationStatus.Declined, invitation.Status);
        Assert.Equal(Now, invitation.RespondedAt);
    }

    [Fact]
    public void IsFor_MatchesStudentIdOrEmail()
    {
        var studentId = Guid.NewGuid();
        var byId = CourseInvitation.CreateForStudent(Guid.NewGuid(), Guid.NewGuid(), studentId, Hash, Now);
        var byEmail = CourseInvitation.CreateForEmail(Guid.NewGuid(), Guid.NewGuid(), "ana@example.com", Hash, Now);

        Assert.True(byId.IsFor(studentId, "other@example.com"));
        Assert.False(byId.IsFor(Guid.NewGuid(), "ana@example.com"));
        Assert.True(byEmail.IsFor(Guid.NewGuid(), "ana@example.com"));
        Assert.False(byEmail.IsFor(Guid.NewGuid(), "bob@example.com"));
        Assert.False(byEmail.IsFor(Guid.NewGuid(), null));
    }
}
