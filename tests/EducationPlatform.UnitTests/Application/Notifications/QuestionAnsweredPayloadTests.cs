using System.Text.Json;
using EducationPlatform.Application.Notifications.Payloads;

namespace EducationPlatform.UnitTests.Application.Notifications;

/// <summary>029 data-model.md "QuestionAnsweredPayload".</summary>
public sealed class QuestionAnsweredPayloadTests
{
    private static readonly QuestionAnsweredPayload Payload =
        QuestionAnsweredPayload.Create(Guid.NewGuid(), "Algebra", Guid.NewGuid());

    [Fact]
    public void Json_HasExactlyTheContractNames()
    {
        using var json = JsonDocument.Parse(NotificationPayloads.Serialize(Payload));

        Assert.Equal(
            ["courseId", "courseTitle", "questionId", "count"],
            json.RootElement.EnumerateObject().Select(property => property.Name));
        Assert.Equal(1, Payload.Count);
    }

    [Theory]
    [InlineData("{\"count\":2,\"courseTitle\":\"Old title\"}", 3)]
    [InlineData("{}", 1)]
    [InlineData("{\"count\":null}", 1)]
    public void CombineWith_AddsTheCounts_AndTheLatestTitleWins(string existing, int expected)
    {
        using var json = JsonDocument.Parse(existing);

        Assert.Equal(Payload with { Count = expected }, Payload.CombineWith(json.RootElement));
    }
}
