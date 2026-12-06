using System.Text.Json;
using EducationPlatform.Api.Endpoints.Enrollments;
using EducationPlatform.Api.Endpoints.Enrollments.DTO;
using EducationPlatform.Api.Endpoints.Profiles;
using EducationPlatform.Api.Endpoints.Profiles.DTO;
using EducationPlatform.Api.Endpoints.Students;
using EducationPlatform.Api.Endpoints.Students.DTO;
using EducationPlatform.Application.Enrollments.DTO;
using EducationPlatform.Application.Enrollments.UseCases.Queries.GetCourseRoster;
using EducationPlatform.Application.Enrollments.UseCases.Queries.GetStudentEnrollments;
using EducationPlatform.Application.Identity.DTO;
using EducationPlatform.Application.Identity.UseCases.Queries.SearchStudents;
using EducationPlatform.Application.Profiles.Models;
using EducationPlatform.Application.Profiles.UseCases.Queries.GetUserProfile;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using FastEndpoints;
using MediatR;
using Moq;

namespace EducationPlatform.UnitTests.Api.Endpoints.Profiles;

/// <summary>
/// 014 SC-001: what a teacher can read about a student never holds an email. Each response is built from
/// what the handlers return for a teacher and searched for an <c>email</c> property and an <c>@</c>.
/// </summary>
public sealed class TeacherResponsesHaveNoEmailTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 6, 10, 0, 0, TimeSpan.Zero);
    private static readonly Guid StudentId = Guid.NewGuid();

    private readonly Mock<ISender> sender = new();

    [Fact]
    public async Task Profile()
    {
        sender.Setup(x => x.Send(It.IsAny<GetUserProfileQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(GetUserProfileResult.LimitedView(
                new LimitedUserProfile(StudentId, "Ana Popescu", "users/a/avatars/1.webp", "Hi"), "https://storage.test/a.webp"));

        var body = await RunAsync<GetUserProfileEndpoint>(e => e.HandleAsync(new UserProfileRequest { Id = StudentId }, default));

        AssertNoEmail(body);
    }

    [Fact]
    public async Task Enrollments()
    {
        var removed = Enrollment.Create(Guid.NewGuid(), StudentId, Now.AddDays(-9));
        removed.RemoveByStaff(Guid.NewGuid(), Now);
        sender.Setup(x => x.Send(It.IsAny<GetStudentEnrollmentsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(GetStudentEnrollmentsResult.Success(
                [new EnrollmentWithCourse(removed, "Algebra", "Numbers", CourseStatus.Published)], 1, 1, 20));

        var body = await RunAsync<GetStudentEnrollmentsEndpoint>(
            e => e.HandleAsync(new GetStudentEnrollmentsRequest { Id = StudentId }, default));

        AssertNoEmail(body);
        Assert.True(body.Prop("items")[0].Prop("isBlocked").GetBoolean());
    }

    [Fact]
    public async Task Roster()
    {
        // The roster handler leaves the email null for teachers (002 FR-009c).
        sender.Setup(x => x.Send(It.IsAny<GetCourseRosterQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(GetCourseRosterResult.Success(
                [new CourseRosterEntry(StudentId, "Ana", null, EnrollmentStatus.Active, Now, null, false, "users/a/avatars/1.webp")],
                1, 1, 20));

        var body = await RunAsync<GetCourseRosterEndpoint>(
            e => e.HandleAsync(new GetCourseRosterRequest { Id = Guid.NewGuid() }, default));

        var entry = body.Prop("items")[0];
        Assert.Equal(JsonValueKind.Null, entry.Prop("email").ValueKind);
        Assert.Equal("https://storage.test/users/a/avatars/1.webp", entry.Prop("avatarUrl").GetString());
        Assert.DoesNotContain("@", body.GetRawText(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task StudentSearch()
    {
        sender.Setup(x => x.Send(It.IsAny<SearchStudentsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(SearchStudentsResult.Success([new StudentOption(StudentId, "Ana", null)], 1, 1, 20));

        var body = await RunAsync<SearchStudentsEndpoint>(
            e => e.HandleAsync(new SearchStudentsRequest { Search = "ana" }, default));

        AssertNoEmail(body);
    }

    [Fact]
    public void LimitedResponse_DeclaresNoPrivateField()
    {
        var names = typeof(LimitedUserProfileResponse).GetProperties().Select(p => p.Name).Order();

        Assert.Equal(["AvatarUrl", "Bio", "DisplayName", "Id", "View"], names);
    }

    private async Task<JsonElement> RunAsync<TEndpoint>(Func<TEndpoint, Task> handle)
        where TEndpoint : class, IEndpoint
    {
        var endpoint = TestAvatarUrls.Endpoint<TEndpoint>(sender.Object);
        endpoint.HttpContext.Response.Body = new MemoryStream();
        await handle(endpoint);
        return await Materials.MaterialEndpointTestKit.ReadJsonAsync(endpoint.HttpContext);
    }

    private static void AssertNoEmail(JsonElement body)
    {
        Assert.DoesNotContain("@", body.GetRawText(), StringComparison.Ordinal);
        Assert.DoesNotContain("\"email\"", body.GetRawText(), StringComparison.OrdinalIgnoreCase);
    }
}
