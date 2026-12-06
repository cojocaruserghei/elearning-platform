using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.LiveClassrooms.Access;
using EducationPlatform.Application.LiveClassrooms.DTO;
using EducationPlatform.Application.LiveClassrooms.Interfaces;
using EducationPlatform.Application.LiveClassrooms.UseCases.Commands.WatchLiveClassroom;
using Microsoft.Extensions.Logging;
using Moq;

namespace EducationPlatform.UnitTests.Application.LiveClassrooms;

// 016 US3, contracts/classroom-watch-api.md.
public sealed class WatchLiveClassroomCommandHandlerTests
{
    private readonly ClassroomAccessFixture fixture = new();
    private readonly Mock<ICurrentUser> currentUser = new();
    private readonly Mock<IUserProfileRepository> userProfiles = new();
    private readonly Mock<IClassroomConnectionTokenProvider> tokens = new();
    private readonly RecordingLogger logger = new();
    private readonly Guid adminId = Guid.NewGuid();
    private readonly ClassroomConnectionToken token = new("wss://livekit.test", "observer-jwt", ClassroomAccessFixture.Now.AddHours(1));

    public WatchLiveClassroomCommandHandlerTests()
    {
        currentUser.SetupGet(user => user.IsAuthenticated).Returns(true);
        currentUser.SetupGet(user => user.UserId).Returns(adminId);
        currentUser.Setup(user => user.IsInRole("Admin")).Returns(true);
        fixture.Service
            .Setup(service => service.CheckAsync(fixture.Classroom.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ClassroomAccessResult.Success(new ClassroomAccess(
                fixture.Classroom, fixture.Session, fixture.Course, adminId, IsModerator: true)));
        userProfiles
            .Setup(repository => repository.GetDisplayNameAsync(adminId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(" Ada Admin ");
        tokens
            .Setup(provider => provider.GenerateObserverAsync(
                It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(token);
    }

    [Fact]
    public async Task Handle_Admin_GetsAnObserverPassWithTheSessionDetails()
    {
        var result = await HandleAsync();

        Assert.True(result.Succeeded);
        var watch = result.Watch!;
        Assert.Same(token, watch.Connection);
        Assert.Equal(fixture.Classroom.Id, watch.ClassroomId);
        Assert.Equal(fixture.Course.Id, watch.CourseId);
        Assert.Equal(fixture.Session.Id, watch.SessionId);
        Assert.Equal("Algebra", watch.CourseTitle);
        Assert.Equal("Lesson 1", watch.SessionTitle);
        Assert.Equal(fixture.Classroom.CreatedAt, watch.StartedAt);
        tokens.Verify(provider => provider.GenerateObserverAsync(
            fixture.Classroom.Id, adminId, "Ada Admin", It.IsAny<CancellationToken>()));
        tokens.Verify(provider => provider.GenerateAsync(
            It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<bool>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Theory]
    [InlineData("Teacher")]
    [InlineData("Student")]
    public async Task Handle_NotAdmin_IsForbiddenWithoutAPass(string role)
    {
        currentUser.Setup(user => user.IsInRole(It.IsAny<string>())).Returns(false);
        currentUser.Setup(user => user.IsInRole(role)).Returns(true);

        var result = await HandleAsync();

        Assert.Equal(WatchLiveClassroomError.Forbidden, result.Error);
        fixture.Service.Verify(service => service.CheckAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
        VerifyNoPass();
    }

    [Fact]
    public async Task Handle_UnknownClassroom_IsNotFound()
    {
        fixture.Refuse(ClassroomAccessError.NotFound);

        var result = await HandleAsync();

        Assert.Equal(WatchLiveClassroomError.NotFound, result.Error);
        VerifyNoPass();
    }

    [Fact]
    public async Task Handle_ClosedClassroom_IsClassroomClosed()
    {
        fixture.Classroom.Close(ClassroomAccessFixture.Now.AddHours(1));

        var result = await HandleAsync();

        Assert.Equal(WatchLiveClassroomError.ClassroomClosed, result.Error);
        VerifyNoPass();
    }

    [Fact]
    public async Task Handle_LogsOnlyTheUserAndClassroomIds()
    {
        // 016 research R13: never the pass, the server address or the titles.
        await HandleAsync();

        var entry = Assert.Single(logger.Entries);
        Assert.Equal($"Admin {adminId} started watching classroom {fixture.Classroom.Id}", entry.Message);
        Assert.Equal(
            ["{OriginalFormat}", "ClassroomId", "UserId"],
            entry.State.Select(pair => pair.Key).Order());
        Assert.DoesNotContain("observer-jwt", entry.Message);
        Assert.DoesNotContain("livekit.test", entry.Message);
    }

    private Task<WatchLiveClassroomResult> HandleAsync() =>
        new WatchLiveClassroomCommandHandler(
                currentUser.Object,
                fixture.Service.Object,
                userProfiles.Object,
                tokens.Object,
                logger)
            .Handle(new WatchLiveClassroomCommand(fixture.Classroom.Id), CancellationToken.None);

    private void VerifyNoPass() =>
        tokens.Verify(provider => provider.GenerateObserverAsync(
            It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);

    private sealed record LogEntry(string Message, IReadOnlyList<KeyValuePair<string, object?>> State);

    private sealed class RecordingLogger : ILogger<WatchLiveClassroomCommandHandler>
    {
        public List<LogEntry> Entries { get; } = [];

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter) =>
            Entries.Add(new LogEntry(
                formatter(state, exception),
                state as IReadOnlyList<KeyValuePair<string, object?>> ?? []));
    }
}
