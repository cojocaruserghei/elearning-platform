using EducationPlatform.Application.Common.Exceptions;
using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Common.Jobs;
using EducationPlatform.Application.Recordings.Jobs.DeleteRecordingFiles;
using EducationPlatform.Application.Recordings.UseCases.Commands.DeleteRecording;
using EducationPlatform.Domain.Enums;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace EducationPlatform.UnitTests.Application.Recordings;

/// <summary>Spec 013 US3 (research R12): an Admin deletes a Ready or Failed recording.</summary>
public sealed class DeleteRecordingCommandHandlerTests
{
    private readonly RecordingTestKit kit = new();
    private readonly Mock<IJobScheduler> jobScheduler = new();
    private readonly Mock<ICurrentUser> currentUser = new();

    public DeleteRecordingCommandHandlerTests() =>
        currentUser.Setup(user => user.UserId).Returns(Guid.NewGuid());

    [Fact]
    public async Task Ready_IsDeletedAndItsFilesAreQueued()
    {
        var recording = Arrange();
        recording.Complete(recording.StorageKeyPrefix + "playlist.m3u8", 3600, 1_000_000, RecordingTestKit.Now);

        var result = await CreateHandler().Handle(new DeleteRecordingCommand(recording.Id), CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.Equal(RecordingStatus.Deleted, recording.Status);
        Assert.Equal(RecordingTestKit.Now, recording.DeletedAt);
        jobScheduler.Verify(
            scheduler => scheduler.Enqueue(new DeleteRecordingFilesJob(recording.StorageKeyPrefix)),
            Times.Once);
        kit.UnitOfWork.Verify(unit => unit.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Failed_IsDeleted()
    {
        var recording = Arrange();
        recording.Fail("egress failed", RecordingTestKit.Now);

        var result = await CreateHandler().Handle(new DeleteRecordingCommand(recording.Id), CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.Equal(RecordingStatus.Deleted, recording.Status);
    }

    [Fact]
    public async Task Recording_ReturnsInProgressAndChangesNothing()
    {
        var recording = Arrange();

        var result = await CreateHandler().Handle(new DeleteRecordingCommand(recording.Id), CancellationToken.None);

        Assert.Equal(DeleteRecordingError.RecordingInProgress, result.Error);
        Assert.Equal(RecordingStatus.Recording, recording.Status);
        AssertNothingQueuedOrSaved();
    }

    [Fact]
    public async Task Processing_ReturnsInProgress()
    {
        var recording = Arrange();
        recording.MarkProcessing();

        var result = await CreateHandler().Handle(new DeleteRecordingCommand(recording.Id), CancellationToken.None);

        Assert.Equal(DeleteRecordingError.RecordingInProgress, result.Error);
        AssertNothingQueuedOrSaved();
    }

    [Fact]
    public async Task Missing_ReturnsNotFound()
    {
        var result = await CreateHandler().Handle(new DeleteRecordingCommand(Guid.NewGuid()), CancellationToken.None);

        Assert.Equal(DeleteRecordingError.NotFound, result.Error);
        AssertNothingQueuedOrSaved();
    }

    [Fact]
    public async Task AlreadyDeleted_ReturnsNotFound()
    {
        var recording = Arrange();
        recording.Fail(null, RecordingTestKit.Now);
        recording.Delete(RecordingTestKit.Now);

        var result = await CreateHandler().Handle(new DeleteRecordingCommand(recording.Id), CancellationToken.None);

        Assert.Equal(DeleteRecordingError.NotFound, result.Error);
        AssertNothingQueuedOrSaved();
    }

    [Fact]
    public async Task ConcurrentChange_IsReported()
    {
        var recording = Arrange();
        recording.Fail(null, RecordingTestKit.Now);
        kit.UnitOfWork
            .Setup(unit => unit.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ConcurrencyConflictException(new InvalidOperationException()));

        var result = await CreateHandler().Handle(new DeleteRecordingCommand(recording.Id), CancellationToken.None);

        Assert.Equal(DeleteRecordingError.ConcurrentChange, result.Error);
    }

    private EducationPlatform.Domain.Entities.SessionRecording Arrange()
    {
        var recording = kit.NewRecording();
        kit.Recordings
            .Setup(repository => repository.GetByIdAsync(recording.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(recording);
        return recording;
    }

    private void AssertNothingQueuedOrSaved()
    {
        jobScheduler.Verify(scheduler => scheduler.Enqueue(It.IsAny<IJob>()), Times.Never);
        kit.UnitOfWork.Verify(unit => unit.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    private DeleteRecordingCommandHandler CreateHandler() =>
        new(
            kit.Recordings.Object,
            jobScheduler.Object,
            kit.UnitOfWork.Object,
            currentUser.Object,
            kit.Time.Object,
            NullLogger<DeleteRecordingCommandHandler>.Instance);
}
