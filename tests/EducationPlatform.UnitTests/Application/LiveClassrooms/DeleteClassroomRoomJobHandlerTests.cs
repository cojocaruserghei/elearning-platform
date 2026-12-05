using EducationPlatform.Application.LiveClassrooms.Interfaces;
using EducationPlatform.Application.LiveClassrooms.Jobs.DeleteClassroomRoom;
using Moq;

namespace EducationPlatform.UnitTests.Application.LiveClassrooms;

public sealed class DeleteClassroomRoomJobHandlerTests
{
    private readonly Mock<ILiveKitRoomService> liveKit = new();
    private readonly Mock<IClassroomPresenceStore> presence = new();
    private readonly Mock<IClassroomHandRaiseStore> hands = new();
    private readonly Mock<IClassroomBlockStore> blocks = new();
    private readonly Mock<IClassroomMediaGrantStore> mediaGrants = new();

    [Fact]
    public async Task HandleAsync_DeletesTheRoomThenSweepsEveryClassroomStore()
    {
        // 004 Gap 6: nothing of a closed classroom stays in Redis.
        var classroomId = Guid.NewGuid();
        var calls = new List<string>();
        liveKit.Setup(s => s.DeleteRoomAsync(classroomId, It.IsAny<CancellationToken>())).Callback(() => calls.Add("room")).Returns(Task.CompletedTask);
        presence.Setup(s => s.ClearAsync(classroomId, It.IsAny<CancellationToken>())).Callback(() => calls.Add("presence")).Returns(Task.CompletedTask);
        hands.Setup(s => s.ClearAsync(classroomId, It.IsAny<CancellationToken>())).Callback(() => calls.Add("hands")).Returns(Task.CompletedTask);
        blocks.Setup(s => s.ClearAsync(classroomId, It.IsAny<CancellationToken>())).Callback(() => calls.Add("blocks")).Returns(Task.CompletedTask);
        mediaGrants.Setup(s => s.ClearAsync(classroomId, It.IsAny<CancellationToken>())).Callback(() => calls.Add("media")).Returns(Task.CompletedTask);

        await CreateHandler().HandleAsync(new DeleteClassroomRoomJob(classroomId), CancellationToken.None);

        Assert.Equal(["room", "presence", "hands", "blocks", "media"], calls);
    }

    [Fact]
    public async Task HandleAsync_RunTwice_SucceedsBothTimes()
    {
        var handler = CreateHandler();
        var job = new DeleteClassroomRoomJob(Guid.NewGuid());

        await handler.HandleAsync(job, CancellationToken.None);
        var exception = await Record.ExceptionAsync(() => handler.HandleAsync(job, CancellationToken.None));

        Assert.Null(exception);
    }

    [Fact]
    public async Task HandleAsync_LiveKitFails_RethrowsSoTheJobIsRetried()
    {
        liveKit
            .Setup(service => service.DeleteRoomAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("LiveKit unavailable"));

        await Assert.ThrowsAsync<HttpRequestException>(
            () => CreateHandler().HandleAsync(new DeleteClassroomRoomJob(Guid.NewGuid()), CancellationToken.None));

        presence.Verify(store => store.ClearAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task HandleAsync_PassesTheCancellationTokenToEveryService()
    {
        using var cancellation = new CancellationTokenSource();
        var classroomId = Guid.NewGuid();

        await CreateHandler().HandleAsync(new DeleteClassroomRoomJob(classroomId), cancellation.Token);

        liveKit.Verify(service => service.DeleteRoomAsync(classroomId, cancellation.Token), Times.Once);
        presence.Verify(store => store.ClearAsync(classroomId, cancellation.Token), Times.Once);
        hands.Verify(store => store.ClearAsync(classroomId, cancellation.Token), Times.Once);
        blocks.Verify(store => store.ClearAsync(classroomId, cancellation.Token), Times.Once);
        mediaGrants.Verify(store => store.ClearAsync(classroomId, cancellation.Token), Times.Once);
    }

    private DeleteClassroomRoomJobHandler CreateHandler() =>
        new(liveKit.Object, presence.Object, hands.Object, blocks.Object, mediaGrants.Object);
}
