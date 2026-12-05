using System.Text;
using System.Text.Json;
using EducationPlatform.Api.Endpoints.Enrollments;
using FastEndpoints;
using FluentValidation.Results;
using Microsoft.AspNetCore.Http;

namespace EducationPlatform.UnitTests.Api.Endpoints.Enrollments;

/// <summary>Spec 008: enroll keeps accepting an empty body (002) and reads the optional token.</summary>
public sealed class EnrollStudentRequestBinderTests
{
    private static readonly Guid CourseId = Guid.NewGuid();

    [Fact]
    public async Task NoBody_BindsTheRouteIdOnly()
    {
        var (request, failures) = await Bind(contentType: null, body: null);

        Assert.Equal(CourseId, request.Id);
        Assert.Null(request.InvitationToken);
        Assert.Empty(failures);
    }

    [Fact]
    public async Task JsonBody_BindsTheToken()
    {
        var (request, failures) = await Bind("application/json", """{"invitationToken":"abc"}""");

        Assert.Equal(CourseId, request.Id);
        Assert.Equal("abc", request.InvitationToken);
        Assert.Empty(failures);
    }

    [Fact]
    public async Task EmptyJsonObject_HasNoToken()
    {
        var (request, failures) = await Bind("application/json", "{}");

        Assert.Null(request.InvitationToken);
        Assert.Empty(failures);
    }

    [Fact]
    public async Task BrokenJson_IsAValidationFailure()
    {
        var (_, failures) = await Bind("application/json", "{not json");

        Assert.Single(failures);
    }

    private static async Task<(EducationPlatform.Api.Endpoints.Enrollments.DTO.EnrollStudentRequest Request, List<ValidationFailure> Failures)> Bind(
        string? contentType,
        string? body)
    {
        var http = new DefaultHttpContext();
        http.Request.RouteValues["id"] = CourseId.ToString();

        if (body is not null)
        {
            var bytes = Encoding.UTF8.GetBytes(body);
            http.Request.Body = new MemoryStream(bytes);
            http.Request.ContentLength = bytes.Length;
            http.Request.ContentType = contentType;
        }

        var failures = new List<ValidationFailure>();
        var context = new BinderContext(http, failures, null!, false, []);
        var request = await new EnrollStudentRequestBinder().BindAsync(context, CancellationToken.None);

        return (request, failures);
    }
}
