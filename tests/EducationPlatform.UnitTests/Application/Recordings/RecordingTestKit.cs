using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Common.Storage;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.Enrollments.Interfaces;
using EducationPlatform.Application.LiveClassrooms.Interfaces;
using EducationPlatform.Application.Notifications.Interfaces;
using EducationPlatform.Application.Recordings.Interfaces;
using EducationPlatform.Application.Recordings.Models;
using EducationPlatform.Application.Recordings.Services;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace EducationPlatform.UnitTests.Application.Recordings;

/// <summary>Shared arrangements for the spec 013 recording tests.</summary>
internal sealed class RecordingTestKit
{
    public static readonly DateTimeOffset Now = new(2026, 12, 6, 10, 0, 0, TimeSpan.Zero);

    public RecordingTestKit()
    {
        Course = Course.Create("Algebra", null, TeacherId, Now.AddDays(-10));
        SessionId = Guid.NewGuid();
        ClassroomId = Guid.NewGuid();
        Time.Setup(provider => provider.GetUtcNow()).Returns(() => CurrentTime);
        Courses.Setup(repository => repository.GetByIdAsync(Course.Id, It.IsAny<CancellationToken>())).ReturnsAsync(Course);
        Enrollments
            .Setup(repository => repository.GetActiveStudentIdsAsync(Course.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync([StudentId]);
        SetSession(CourseSessionStatus.Live);
    }

    public DateTimeOffset CurrentTime { get; set; } = Now;

    public Guid TeacherId { get; } = Guid.NewGuid();

    public Guid StudentId { get; } = Guid.NewGuid();

    public Course Course { get; }

    public Guid SessionId { get; }

    public Guid ClassroomId { get; }

    public Mock<ISessionRecordingRepository> Recordings { get; } = new();

    public Mock<ISessionRecorder> Recorder { get; } = new();

    public Mock<ICourseRepository> Courses { get; } = new();

    public Mock<IEnrollmentRepository> Enrollments { get; } = new();

    public Mock<INotificationPublisher> Publisher { get; } = new();

    public Mock<IFileStorage> Storage { get; } = new();

    public Mock<IClassroomNotifier> ClassroomNotifier { get; } = new();

    public Mock<IUnitOfWork> UnitOfWork { get; } = new();

    public Mock<TimeProvider> Time { get; } = new();

    public void SetSession(CourseSessionStatus status, bool withClassroom = true) =>
        Recordings
            .Setup(repository => repository.GetSessionInfoAsync(SessionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RecordingSessionInfo(SessionId, Course.Id, status, withClassroom ? ClassroomId : null));

    public SessionRecording NewRecording(string egressId = "EG_1", DateTimeOffset? startedAt = null)
    {
        var id = Guid.NewGuid();
        var recording = SessionRecording.Start(
            SessionId,
            id,
            StorageKeys.RecordingPrefix(Course.Id, SessionId, id),
            egressId,
            startedAt ?? Now.AddMinutes(-60));
        Recordings
            .Setup(repository => repository.GetContextAsync(recording.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RecordingContext(recording, Course.Id, SessionId, "Lesson 1"));
        return recording;
    }

    public void PlaylistReturns(string content) =>
        Storage
            .Setup(storage => storage.OpenReadAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => new MemoryStream(System.Text.Encoding.UTF8.GetBytes(content)));

    public EgressResultApplier CreateApplier() =>
        new(
            Recordings.Object,
            Courses.Object,
            Enrollments.Object,
            Publisher.Object,
            Storage.Object,
            ClassroomNotifier.Object,
            Time.Object,
            NullLogger<EgressResultApplier>.Instance);

    public static LiveKitEgressEvent Ended(
        EgressState status,
        string egressId = "EG_1",
        string? playlist = "playlist.m3u8",
        long segments = 10,
        long durationNs = 3_600_400_000_000,
        DateTimeOffset? startedAt = null,
        DateTimeOffset? endedAt = null,
        string? error = null) =>
        new(
            EgressKind.Ended,
            egressId,
            status,
            startedAt,
            endedAt ?? Now.AddMinutes(-1),
            playlist,
            durationNs,
            1_000_000,
            segments,
            error);
}
