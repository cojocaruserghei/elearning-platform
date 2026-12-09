using System.Text.Json;
using EducationPlatform.Application.Identity;
using EducationPlatform.Application.Notifications.Payloads;

namespace EducationPlatform.UnitTests.Application.Notifications;

/// <summary>025 data-model.md "StudentEnrolledPayload".</summary>
public sealed class StudentEnrolledPayloadTests
{
    private static readonly Guid CourseId = Guid.NewGuid();

    [Fact]
    public void Create_KeepsTheFields_WithACountOfOne()
    {
        var payload = StudentEnrolledPayload.Create(CourseId, "Algebra", "  Ana  ", true);

        Assert.Equal(new StudentEnrolledPayload(CourseId, "Algebra", 1, "Ana", true), payload);
    }

    [Fact]
    public void Create_CutsALongName_ToTheDisplayNameLimit()
    {
        var payload = StudentEnrolledPayload.Create(CourseId, "Algebra", new string('a', 400), false);

        Assert.Equal(IdentityRules.MaxDisplayNameLength, payload.LatestStudentName.Length);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithoutAName_KeepsItEmpty(string? name)
    {
        Assert.Equal(string.Empty, StudentEnrolledPayload.Create(CourseId, "Algebra", name, false).LatestStudentName);
    }

    [Fact]
    public void Json_UsesTheContractNames()
    {
        using var json = JsonDocument.Parse(
            NotificationPayloads.Serialize(StudentEnrolledPayload.Create(CourseId, "Algebra", "Ana", false)));

        Assert.Equal(CourseId, json.RootElement.GetProperty("courseId").GetGuid());
        Assert.Equal("Algebra", json.RootElement.GetProperty("courseTitle").GetString());
        Assert.Equal(1, json.RootElement.GetProperty("count").GetInt32());
        Assert.Equal("Ana", json.RootElement.GetProperty("latestStudentName").GetString());
        Assert.False(json.RootElement.GetProperty("latestViaInvitation").GetBoolean());
    }

    [Fact]
    public void CombineWith_AddsThePreviousCount_AndTakesTheLatestStudent()
    {
        var previous = Element(new StudentEnrolledPayload(CourseId, "Algebra", 2, "Ion", false));

        var combined = (StudentEnrolledPayload)StudentEnrolledPayload.Create(CourseId, "Algebra", "Ana", true)
            .CombineWith(previous);

        Assert.Equal(new StudentEnrolledPayload(CourseId, "Algebra", 3, "Ana", true), combined);
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("{\"count\":\"two\"}")]
    [InlineData("{\"count\":-4}")]
    public void CombineWith_AMissingOrBadCount_CountsAsZero(string existing)
    {
        using var json = JsonDocument.Parse(existing);

        var combined = (StudentEnrolledPayload)StudentEnrolledPayload.Create(CourseId, "Algebra", "Ana", false)
            .CombineWith(json.RootElement);

        Assert.Equal(1, combined.Count);
    }

    private static JsonElement Element(object payload) =>
        JsonDocument.Parse(NotificationPayloads.Serialize(payload)).RootElement.Clone();
}
