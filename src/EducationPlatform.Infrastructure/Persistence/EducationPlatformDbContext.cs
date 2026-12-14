using EducationPlatform.Application.Common.Exceptions;
using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Enrollments.Exceptions;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Infrastructure.Email;
using EducationPlatform.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace EducationPlatform.Infrastructure.Persistence;

public sealed class EducationPlatformDbContext(
    DbContextOptions<EducationPlatformDbContext> options)
    : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>(options), IUnitOfWork
{

    public DbSet<Course> Courses => Set<Course>();
    public DbSet<Enrollment> Enrollments => Set<Enrollment>();
    public DbSet<CourseSession> CourseSessions => Set<CourseSession>();
    public DbSet<LiveClassroom> LiveClassrooms => Set<LiveClassroom>();
    public DbSet<ClassroomMessage> ClassroomMessages => Set<ClassroomMessage>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<OutgoingEmail> OutgoingEmails => Set<OutgoingEmail>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<NotificationPreferences> NotificationPreferences => Set<NotificationPreferences>();
    public DbSet<CourseInvitation> CourseInvitations => Set<CourseInvitation>();
    public DbSet<CourseMaterial> CourseMaterials => Set<CourseMaterial>();
    public DbSet<CourseFaqItem> CourseFaqItems => Set<CourseFaqItem>();
    public DbSet<CourseTeacherChange> CourseTeacherChanges => Set<CourseTeacherChange>();
    public DbSet<CourseQuestion> CourseQuestions => Set<CourseQuestion>();
    public DbSet<CourseQuestionMessage> CourseQuestionMessages => Set<CourseQuestionMessage>();
    public DbSet<SessionRecording> SessionRecordings => Set<SessionRecording>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // 020 research R1: search ignores accents through unaccent(); it ships with PostgreSQL's contrib modules.
        builder.HasPostgresExtension("unaccent");

        builder.ApplyConfigurationsFromAssembly(
            typeof(EducationPlatformDbContext).Assembly);
    }

    /// <inheritdoc />
    public void DiscardChanges() => ChangeTracker.Clear();

    /// <inheritdoc />
    public Task<T> ExecuteInTransactionAsync<T>(
        Func<CancellationToken, Task<T>> work,
        CancellationToken cancellationToken = default)
    {
        // Through the execution strategy, so a retrying strategy would rerun the whole unit (012 research R5).
        var strategy = Database.CreateExecutionStrategy();

        return strategy.ExecuteAsync(
            work,
            async (_, state, ct) =>
            {
                await using var transaction = await Database.BeginTransactionAsync(ct);
                T result;
                try
                {
                    result = await state(ct);
                }
                catch
                {
                    // An explicit rollback, so the jobs scheduled inside are discarded (015 interceptor).
                    await transaction.RollbackAsync(CancellationToken.None);
                    throw;
                }

                await transaction.CommitAsync(ct);
                return result;
            },
            verifySucceeded: null,
            cancellationToken);
    }

    public override async Task<int> SaveChangesAsync(
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await base.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException exception)
        {
            throw new ConcurrencyConflictException(exception);
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is
                      PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } postgresException)
        {
            var constraintName = postgresException.ConstraintName ?? string.Empty;

            if (constraintName == "IX_Enrollments_CourseId_StudentId")
            {
                throw new DuplicateEnrollmentException(exception);
            }

            throw new UniqueConstraintViolationException(
                constraintName,
                exception);
        }
    }
}

