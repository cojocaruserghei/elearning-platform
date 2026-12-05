using EducationPlatform.Application.CourseInvitations;
using EducationPlatform.Domain.Enums;

namespace EducationPlatform.UnitTests.Application.CourseInvitations;

public sealed class InvitationValidityTests
{
    [Theory]
    [InlineData(InvitationStatus.Pending, CourseStatus.Published, false, true)]
    [InlineData(InvitationStatus.Pending, CourseStatus.Published, true, false)]
    [InlineData(InvitationStatus.Pending, CourseStatus.Draft, false, false)]
    [InlineData(InvitationStatus.Pending, CourseStatus.Archived, false, false)]
    [InlineData(InvitationStatus.Accepted, CourseStatus.Published, false, false)]
    [InlineData(InvitationStatus.Declined, CourseStatus.Published, false, false)]
    [InlineData(InvitationStatus.Revoked, CourseStatus.Published, false, false)]
    [InlineData(InvitationStatus.Expired, CourseStatus.Published, false, false)]
    public void IsUsable_OnlyPendingInAnOpenCourse(
        InvitationStatus stored, CourseStatus course, bool started, bool expected)
    {
        Assert.Equal(expected, InvitationValidity.IsUsable(stored, course, started));
    }

    [Theory]
    [InlineData(InvitationStatus.Pending, CourseStatus.Published, false, InvitationStatus.Pending)]
    [InlineData(InvitationStatus.Pending, CourseStatus.Published, true, InvitationStatus.Expired)]
    [InlineData(InvitationStatus.Pending, CourseStatus.Draft, false, InvitationStatus.Revoked)]
    [InlineData(InvitationStatus.Pending, CourseStatus.Archived, true, InvitationStatus.Revoked)]
    [InlineData(InvitationStatus.Accepted, CourseStatus.Archived, true, InvitationStatus.Accepted)]
    [InlineData(InvitationStatus.Declined, CourseStatus.Draft, false, InvitationStatus.Declined)]
    [InlineData(InvitationStatus.Expired, CourseStatus.Published, false, InvitationStatus.Expired)]
    public void ShownStatus_FollowsTheValidityTable(
        InvitationStatus stored, CourseStatus course, bool started, InvitationStatus expected)
    {
        Assert.Equal(expected, InvitationValidity.ShownStatus(stored, course, started));
    }

    [Theory]
    [InlineData(InvitationStatus.Pending, CourseStatus.Published, false, new[] { InvitationStatus.Pending })]
    [InlineData(InvitationStatus.Expired, CourseStatus.Published, false, new[] { InvitationStatus.Expired })]
    [InlineData(InvitationStatus.Revoked, CourseStatus.Published, false, new[] { InvitationStatus.Revoked })]
    [InlineData(InvitationStatus.Pending, CourseStatus.Published, true, new InvitationStatus[0])]
    [InlineData(InvitationStatus.Expired, CourseStatus.Published, true, new[] { InvitationStatus.Expired, InvitationStatus.Pending })]
    [InlineData(InvitationStatus.Revoked, CourseStatus.Published, true, new[] { InvitationStatus.Revoked })]
    [InlineData(InvitationStatus.Pending, CourseStatus.Draft, false, new InvitationStatus[0])]
    [InlineData(InvitationStatus.Revoked, CourseStatus.Archived, true, new[] { InvitationStatus.Revoked, InvitationStatus.Pending })]
    [InlineData(InvitationStatus.Expired, CourseStatus.Archived, true, new[] { InvitationStatus.Expired })]
    [InlineData(InvitationStatus.Accepted, CourseStatus.Draft, false, new[] { InvitationStatus.Accepted })]
    [InlineData(InvitationStatus.Declined, CourseStatus.Published, true, new[] { InvitationStatus.Declined })]
    public void StoredStatusesFor_MatchesShownStatus(
        InvitationStatus shown, CourseStatus course, bool started, InvitationStatus[] expected)
    {
        Assert.Equal(expected.Order(), InvitationValidity.StoredStatusesFor(shown, course, started).Order());
    }

    [Fact]
    public void StoredStatusesFor_IsConsistentWithShownStatus()
    {
        foreach (var course in Enum.GetValues<CourseStatus>())
        {
            foreach (var started in new[] { false, true })
            {
                foreach (var shown in Enum.GetValues<InvitationStatus>())
                {
                    var stored = InvitationValidity.StoredStatusesFor(shown, course, started);

                    foreach (var candidate in Enum.GetValues<InvitationStatus>())
                    {
                        Assert.Equal(
                            InvitationValidity.ShownStatus(candidate, course, started) == shown,
                            stored.Contains(candidate));
                    }
                }
            }
        }
    }
}
