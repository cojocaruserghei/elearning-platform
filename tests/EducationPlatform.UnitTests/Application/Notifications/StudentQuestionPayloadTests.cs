using System.Text.Json;
using EducationPlatform.Application.Identity;
using EducationPlatform.Application.Notifications.Payloads;

namespace EducationPlatform.UnitTests.Application.Notifications;

/// <summary>029 data-model.md "StudentQuestionPayload".</summary>
public sealed class StudentQuestionPayloadTests
{
    private static readonly Guid CourseId = Guid.NewGuid();
    private static readonly Guid QuestionId = Guid.NewGuid();

    [Fact]
    public void Create_StartsAtOne_AndCutsTheName()
    {
        Assert.Equal(
            new StudentQuestionPayload(CourseId, "Algebra", 1, "Ana", true, QuestionId),
            StudentQuestionPayload.Create(CourseId, "Algebra", "  Ana  ", true, QuestionId));
        Assert.Equal(IdentityRules.MaxDisplayNameLength, Create(new string('a', 400)).LatestStudentName.Length);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    public void Create_WithoutAName_KeepsItEmpty(string? name)
    {
        Assert.Equal(string.Empty, Create(name).LatestStudentName);
    }

    [Fact]
    public void Json_HasExactlyTheContractNames()
    {
        using var json = JsonDocument.Parse(NotificationPayloads.Serialize(Create("Ana")));

        Assert.Equal(
            ["courseId", "courseTitle", "count", "latestStudentName", "latestIsFollowUp", "latestQuestionId"],
            json.RootElement.EnumerateObject().Select(property => property.Name));
    }

    [Fact]
    public void CombineWith_AddsTheCounts_AndTheLatestValuesWin()
    {
        var previous = new StudentQuestionPayload(CourseId, "Old title", 2, "Ion", false, Guid.NewGuid());
        using var json = JsonDocument.Parse(NotificationPayloads.Serialize(previous));

        var combined = StudentQuestionPayload.Create(CourseId, "Algebra", "Ana", true, QuestionId)
            .CombineWith(json.RootElement);

        Assert.Equal(new StudentQuestionPayload(CourseId, "Algebra", 3, "Ana", true, QuestionId), combined);
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("[]")]
    [InlineData("{\"count\":\"two\"}")]
    [InlineData("{\"count\":-4}")]
    public void CombineWith_AMissingOrBrokenCount_CountsAsZero(string existing)
    {
        using var json = JsonDocument.Parse(existing);

        Assert.Equal(1, ((StudentQuestionPayload)Create("Ana").CombineWith(json.RootElement)).Count);
    }

    private static StudentQuestionPayload Create(string? name) =>
        StudentQuestionPayload.Create(CourseId, "Algebra", name, false, QuestionId);
}
