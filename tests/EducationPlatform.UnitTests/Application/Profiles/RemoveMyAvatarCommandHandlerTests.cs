using EducationPlatform.Application.Courses.Materials.Jobs;
using EducationPlatform.Application.Profiles.UseCases.Commands.RemoveMyAvatar;
using EducationPlatform.Domain.Enums;
using EducationPlatform.UnitTests.Application.Identity;
using EducationPlatform.UnitTests.Application.Notifications;

namespace EducationPlatform.UnitTests.Application.Profiles;

/// <summary>014 US1 AC4, research R14.</summary>
public sealed class RemoveMyAvatarCommandHandlerTests
{
    private readonly FakeUserProfileStore profiles = new();
    private readonly RecordingJobScheduler jobs = new();
    private readonly CountingUnitOfWork unitOfWork = new();

    [Fact]
    public async Task ClearsTheAvatar_AndDeletesBothFiles()
    {
        var user = profiles.Add();
        user.AvatarKey = "users/a/avatars/1.webp";
        user.PendingAvatarKey = "users/a/avatars/2/original";
        user.AvatarStatus = AvatarScanStatus.Pending;

        var result = await Handle(user.Id);

        Assert.True(result.Succeeded);
        Assert.Null(user.AvatarKey);
        Assert.Null(user.PendingAvatarKey);
        Assert.Null(user.AvatarStatus);
        Assert.Equal(
            [new DeleteStoredFileJob("users/a/avatars/1.webp"), new DeleteStoredFileJob("users/a/avatars/2/original")],
            jobs.Enqueued);
        Assert.Equal(1, unitOfWork.Saves);
    }

    [Fact]
    public async Task NoAvatar_IsStillSuccess()
    {
        var user = profiles.Add();

        var result = await Handle(user.Id);

        Assert.True(result.Succeeded);
        Assert.Empty(jobs.Enqueued);
    }

    [Fact]
    public async Task MissingUser_IsNotFound()
    {
        var result = await Handle(Guid.NewGuid());

        Assert.Equal(RemoveMyAvatarError.NotFound, result.Error);
        Assert.Equal(0, unitOfWork.Saves);
    }

    private Task<RemoveMyAvatarResult> Handle(Guid userId) =>
        new RemoveMyAvatarCommandHandler(
                IdentityTestData.CurrentUser(userId, "Student").Object,
                profiles,
                jobs,
                unitOfWork)
            .Handle(new RemoveMyAvatarCommand(), CancellationToken.None);
}
