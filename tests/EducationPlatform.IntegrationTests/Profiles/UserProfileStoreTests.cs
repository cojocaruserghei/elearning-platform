using EducationPlatform.Application.Common.Exceptions;
using EducationPlatform.Domain.Enums;
using EducationPlatform.Infrastructure.Identity;
using EducationPlatform.Infrastructure.Persistence;
using EducationPlatform.IntegrationTests.Courses;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EducationPlatform.IntegrationTests.Profiles;

/// <summary>Spec 014 data-model.md "ApplicationUser" and <c>IUserProfileStore</c> on PostgreSQL.</summary>
[Collection(PostgresCollection.Name)]
public sealed class UserProfileStoreTests(PostgresFixture fixture)
{
    [Fact]
    public async Task UpdateDetails_ThenGet_ReadsTheFullProfileWithRoles()
    {
        var connectionString = await fixture.CreateDatabaseAsync();
        Guid userId;
        await using (var context = PostgresFixture.CreateDbContext(connectionString))
        {
            var user = AddUser(context);
            userId = user.Id;
            var role = new IdentityRole<Guid>("Student") { Id = Guid.NewGuid(), NormalizedName = "STUDENT" };
            context.Roles.Add(role);
            context.UserRoles.Add(new IdentityUserRole<Guid> { UserId = userId, RoleId = role.Id });
            await context.SaveChangesAsync();

            Assert.True(await new UserProfileStore(context).UpdateDetailsAsync(userId, "Ana", "Chemistry.", "ro"));
            await context.SaveChangesAsync();
        }

        await using (var context = PostgresFixture.CreateDbContext(connectionString))
        {
            var profile = await new UserProfileStore(context).GetAsync(userId);

            Assert.NotNull(profile);
            Assert.Equal("Ana", profile.DisplayName);
            Assert.Equal("Chemistry.", profile.Bio);
            Assert.Equal("ro", profile.PreferredLanguage);
            Assert.Equal(ContentData.Now, profile.CreatedAt);
            Assert.Equal(["Student"], profile.Roles);
            Assert.True(profile.IsActive);
            Assert.Null(profile.AvatarStatus);
        }
    }

    [Fact]
    public async Task MissingUser_GetsNullAndFalse()
    {
        await using var context = PostgresFixture.CreateDbContext(await fixture.CreateDatabaseAsync());
        var store = new UserProfileStore(context);

        Assert.Null(await store.GetAsync(Guid.NewGuid()));
        Assert.Null(await store.GetLimitedAsync(Guid.NewGuid()));
        Assert.False(await store.UpdateDetailsAsync(Guid.NewGuid(), "x", null, null));
        Assert.Null(await store.StartAvatarUploadAsync(Guid.NewGuid(), "k"));
        Assert.Null(await store.RemoveAvatarAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task GetLimited_ReadsOnlyTheFourColumns_AndIgnoresTheStatus()
    {
        var connectionString = await fixture.CreateDatabaseAsync();
        await using var context = PostgresFixture.CreateDbContext(connectionString);
        var user = AddUser(context);
        user.IsActive = false;
        user.Bio = "Bio";
        user.AvatarKey = "users/a.webp";
        await context.SaveChangesAsync();

        var limited = await new UserProfileStore(context).GetLimitedAsync(user.Id);

        Assert.NotNull(limited);
        Assert.Equal((user.Id, "User", "users/a.webp", "Bio"), (limited.Id, limited.DisplayName, limited.AvatarKey, limited.Bio));
    }

    [Fact]
    public async Task AvatarLifecycle_KeepsTheInvariants()
    {
        await using var context = PostgresFixture.CreateDbContext(await fixture.CreateDatabaseAsync());
        var user = AddUser(context);
        await context.SaveChangesAsync();
        var store = new UserProfileStore(context);

        var before = await store.StartAvatarUploadAsync(user.Id, "p1");
        await context.SaveChangesAsync();
        Assert.Equal((null, null, (AvatarScanStatus?)null), (before!.AvatarKey, before.PendingAvatarKey, before.Status));
        await AssertStateAsync(store, user.Id, null, "p1", AvatarScanStatus.Pending);

        // A newer upload replaces the pending one; the old key can no longer complete.
        var replaced = await store.StartAvatarUploadAsync(user.Id, "p2");
        await context.SaveChangesAsync();
        Assert.Equal("p1", replaced!.PendingAvatarKey);
        Assert.Null(await store.CompleteAvatarAsync(user.Id, "p1", "a1"));
        Assert.False(await store.RejectAvatarAsync(user.Id, "p1"));

        var completed = await store.CompleteAvatarAsync(user.Id, "p2", "a2");
        await context.SaveChangesAsync();
        Assert.Equal("p2", completed!.PendingAvatarKey);
        await AssertStateAsync(store, user.Id, "a2", null, AvatarScanStatus.Clean);

        await store.StartAvatarUploadAsync(user.Id, "p3");
        Assert.True(await store.RejectAvatarAsync(user.Id, "p3"));
        await context.SaveChangesAsync();
        await AssertStateAsync(store, user.Id, "a2", null, AvatarScanStatus.Rejected);

        var removed = await store.RemoveAvatarAsync(user.Id);
        await context.SaveChangesAsync();
        Assert.Equal("a2", removed!.AvatarKey);
        await AssertStateAsync(store, user.Id, null, null, null);
    }

    [Fact]
    public async Task EveryWrite_ChangesTheConcurrencyStamp_SoAStaleWriterLoses()
    {
        var connectionString = await fixture.CreateDatabaseAsync();
        Guid userId;
        await using (var setup = PostgresFixture.CreateDbContext(connectionString))
        {
            userId = AddUser(setup).Id;
            await setup.SaveChangesAsync();
        }

        await using var first = PostgresFixture.CreateDbContext(connectionString);
        await using var second = PostgresFixture.CreateDbContext(connectionString);
        await new UserProfileStore(first).StartAvatarUploadAsync(userId, "p1");
        await new UserProfileStore(second).RemoveAvatarAsync(userId);

        await first.SaveChangesAsync();

        await Assert.ThrowsAsync<ConcurrencyConflictException>(() => second.SaveChangesAsync());
    }

    [Fact]
    public async Task ListPending_ReturnsOnlyPendingUploads()
    {
        await using var context = PostgresFixture.CreateDbContext(await fixture.CreateDatabaseAsync());
        var pending = AddUser(context);
        var clean = AddUser(context);
        await context.SaveChangesAsync();
        var store = new UserProfileStore(context);
        await store.StartAvatarUploadAsync(pending.Id, "p1");
        await store.StartAvatarUploadAsync(clean.Id, "p2");
        await store.CompleteAvatarAsync(clean.Id, "p2", "a2");
        await context.SaveChangesAsync();

        var list = await store.ListPendingAsync(10);

        var only = Assert.Single(list);
        Assert.Equal((pending.Id, "p1"), (only.UserId, only.PendingAvatarKey));
    }

    [Theory]
    [InlineData("de", null)]
    [InlineData(null, 4)]
    public async Task CheckConstraints_RefuseUnknownValues(string? language, int? status)
    {
        await using var context = PostgresFixture.CreateDbContext(await fixture.CreateDatabaseAsync());
        var user = AddUser(context);
        user.PreferredLanguage = language;
        user.AvatarScanStatus = (AvatarScanStatus?)status;

        var exception = await Assert.ThrowsAnyAsync<Exception>(() => context.SaveChangesAsync());
        Assert.Contains("CK_AspNetUsers_", exception.InnerException?.Message ?? exception.Message);
    }

    private static ApplicationUser AddUser(EducationPlatformDbContext context)
    {
        var user = ContentData.AddUser(context);
        user.CreatedAt = ContentData.Now;
        return user;
    }

    private static async Task AssertStateAsync(
        UserProfileStore store,
        Guid userId,
        string? avatarKey,
        string? pendingKey,
        AvatarScanStatus? status)
    {
        var state = await store.GetAvatarStateAsync(userId);
        Assert.NotNull(state);
        Assert.Equal((avatarKey, pendingKey, status), (state.AvatarKey, state.PendingAvatarKey, state.Status));
    }
}
