using EducationPlatform.Application.LiveClassrooms.Interfaces;
using EducationPlatform.Application.LiveClassrooms.Services;
using EducationPlatform.Domain.Entities;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace EducationPlatform.UnitTests.Application.LiveClassrooms;

/// <summary>017 research R6: a withdrawn or removed student leaves every Open classroom of the course.</summary>
public sealed class CourseClassroomEvictorTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 6, 10, 0, 0, TimeSpan.Zero);

    private readonly Guid courseId = Guid.NewGuid();
    private readonly Guid studentId = Guid.NewGuid();
    private readonly Mock<ILiveClassroomRepository> classrooms = new();
    private readonly Mock<IClassroomEvictionChannel> evictionChannel = new();
    private readonly Mock<ILiveKitRoomService> roomService = new();

    [Fact]
    public async Task EvictStudent_OpenClassrooms_EvictsFromTheHubAndTheRoomOfEach()
    {
        // Arrange
        var first = LiveClassroom.Create(Guid.NewGuid(), Now);
        var second = LiveClassroom.Create(Guid.NewGuid(), Now);
        ArrangeOpen(first, second);

        // Act
        await CreateEvictor().EvictStudentAsync(courseId, studentId);

        // Assert
        foreach (var classroom in new[] { first, second })
        {
            evictionChannel.Verify(x => x.PublishAsync(classroom.Id, studentId, It.IsAny<CancellationToken>()), Times.Once);
            roomService.Verify(x => x.RemoveParticipantAsync(classroom.Id, studentId, It.IsAny<CancellationToken>()), Times.Once);
        }
    }

    [Fact]
    public async Task EvictStudent_NoOpenClassroom_DoesNothing()
    {
        // Arrange
        ArrangeOpen();

        // Act
        await CreateEvictor().EvictStudentAsync(courseId, studentId);

        // Assert
        evictionChannel.VerifyNoOtherCalls();
        roomService.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task EvictStudent_OneClassroomFails_StillEvictsFromTheOthersAndDoesNotThrow()
    {
        // Arrange: the student wasn't in the first room and the service is down for it.
        var failing = LiveClassroom.Create(Guid.NewGuid(), Now);
        var working = LiveClassroom.Create(Guid.NewGuid(), Now);
        ArrangeOpen(failing, working);
        roomService
            .Setup(x => x.RemoveParticipantAsync(failing.Id, studentId, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("LiveKit unavailable"));

        // Act
        var exception = await Record.ExceptionAsync(() => CreateEvictor().EvictStudentAsync(courseId, studentId));

        // Assert
        Assert.Null(exception);
        roomService.Verify(x => x.RemoveParticipantAsync(working.Id, studentId, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task EvictStudent_Cancelled_Throws()
    {
        // Arrange
        var classroom = LiveClassroom.Create(Guid.NewGuid(), Now);
        ArrangeOpen(classroom);
        evictionChannel
            .Setup(x => x.PublishAsync(classroom.Id, studentId, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new OperationCanceledException());

        // Act + Assert
        await Assert.ThrowsAsync<OperationCanceledException>(() => CreateEvictor().EvictStudentAsync(courseId, studentId));
    }

    private void ArrangeOpen(params LiveClassroom[] open) =>
        classrooms
            .Setup(x => x.GetOpenByCourseIdAsync(courseId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(open);

    private CourseClassroomEvictor CreateEvictor() =>
        new(classrooms.Object, evictionChannel.Object, roomService.Object, NullLogger<CourseClassroomEvictor>.Instance);
}
