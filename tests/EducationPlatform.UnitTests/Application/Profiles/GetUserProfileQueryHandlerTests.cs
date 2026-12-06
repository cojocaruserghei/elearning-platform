using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Enrollments.Interfaces;
using EducationPlatform.Application.Profiles.Interfaces;
using EducationPlatform.Application.Profiles.Models;
using EducationPlatform.Application.Profiles.Services;
using EducationPlatform.Application.Profiles.UseCases.Queries.GetUserProfile;
using EducationPlatform.UnitTests.Application.Identity;
using Moq;

namespace EducationPlatform.UnitTests.Application.Profiles;

/// <summary>014 research R6: who sees a full profile, a limited one, or nothing.</summary>
public sealed class GetUserProfileQueryHandlerTests
{
    private readonly FakeUserProfileStore store = new();
    private readonly Mock<IUserProfileStore> spy;
    private readonly Mock<IEnrollmentRepository> enrollments = new();
    private readonly Mock<IFileStorage> storage = new();
    private readonly StoredProfile student;

    public GetUserProfileQueryHandlerTests()
    {
        student = store.Add();
        student.AvatarKey = "users/s/avatars/1.webp";
        spy = new Mock<IUserProfileStore>();
        spy.Setup(x => x.GetAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .Returns<Guid, CancellationToken>((id, ct) => store.GetAsync(id, ct));
        spy.Setup(x => x.GetLimitedAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .Returns<Guid, CancellationToken>((id, ct) => store.GetLimitedAsync(id, ct));
        storage
            .Setup(x => x.GetStreamUrl(It.IsAny<string>(), "image/webp", It.IsAny<TimeSpan>()))
            .Returns(new SignedUrl(new Uri("https://storage.test/a.webp"), DateTimeOffset.UnixEpoch));
    }

    // US2.
    [Fact]
    public async Task Self_GetsTheFullView()
    {
        var result = await Handle(student.Id, student.Id, "Student");

        Assert.Equal(ProfileView.Full, result.View);
        Assert.Equal(student.Email, result.Full!.Email);
        Assert.Equal("https://storage.test/a.webp", result.AvatarUrl);
    }

    [Theory]
    [InlineData("Admin")]
    [InlineData("Admin", "Teacher")]
    public async Task Admin_GetsTheFullView_OfAnyUser(params string[] roles)
    {
        var result = await Handle(Guid.NewGuid(), student.Id, roles);

        Assert.Equal(ProfileView.Full, result.View);
        Assert.NotNull(result.Full);
        Assert.Null(result.Limited);
        enrollments.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Admin_MissingUser_IsNotFound() =>
        Assert.Equal(GetUserProfileError.NotFound, (await Handle(Guid.NewGuid(), Guid.NewGuid(), "Admin")).Error);

    [Fact]
    public async Task AnotherStudent_IsNotFound()
    {
        var result = await Handle(Guid.NewGuid(), student.Id, "Student");

        Assert.Equal(GetUserProfileError.NotFound, result.Error);
        spy.Verify(x => x.GetAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    // US3: Active, Withdrawn and removed enrollments all count as a link, so does a deactivated student;
    // the repository answers that with any enrollment row.
    [Fact]
    public async Task LinkedTeacher_GetsTheLimitedView_AndNeverTheFullRead()
    {
        var teacherId = Guid.NewGuid();
        Linked(teacherId);

        var result = await Handle(teacherId, student.Id, "Teacher");

        Assert.Equal(ProfileView.Limited, result.View);
        Assert.Null(result.Full);
        Assert.Equal(new LimitedUserProfile(student.Id, student.DisplayName, student.AvatarKey, student.Bio), result.Limited);
        Assert.Equal("https://storage.test/a.webp", result.AvatarUrl);
        spy.Verify(x => x.GetAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task UnlinkedTeacher_IsNotFound()
    {
        var result = await Handle(Guid.NewGuid(), student.Id, "Teacher");

        Assert.Equal(GetUserProfileError.NotFound, result.Error);
        spy.Verify(x => x.GetLimitedAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task LinkedTeacher_MissingUser_IsNotFound()
    {
        var teacherId = Guid.NewGuid();
        var missing = Guid.NewGuid();
        enrollments
            .Setup(x => x.IsStudentLinkedToTeacherAsync(missing, teacherId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        Assert.Equal(GetUserProfileError.NotFound, (await Handle(teacherId, missing, "Teacher")).Error);
    }

    [Fact]
    public async Task StudentWithAnEnrollmentLink_IsStillNotFound()
    {
        // Only teachers get the limited view; a student never sees another student.
        var callerId = Guid.NewGuid();
        Linked(callerId);

        Assert.Equal(GetUserProfileError.NotFound, (await Handle(callerId, student.Id, "Student")).Error);
    }

    [Fact]
    public async Task Anonymous_IsNotFound() =>
        Assert.Equal(GetUserProfileError.NotFound, (await Handle(null, student.Id)).Error);

    private void Linked(Guid teacherId) =>
        enrollments
            .Setup(x => x.IsStudentLinkedToTeacherAsync(student.Id, teacherId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

    private Task<GetUserProfileResult> Handle(Guid? callerId, Guid userId, params string[] roles) =>
        new GetUserProfileQueryHandler(
                IdentityTestData.CurrentUser(callerId, roles).Object,
                spy.Object,
                enrollments.Object,
                new AvatarUrls(storage.Object, new ProfileOptions()))
            .Handle(new GetUserProfileQuery(userId), CancellationToken.None);
}
