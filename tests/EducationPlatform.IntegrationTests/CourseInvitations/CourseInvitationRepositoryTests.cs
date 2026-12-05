using EducationPlatform.Application.Common.Exceptions;
using EducationPlatform.Application.CourseInvitations;
using EducationPlatform.Application.Identity.Interfaces;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using EducationPlatform.Infrastructure.Persistence.Repositories;
using EducationPlatform.IntegrationTests.Notifications;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace EducationPlatform.IntegrationTests.CourseInvitations;

/// <summary>Spec 008 T018: the CourseInvitations table, its indexes and the lookups 008 added.</summary>
[Collection(PostgresCollection.Name)]
public sealed class CourseInvitationRepositoryTests(PostgresFixture fixture)
{
    private static readonly DateTimeOffset Now = new(2026, 12, 6, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task SecondPendingInvitation_ForTheSameStudent_ViolatesTheIndex_UntilTheFirstIsDeclined()
    {
        var (cs, teacherId, courseId) = await SeedAsync();
        var student = await NotificationSeed.UserAsync(cs, "Ana");
        var first = CourseInvitation.CreateForStudent(courseId, teacherId, student.Id, Hash(), Now);
        await AddAsync(cs, first);

        var duplicate = await Assert.ThrowsAsync<UniqueConstraintViolationException>(() =>
            AddAsync(cs, CourseInvitation.CreateForStudent(courseId, teacherId, student.Id, Hash(), Now)));
        Assert.Equal("IX_CourseInvitations_CourseId_StudentId_Pending", duplicate.ConstraintName);

        await NotificationSeed.SaveAsync(cs, async context =>
            (await context.CourseInvitations.SingleAsync(row => row.Id == first.Id)).Decline(Now));
        await AddAsync(cs, CourseInvitation.CreateForStudent(courseId, teacherId, student.Id, Hash(), Now));
    }

    [Fact]
    public async Task SecondPendingInvitation_ForTheSameEmail_ViolatesTheIndex_UntilTheFirstIsRevoked()
    {
        var (cs, teacherId, courseId) = await SeedAsync();
        var first = CourseInvitation.CreateForEmail(courseId, teacherId, "ana@example.com", Hash(), Now);
        await AddAsync(cs, first);

        var duplicate = await Assert.ThrowsAsync<UniqueConstraintViolationException>(() =>
            AddAsync(cs, CourseInvitation.CreateForEmail(courseId, teacherId, "ana@example.com", Hash(), Now)));
        Assert.Equal("IX_CourseInvitations_CourseId_Email_Pending", duplicate.ConstraintName);

        await NotificationSeed.SaveAsync(cs, async context =>
            (await context.CourseInvitations.SingleAsync(row => row.Id == first.Id)).Revoke(Now));
        await AddAsync(cs, CourseInvitation.CreateForEmail(courseId, teacherId, "ana@example.com", Hash(), Now));

        // Another course may invite the same address.
        var other = await NotificationSeed.PublishedCourseAsync(cs, teacherId, Now, "Physics");
        await AddAsync(cs, CourseInvitation.CreateForEmail(other.Id, teacherId, "ana@example.com", Hash(), Now));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task CheckConstraint_RefusesBothOrNeitherTarget(bool both)
    {
        var (cs, teacherId, courseId) = await SeedAsync();
        var student = await NotificationSeed.UserAsync(cs, "Ana");

        await using var context = PostgresFixture.CreateDbContext(cs);
        var exception = await Assert.ThrowsAsync<PostgresException>(() => context.Database.ExecuteSqlAsync($"""
            INSERT INTO "CourseInvitations" ("Id", "CourseId", "InvitedByTeacherId", "StudentId", "Email", "TokenHash", "Status", "CreatedAt")
            VALUES ({Guid.NewGuid()}, {courseId}, {teacherId}, {(both ? student.Id : (Guid?)null)}, {(both ? "ana@example.com" : null)}, {Hash()}, 1, {Now})
            """));

        Assert.Equal("CK_CourseInvitations_Target", exception.ConstraintName);
    }

    [Fact]
    public async Task GetByTokenHash_ReturnsTheInvitationWithItsCourse()
    {
        var (cs, teacherId, courseId) = await SeedAsync();
        var (_, hash) = InvitationTokens.Create();
        var invitation = CourseInvitation.CreateForEmail(courseId, teacherId, "ana@example.com", hash, Now);
        await AddAsync(cs, invitation);
        await NotificationSeed.SessionAsync(cs, courseId, Now.AddHours(-1), change: session => session.Start(Now));

        await using var context = PostgresFixture.CreateDbContext(cs);
        var found = await new CourseInvitationRepository(context).GetByTokenHashAsync(hash);

        Assert.NotNull(found);
        Assert.Equal(invitation.Id, found.Invitation.Id);
        Assert.Equal("Algebra", found.CourseTitle);
        Assert.Equal(CourseStatus.Published, found.CourseStatus);
        Assert.True(found.CourseHasStartedSession);
        Assert.False(found.IsUsable);
        Assert.Null(await new CourseInvitationRepository(context).GetByTokenHashAsync(Hash()));
    }

    [Fact]
    public async Task ListPendingForUser_MatchesIdOrEmail_NewestFirst_UpToMax()
    {
        var (cs, teacherId, courseId) = await SeedAsync();
        var physics = await NotificationSeed.PublishedCourseAsync(cs, teacherId, Now, "Physics");
        var chemistry = await NotificationSeed.PublishedCourseAsync(cs, teacherId, Now, "Chemistry");
        var student = await NotificationSeed.UserAsync(cs, "Student");

        var oldest = CourseInvitation.CreateForStudent(courseId, teacherId, student.Id, Hash(), Now.AddHours(-3));
        var byEmail = CourseInvitation.CreateForEmail(physics.Id, teacherId, "ana@example.com", Hash(), Now.AddHours(-2));
        var newest = CourseInvitation.CreateForStudent(chemistry.Id, teacherId, student.Id, Hash(), Now.AddHours(-1));
        var declined = CourseInvitation.CreateForEmail(courseId, teacherId, "ana@example.com", Hash(), Now);
        declined.Decline(Now);
        foreach (var invitation in new[] { oldest, byEmail, newest, declined })
        {
            await AddAsync(cs, invitation);
        }

        await AddAsync(cs, CourseInvitation.CreateForEmail(chemistry.Id, teacherId, "bob@example.com", Hash(), Now));

        await using var context = PostgresFixture.CreateDbContext(cs);
        var repository = new CourseInvitationRepository(context);

        var all = await repository.ListPendingForUserAsync(student.Id, "ana@example.com", 50);
        Assert.Equal([newest.Id, byEmail.Id, oldest.Id], all.Select(row => row.Invitation.Id));
        Assert.Equal(["Chemistry", "Physics", "Algebra"], all.Select(row => row.CourseTitle));
        Assert.All(all, row => Assert.True(row.IsUsable));

        var firstTwo = await repository.ListPendingForUserAsync(student.Id, "ana@example.com", 2);
        Assert.Equal([newest.Id, byEmail.Id], firstTwo.Select(row => row.Invitation.Id));

        var byIdOnly = await repository.ListPendingForUserAsync(student.Id, null, 50);
        Assert.Equal([newest.Id, oldest.Id], byIdOnly.Select(row => row.Invitation.Id));
    }

    [Fact]
    public async Task CountCreatedSince_CountsOnlyThatCourseFromThatTime()
    {
        var (cs, teacherId, courseId) = await SeedAsync();
        var other = await NotificationSeed.PublishedCourseAsync(cs, teacherId, Now, "Physics");
        await AddAsync(cs, CourseInvitation.CreateForEmail(courseId, teacherId, "a@example.com", Hash(), Now.AddDays(-1)));
        await AddAsync(cs, CourseInvitation.CreateForEmail(courseId, teacherId, "b@example.com", Hash(), Now));
        await AddAsync(cs, CourseInvitation.CreateForEmail(courseId, teacherId, "c@example.com", Hash(), Now.AddHours(1)));
        await AddAsync(cs, CourseInvitation.CreateForEmail(other.Id, teacherId, "d@example.com", Hash(), Now));

        await using var context = PostgresFixture.CreateDbContext(cs);

        Assert.Equal(2, await new CourseInvitationRepository(context).CountCreatedSinceAsync(courseId, Now));
    }

    [Fact]
    public async Task HasStartedSession_IgnoresScheduledAndCancelled()
    {
        var (cs, _, courseId) = await SeedAsync();
        await NotificationSeed.SessionAsync(cs, courseId, Now.AddDays(1));
        await NotificationSeed.SessionAsync(cs, courseId, Now.AddDays(2), change: session => session.Cancel(Now));

        await using (var context = PostgresFixture.CreateDbContext(cs))
        {
            Assert.False(await new CourseSessionRepository(context).HasStartedSessionAsync(courseId));
        }

        await NotificationSeed.SessionAsync(cs, courseId, Now.AddHours(-2), change: session =>
        {
            session.Start(Now.AddHours(-2));
            session.Complete(Now.AddHours(-1));
        });

        await using (var context = PostgresFixture.CreateDbContext(cs))
        {
            Assert.True(await new CourseSessionRepository(context).HasStartedSessionAsync(courseId));
        }
    }

    [Fact]
    public async Task GetDisplayNames_ReturnsKnownUsersOnly()
    {
        var cs = await fixture.CreateDatabaseAsync();
        var ana = await NotificationSeed.UserAsync(cs, "Ana");
        var ion = await NotificationSeed.UserAsync(cs, "Ion");

        await using var context = PostgresFixture.CreateDbContext(cs);
        var names = await new UserProfileRepository(context).GetDisplayNamesAsync([ana.Id, ion.Id, Guid.NewGuid()]);

        Assert.Equal(2, names.Count);
        Assert.Equal("Ana", names[ana.Id]);
        Assert.Equal("Ion", names[ion.Id]);
    }

    [Fact]
    public async Task FindByEmailsAndIds_ReportRoleAndActiveState()
    {
        using var host = await InvitationTestHost.CreateAsync(fixture);
        var student = await host.UserAsync("Ana@Example.com", "Student", "Ana");
        var former = await host.UserAsync("former@example.com", "Student", "Former", isActive: false);
        var teacher = await host.UserAsync("ion@example.com", "Teacher", "Ion");

        var byEmail = await host.InScopeAsync(provider => provider.GetRequiredService<IIdentityService>()
            .FindByEmailsAsync(["ana@example.com", "former@example.com", "ion@example.com", "nobody@example.com"]));
        var byId = await host.InScopeAsync(provider => provider.GetRequiredService<IIdentityService>()
            .FindByIdsAsync([student, teacher, Guid.NewGuid()]));

        Assert.Equal(3, byEmail.Count);
        var ana = byEmail.Single(match => match.Id == student);
        Assert.Equal("ana@example.com", ana.Email);
        Assert.True(ana.IsActiveStudent);
        Assert.False(byEmail.Single(match => match.Id == former).IsActive);
        Assert.True(byEmail.Single(match => match.Id == former).IsStudent);
        Assert.False(byEmail.Single(match => match.Id == teacher).IsStudent);
        Assert.Equal(new[] { student, teacher }.Order(), byId.Select(match => match.Id).Order());
    }

    private async Task<(string ConnectionString, Guid TeacherId, Guid CourseId)> SeedAsync()
    {
        var cs = await fixture.CreateDatabaseAsync();
        var teacher = await NotificationSeed.UserAsync(cs, "Teacher");
        var course = await NotificationSeed.PublishedCourseAsync(cs, teacher.Id, Now);
        return (cs, teacher.Id, course.Id);
    }

    private static async Task AddAsync(string connectionString, CourseInvitation invitation)
    {
        await using var context = PostgresFixture.CreateDbContext(connectionString);
        new CourseInvitationRepository(context).Add(invitation);
        await context.SaveChangesAsync();
    }

    private static string Hash() => InvitationTokens.Create().Hash;
}
