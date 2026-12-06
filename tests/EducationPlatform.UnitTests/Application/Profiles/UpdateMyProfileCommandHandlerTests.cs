using EducationPlatform.Application.Common.Exceptions;
using EducationPlatform.Application.Profiles.UseCases.Commands.UpdateMyProfile;
using EducationPlatform.UnitTests.Application.Identity;

namespace EducationPlatform.UnitTests.Application.Profiles;

/// <summary>014 US1 AC2, research R11.</summary>
public sealed class UpdateMyProfileCommandHandlerTests
{
    private readonly FakeUserProfileStore profiles = new();
    private readonly CountingUnitOfWork unitOfWork = new();

    [Fact]
    public async Task Success_TrimsAndStores()
    {
        var user = profiles.Add();

        var result = await Handle(user.Id, new UpdateMyProfileCommand("  Ana P.  ", "  I teach maths.  ", "ro"));

        Assert.True(result.Succeeded);
        Assert.Equal("Ana P.", user.DisplayName);
        Assert.Equal("I teach maths.", user.Bio);
        Assert.Equal("ro", user.PreferredLanguage);
        Assert.Equal(1, unitOfWork.Saves);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public async Task EmptyBio_IsStoredAsNull(string? bio)
    {
        var user = profiles.Add();
        user.Bio = "old";

        await Handle(user.Id, new UpdateMyProfileCommand("Ana", bio, null));

        Assert.Null(user.Bio);
        Assert.Null(user.PreferredLanguage);
    }

    [Fact]
    public async Task MissingUser_IsNotFound()
    {
        var result = await Handle(Guid.NewGuid(), new UpdateMyProfileCommand("Ana", null, null));

        Assert.Equal(UpdateMyProfileError.NotFound, result.Error);
        Assert.Equal(0, unitOfWork.Saves);
    }

    [Fact]
    public async Task OneConcurrentChange_IsRetried()
    {
        var user = profiles.Add();
        unitOfWork.FailNext();

        var result = await Handle(user.Id, new UpdateMyProfileCommand("Ana", null, "en"));

        Assert.True(result.Succeeded);
        Assert.Equal(1, unitOfWork.Discards);
        Assert.Equal(1, unitOfWork.Saves);
    }

    [Fact]
    public async Task TwoConcurrentChanges_Throw()
    {
        var user = profiles.Add();
        unitOfWork.FailNext(2);

        await Assert.ThrowsAsync<ConcurrencyConflictException>(
            () => Handle(user.Id, new UpdateMyProfileCommand("Ana", null, "en")));
    }

    private Task<UpdateMyProfileResult> Handle(Guid userId, UpdateMyProfileCommand command) =>
        new UpdateMyProfileCommandHandler(
                IdentityTestData.CurrentUser(userId, "Student").Object,
                profiles,
                unitOfWork)
            .Handle(command, CancellationToken.None);
}
