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

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.ApplyConfigurationsFromAssembly(
            typeof(EducationPlatformDbContext).Assembly);
    }

    /// <inheritdoc />
    public void DiscardChanges() => ChangeTracker.Clear();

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

