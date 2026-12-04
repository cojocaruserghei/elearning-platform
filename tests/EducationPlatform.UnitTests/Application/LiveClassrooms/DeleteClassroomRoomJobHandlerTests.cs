using EducationPlatform.Application.LiveClassrooms.Interfaces;
using EducationPlatform.Application.LiveClassrooms.Jobs.DeleteClassroomRoom;
using Moq;

namespace EducationPlatform.UnitTests.Application.LiveClassrooms;

public sealed class DeleteClassroomRoomJobHandlerTests
{
    [Fact]
    public async Task HandleAsync_DeletesRoomThenClearsPresence()
    {
        var classroomId = Guid.NewGuid();
        var calls = new List<string>();
        var liveKit = new Mock<ILiveKitRoomService>();
        liveKit
            .Setup(service => service.DeleteRoomAsync(classroomId, It.IsAny<CancellationToken>()))
            .Callback(() => calls.Add("room"))
            .Returns(Task.CompletedTask);
        var presence = new Mock<IClassroomPresenceStore>();
        presence
            .Setup(store => store.ClearAsync(classroomId, It.IsAny<CancellationToken>()))
            .Callback(() => calls.Add("presence"))
            .Returns(Task.CompletedTask);
        var handler = new DeleteClassroomRoomJobHandler(liveKit.Object, presence.Object);

        await handler.HandleAsync(new DeleteClassroomRoomJob(classroomId), CancellationToken.None);

        Assert.Equal(["room", "presence"], calls);
    }

    [Fact]
    public async Task HandleAsync_RunTwice_SucceedsBothTimes()
    {
        var handler = new DeleteClassroomRoomJobHandler(
            new Mock<ILiveKitRoomService>().Object,
            new Mock<IClassroomPresenceStore>().Object);
        var job = new DeleteClassroomRoomJob(Guid.NewGuid());

        await handler.HandleAsync(job, CancellationToken.None);
        var exception = await Record.ExceptionAsync(() => handler.HandleAsync(job, CancellationToken.None));

        Assert.Null(exception);
    }

    [Fact]
    public async Task HandleAsync_LiveKitFails_RethrowsSoTheJobIsRetried()
    {
        var liveKit = new Mock<ILiveKitRoomService>();
        liveKit
            .Setup(service => service.DeleteRoomAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("LiveKit unavailable"));
        var presence = new Mock<IClassroomPresenceStore>();
        var handler = new DeleteClassroomRoomJobHandler(liveKit.Object, presence.Object);

        await Assert.ThrowsAsync<HttpRequestException>(
            () => handler.HandleAsync(new DeleteClassroomRoomJob(Guid.NewGuid()), CancellationToken.None));

        presence.Verify(
            store => store.ClearAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task HandleAsync_PassesCancellationTokenToBothServices()
    {
        using var cancellation = new CancellationTokenSource();
        var liveKit = new Mock<ILiveKitRoomService>();
        var presence = new Mock<IClassroomPresenceStore>();
        var handler = new DeleteClassroomRoomJobHandler(liveKit.Object, presence.Object);
        var classroomId = Guid.NewGuid();

        await handler.HandleAsync(new DeleteClassroomRoomJob(classroomId), cancellation.Token);

        liveKit.Verify(service => service.DeleteRoomAsync(classroomId, cancellation.Token), Times.Once);
        presence.Verify(store => store.ClearAsync(classroomId, cancellation.Token), Times.Once);
    }
}
