using EducationPlatform.Application.LiveClassrooms.Access;
using EducationPlatform.Application.LiveClassrooms.Interfaces;
using EducationPlatform.Application.LiveClassrooms.UseCases.Queries.GetClassroomChatHistory;
using EducationPlatform.Application.LiveClassrooms.UseCases.Queries.GetClassroomMessages;
using EducationPlatform.Application.LiveClassrooms.UseCases.Queries.GetLiveClassroom;
using EducationPlatform.Application.Recordings.Interfaces;
using EducationPlatform.Domain.Entities;
using Moq;

namespace EducationPlatform.UnitTests.Application.LiveClassrooms;

public sealed class ClassroomQueryHandlerTests
{
    private readonly ClassroomAccessFixture fixture = new();
    private readonly Mock<IClassroomMessageRepository> messages = new();
    private readonly Mock<IClassroomBlockStore> blocks = new();
    private readonly Mock<ISessionRecordingRepository> recordings = new();

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task GetLiveClassroom_Allowed_ReturnsTheClassroomAndTheModeratorFlag(bool asTeacher)
    {
        if (asTeacher)
        {
            fixture.AllowAsTeacher();
        }

        var result = await new GetLiveClassroomQueryHandler(fixture.Service.Object, recordings.Object)
            .Handle(new GetLiveClassroomQuery(fixture.Classroom.Id), CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.Same(fixture.Classroom, result.Classroom);
        Assert.Same(fixture.Session, result.Session);
        Assert.Equal("Algebra", result.CourseTitle);
        Assert.Equal(asTeacher, result.IsModerator);
        // 017: only the course's own teacher is its teacher.
        Assert.Equal(asTeacher, result.IsCourseTeacher);
    }

    [Theory]
    [InlineData(ClassroomAccessError.Forbidden, GetLiveClassroomError.Forbidden)]
    [InlineData(ClassroomAccessError.NotFound, GetLiveClassroomError.NotFound)]
    public async Task GetLiveClassroom_AccessRefused_MapsTheError(ClassroomAccessError accessError, GetLiveClassroomError error)
    {
        fixture.Refuse(accessError);

        var result = await new GetLiveClassroomQueryHandler(fixture.Service.Object, recordings.Object)
            .Handle(new GetLiveClassroomQuery(fixture.Classroom.Id), CancellationToken.None);

        Assert.False(result.Succeeded);
        Assert.Equal(error, result.Error);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task GetLiveClassroom_Allowed_ReportsWhetherTheSessionIsRecording(bool isRecording)
    {
        // 013 research R13.
        recordings
            .Setup(repository => repository.IsRecordingAsync(fixture.Session.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(isRecording);

        var result = await new GetLiveClassroomQueryHandler(fixture.Service.Object, recordings.Object)
            .Handle(new GetLiveClassroomQuery(fixture.Classroom.Id), CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.Equal(isRecording, result.IsRecording);
    }

    [Fact]
    public async Task GetClassroomMessages_OpenClassroom_ReturnsTheRecentMessages()
    {
        var message = ClassroomMessage.Create(fixture.Classroom.Id, fixture.StudentId, "Sam", "Hi", ClassroomAccessFixture.Now);
        messages
            .Setup(r => r.GetRecentAsync(fixture.Classroom.Id, 50, It.IsAny<CancellationToken>()))
            .ReturnsAsync([message]);

        var result = await new GetClassroomMessagesQueryHandler(fixture.Service.Object, messages.Object)
            .Handle(new GetClassroomMessagesQuery(fixture.Classroom.Id), CancellationToken.None);

        Assert.True(result.Succeeded);
        var item = Assert.Single(result.Messages);
        Assert.Equal(message.Id, item.Id);
        Assert.Equal("Hi", item.Content);
    }

    [Fact]
    public async Task GetClassroomMessages_ClosedClassroom_IsRefused()
    {
        fixture.Classroom.Close(ClassroomAccessFixture.Now);

        var result = await new GetClassroomMessagesQueryHandler(fixture.Service.Object, messages.Object)
            .Handle(new GetClassroomMessagesQuery(fixture.Classroom.Id), CancellationToken.None);

        Assert.Equal(GetClassroomMessagesError.ClassroomClosed, result.Error);
        Assert.Empty(result.Messages);
    }

    [Theory]
    [InlineData(ClassroomAccessError.Forbidden, GetClassroomMessagesError.Forbidden)]
    [InlineData(ClassroomAccessError.NotFound, GetClassroomMessagesError.NotFound)]
    public async Task GetClassroomMessages_AccessRefused_MapsTheError(
        ClassroomAccessError accessError,
        GetClassroomMessagesError error)
    {
        fixture.Refuse(accessError);

        var result = await new GetClassroomMessagesQueryHandler(fixture.Service.Object, messages.Object)
            .Handle(new GetClassroomMessagesQuery(fixture.Classroom.Id), CancellationToken.None);

        Assert.Equal(error, result.Error);
    }

    [Fact]
    public async Task GetClassroomChatHistory_ClosedClassroom_ReturnsTheRequestedPage()
    {
        // 004 FR-015.
        fixture.Classroom.Close(ClassroomAccessFixture.Now);
        var message = ClassroomMessage.Create(fixture.Classroom.Id, fixture.StudentId, "Sam", "Hi", ClassroomAccessFixture.Now);
        messages
            .Setup(r => r.GetPageAsync(fixture.Classroom.Id, 2, 10, It.IsAny<CancellationToken>()))
            .ReturnsAsync(([message], 11));

        var result = await HistoryHandler().Handle(
            new GetClassroomChatHistoryQuery(fixture.Classroom.Id, 2, 10),
            CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.Equal(message.Id, Assert.Single(result.Items!).Id);
        Assert.Equal(11, result.TotalCount);
        Assert.Equal(2, result.PageNumber);
        Assert.Equal(10, result.PageSize);
        Assert.Equal(2, result.TotalPages);
    }

    [Fact]
    public async Task GetClassroomChatHistory_RemovedStudent_IsForbidden()
    {
        blocks
            .Setup(s => s.IsBlockedAsync(fixture.Classroom.Id, fixture.StudentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var result = await HistoryHandler().Handle(new GetClassroomChatHistoryQuery(fixture.Classroom.Id), CancellationToken.None);

        Assert.Equal(GetClassroomChatHistoryError.Forbidden, result.Error);
        messages.Verify(
            r => r.GetPageAsync(It.IsAny<Guid>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Theory]
    [InlineData(ClassroomAccessError.Forbidden, GetClassroomChatHistoryError.Forbidden)]
    [InlineData(ClassroomAccessError.NotFound, GetClassroomChatHistoryError.NotFound)]
    public async Task GetClassroomChatHistory_AccessRefused_MapsTheError(
        ClassroomAccessError accessError,
        GetClassroomChatHistoryError error)
    {
        fixture.Refuse(accessError);

        var result = await HistoryHandler().Handle(new GetClassroomChatHistoryQuery(fixture.Classroom.Id), CancellationToken.None);

        Assert.False(result.Succeeded);
        Assert.Equal(error, result.Error);
    }

    private GetClassroomChatHistoryQueryHandler HistoryHandler() =>
        new(fixture.Service.Object, blocks.Object, messages.Object);
}
