using EducationPlatform.Application.Recordings.Interfaces;
using EducationPlatform.Application.Recordings.Models;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPlatform.Infrastructure.Persistence.Repositories;

public sealed class SessionRecordingRepository(EducationPlatformDbContext dbContext) : ISessionRecordingRepository
{
    public async Task AddAsync(SessionRecording recording, CancellationToken cancellationToken = default)
    {
        await dbContext.SessionRecordings.AddAsync(recording, cancellationToken);
    }

    public Task<SessionRecording?> GetByIdAsync(Guid recordingId, CancellationToken cancellationToken = default) =>
        dbContext.SessionRecordings.SingleOrDefaultAsync(recording => recording.Id == recordingId, cancellationToken);

    public Task<SessionRecording?> GetByEgressIdAsync(string egressId, CancellationToken cancellationToken = default) =>
        dbContext.SessionRecordings.SingleOrDefaultAsync(recording => recording.EgressId == egressId, cancellationToken);

    public Task<SessionRecording?> GetBySessionIdAsync(Guid sessionId, CancellationToken cancellationToken = default) =>
        dbContext.SessionRecordings
            .Where(recording => recording.CourseSessionId == sessionId && recording.Status != RecordingStatus.Deleted)
            .OrderByDescending(recording => recording.StartedAt)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<RecordingContext?> GetContextAsync(Guid recordingId, CancellationToken cancellationToken = default)
    {
        var row = await (
                from recording in dbContext.SessionRecordings.AsNoTracking()
                join session in dbContext.CourseSessions.AsNoTracking()
                    on recording.CourseSessionId equals session.Id
                where recording.Id == recordingId
                select new { recording, session.CourseId, session.Title })
            .SingleOrDefaultAsync(cancellationToken);

        return row is null
            ? null
            : new RecordingContext(row.recording, row.CourseId, row.recording.CourseSessionId, row.Title);
    }

    public async Task<IReadOnlyList<RecordingListItem>> ListByCourseAsync(
        Guid courseId,
        CancellationToken cancellationToken = default) =>
        await (
                from recording in dbContext.SessionRecordings.AsNoTracking()
                join session in dbContext.CourseSessions.AsNoTracking()
                    on recording.CourseSessionId equals session.Id
                where session.CourseId == courseId && recording.Status != RecordingStatus.Deleted
                orderby recording.StartedAt descending, recording.Id
                select new RecordingListItem(
                    recording.Id,
                    session.Id,
                    session.Title,
                    recording.Status,
                    recording.StartedAt,
                    recording.EndedAt,
                    recording.DurationSeconds))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<SessionRecording>> GetOpenAsync(
        int limit,
        CancellationToken cancellationToken = default) =>
        await dbContext.SessionRecordings
            .Where(recording =>
                recording.Status == RecordingStatus.Recording || recording.Status == RecordingStatus.Processing)
            .OrderBy(recording => recording.StartedAt)
            .Take(limit)
            .ToListAsync(cancellationToken);

    public Task<RecordingSessionInfo?> GetSessionInfoAsync(
        Guid sessionId,
        CancellationToken cancellationToken = default) =>
        (
            from session in dbContext.CourseSessions.AsNoTracking()
            where session.Id == sessionId
            select new RecordingSessionInfo(
                session.Id,
                session.CourseId,
                session.Status,
                dbContext.LiveClassrooms
                    .Where(classroom => classroom.CourseSessionId == session.Id)
                    .Select(classroom => (Guid?)classroom.Id)
                    .FirstOrDefault()))
        .SingleOrDefaultAsync(cancellationToken);

    public Task<bool> IsRecordingAsync(Guid sessionId, CancellationToken cancellationToken = default) =>
        dbContext.SessionRecordings.AnyAsync(
            recording => recording.CourseSessionId == sessionId && recording.Status == RecordingStatus.Recording,
            cancellationToken);
}
