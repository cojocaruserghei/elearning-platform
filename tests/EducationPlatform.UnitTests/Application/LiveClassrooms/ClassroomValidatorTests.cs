using EducationPlatform.Application.LiveClassrooms.UseCases.Commands.JoinLiveClassroom;
using EducationPlatform.Application.LiveClassrooms.UseCases.Commands.RemoveClassroomParticipant;
using EducationPlatform.Application.LiveClassrooms.UseCases.Queries.GetClassroomChatHistory;
using EducationPlatform.Application.LiveClassrooms.UseCases.Queries.GetClassroomMessages;
using EducationPlatform.Application.LiveClassrooms.UseCases.Queries.GetLiveClassroom;

namespace EducationPlatform.UnitTests.Application.LiveClassrooms;

public sealed class ClassroomValidatorTests
{
    private static readonly Guid ClassroomId = Guid.NewGuid();

    [Theory]
    [InlineData(1, true)]
    [InlineData(100, true)]
    [InlineData(0, false)]
    [InlineData(101, false)]
    public void GetClassroomMessages_LimitBetween1And100(int limit, bool valid)
    {
        var result = new GetClassroomMessagesQueryValidator().Validate(new GetClassroomMessagesQuery(ClassroomId, limit));

        Assert.Equal(valid, result.IsValid);
    }

    [Fact]
    public void EmptyClassroomId_IsInvalidEverywhere()
    {
        Assert.False(new GetClassroomMessagesQueryValidator().Validate(new GetClassroomMessagesQuery(Guid.Empty)).IsValid);
        Assert.False(new JoinLiveClassroomCommandValidator().Validate(new JoinLiveClassroomCommand(Guid.Empty)).IsValid);
        Assert.False(new GetLiveClassroomQueryValidator().Validate(new GetLiveClassroomQuery(Guid.Empty)).IsValid);
        Assert.False(new GetClassroomChatHistoryQueryValidator().Validate(new GetClassroomChatHistoryQuery(Guid.Empty)).IsValid);
        Assert.False(new RemoveClassroomParticipantCommandValidator()
            .Validate(new RemoveClassroomParticipantCommand(Guid.Empty, Guid.NewGuid())).IsValid);
    }

    [Fact]
    public void ValidIds_AreValid()
    {
        Assert.True(new JoinLiveClassroomCommandValidator().Validate(new JoinLiveClassroomCommand(ClassroomId)).IsValid);
        Assert.True(new GetLiveClassroomQueryValidator().Validate(new GetLiveClassroomQuery(ClassroomId)).IsValid);
    }

    [Theory]
    [InlineData(1, 1, true)]
    [InlineData(1, 100, true)]
    [InlineData(0, 50, false)]
    [InlineData(1, 0, false)]
    [InlineData(1, 101, false)]
    public void GetClassroomChatHistory_Paging(int pageNumber, int pageSize, bool valid)
    {
        var result = new GetClassroomChatHistoryQueryValidator()
            .Validate(new GetClassroomChatHistoryQuery(ClassroomId, pageNumber, pageSize));

        Assert.Equal(valid, result.IsValid);
    }
}
