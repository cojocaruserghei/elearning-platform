using EducationPlatform.Application.Enrollments.DTO;
using EducationPlatform.Application.Enrollments.Interfaces;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPlatform.Infrastructure.Persistence.Repositories;

public sealed class EnrollmentRepository(
    EducationPlatformDbContext dbContext)
    : IEnrollmentRepository
{
    public Task<Enrollment?> GetByCourseAndStudentAsync(
        Guid courseId,
        Guid studentId,
        CancellationToken cancellationToken = default)
    {
        return dbContext.Enrollments
            .SingleOrDefaultAsync(
                enrollment =>
                    enrollment.CourseId == courseId &&
                    enrollment.StudentId == studentId,
                cancellationToken);
    }

    public async Task<(IReadOnlyList<EnrollmentWithCourse> Items, int TotalCount)>
        GetByStudentAsync(
            Guid studentId,
            int pageNumber,
            int pageSize,
            CancellationToken cancellationToken = default)
    {
        var query = dbContext.Enrollments
            .AsNoTracking()
            .Where(enrollment => enrollment.StudentId == studentId);

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(enrollment => enrollment.EnrolledAt)
            .ThenBy(enrollment => enrollment.Id)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(enrollment => new EnrollmentWithCourse(
                enrollment,
                enrollment.Course.Title,
                enrollment.Course.Description,
                enrollment.Course.Status))
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<(IReadOnlyList<CourseRosterEntry> Items, int TotalCount)>
        GetRosterAsync(
            Guid courseId,
            int pageNumber,
            int pageSize,
            CancellationToken cancellationToken = default)
    {
        var query =
            from enrollment in dbContext.Enrollments.AsNoTracking()
            join student in dbContext.Users.AsNoTracking()
                on enrollment.StudentId equals student.Id
            where enrollment.CourseId == courseId
            select new { enrollment, student };

        var totalCount = await query.CountAsync(cancellationToken);

        // Active first, then by name; the ID keeps paging stable when names repeat.
        var items = await query
            .OrderBy(row => row.enrollment.Status)
            .ThenBy(row => row.student.DisplayName)
            .ThenBy(row => row.enrollment.Id)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(row => new CourseRosterEntry(
                row.enrollment.StudentId,
                row.student.DisplayName,
                row.student.Email,
                row.enrollment.Status,
                row.enrollment.EnrolledAt,
                row.enrollment.WithdrawnAt,
                row.enrollment.RemovedBy != null,
                row.student.AvatarKey))
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<(IReadOnlyList<TeacherStudent> Items, int TotalCount, IReadOnlyList<TeacherCourseOption> CourseOptions)>
        GetTeacherStudentsPageAsync(
            Guid teacherId,
            TeacherStudentFilter filter,
            CancellationToken cancellationToken = default)
    {
        // 018 research R4-R6. Step 1 pages over students, not enrollments, so each student appears once.
        var teacherEnrollments = dbContext.Enrollments
            .AsNoTracking()
            .Where(enrollment => enrollment.Course.TeacherId == teacherId);

        // A course the teacher doesn't own matches nothing, so the list is empty rather than an error.
        var matchingEnrollments = filter.CourseId is { } courseId
            ? teacherEnrollments.Where(enrollment => enrollment.CourseId == courseId)
            : teacherEnrollments;

        var students = dbContext.Users
            .AsNoTracking()
            .Where(user => matchingEnrollments.Any(enrollment => enrollment.StudentId == user.Id));

        if (filter.Search is { Length: > 0 } search)
        {
            var pattern = "%" + LikePatterns.Escape(search) + "%";

            students = filter.SearchEmail
                ? students.Where(user =>
                    EF.Functions.ILike(user.DisplayName, pattern, LikePatterns.EscapeCharacter) ||
                    (user.Email != null &&
                     EF.Functions.ILike(user.Email, pattern, LikePatterns.EscapeCharacter)))
                : students.Where(user =>
                    EF.Functions.ILike(user.DisplayName, pattern, LikePatterns.EscapeCharacter));
        }

        students = filter.Status switch
        {
            TeacherStudentStatusFilter.Enrolled => students.Where(user =>
                matchingEnrollments.Any(enrollment =>
                    enrollment.StudentId == user.Id &&
                    enrollment.Status == EnrollmentStatus.Active)),
            TeacherStudentStatusFilter.Left => students.Where(user =>
                !matchingEnrollments.Any(enrollment =>
                    enrollment.StudentId == user.Id &&
                    enrollment.Status == EnrollmentStatus.Active)),
            _ => students
        };

        var totalCount = await students.CountAsync(cancellationToken);

        var page = await students
            .OrderBy(user => user.DisplayName)
            .ThenBy(user => user.Id)
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .Select(user => new
            {
                user.Id,
                user.DisplayName,
                user.Email,
                user.AvatarKey,
                user.IsActive
            })
            .ToListAsync(cancellationToken);

        var courseOptions = await dbContext.Courses
            .AsNoTracking()
            .Where(course =>
                course.TeacherId == teacherId &&
                dbContext.Enrollments.Any(enrollment => enrollment.CourseId == course.Id))
            .OrderBy(course => course.Title)
            .ThenBy(course => course.Id)
            .Select(course => new TeacherCourseOption(course.Id, course.Title, course.Status))
            .ToListAsync(cancellationToken);

        if (page.Count == 0)
        {
            return ([], totalCount, courseOptions);
        }

        // Step 2: every enrollment of these students in the teacher's courses, whatever the filters.
        var studentIds = page.Select(student => student.Id).ToList();

        var enrollments = await teacherEnrollments
            .Where(enrollment => studentIds.Contains(enrollment.StudentId))
            .OrderBy(enrollment => enrollment.Course.Title)
            .ThenBy(enrollment => enrollment.CourseId)
            .Select(enrollment => new
            {
                enrollment.StudentId,
                Course = new TeacherStudentCourse(
                    enrollment.CourseId,
                    enrollment.Course.Title,
                    enrollment.Course.Status,
                    enrollment.Status,
                    enrollment.EnrolledAt,
                    enrollment.WithdrawnAt,
                    enrollment.RemovedBy != null)
            })
            .ToListAsync(cancellationToken);

        var coursesByStudent = enrollments
            .GroupBy(row => row.StudentId)
            .ToDictionary(
                group => group.Key,
                group => (IReadOnlyList<TeacherStudentCourse>)group.Select(row => row.Course).ToList());

        var items = page
            .Select(student =>
            {
                var courses = coursesByStudent[student.Id];

                return new TeacherStudent(
                    student.Id,
                    student.DisplayName,
                    student.Email,
                    student.AvatarKey,
                    student.IsActive,
                    courses.Min(course => course.EnrolledAt),
                    courses);
            })
            .ToList();

        return (items, totalCount, courseOptions);
    }

    public async Task<IReadOnlyList<Guid>> GetActiveStudentIdsAsync(
        Guid courseId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.Enrollments
            .AsNoTracking()
            .Where(enrollment =>
                enrollment.CourseId == courseId &&
                enrollment.Status == EnrollmentStatus.Active)
            .Select(enrollment => enrollment.StudentId)
            .ToListAsync(cancellationToken);
    }

    public Task<bool> IsStudentLinkedToTeacherAsync(
        Guid studentId,
        Guid teacherId,
        CancellationToken cancellationToken = default)
    {
        return dbContext.Enrollments
            .AnyAsync(
                enrollment =>
                    enrollment.StudentId == studentId &&
                    enrollment.Course.TeacherId == teacherId,
                cancellationToken);
    }

    public async Task AddAsync(
        Enrollment enrollment,
        CancellationToken cancellationToken = default)
    {
        await dbContext.Enrollments.AddAsync(
            enrollment,
            cancellationToken);
    }
}
