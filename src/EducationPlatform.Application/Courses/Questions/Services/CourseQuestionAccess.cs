using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.Enrollments.Interfaces;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;

namespace EducationPlatform.Application.Courses.Questions.Services;

public enum CourseQuestionRole
{
    /// <summary>May not see any question of the course, nor learn that one exists (404).</summary>
    None,

    /// <summary>Sees only the questions they asked.</summary>
    Student,

    /// <summary>Owns the course now and sees all of its questions.</summary>
    Teacher
}

/// <summary><paramref name="Course"/> is null only when it is missing or nobody is signed in.</summary>
public sealed record CourseQuestionAccessResult(CourseQuestionRole Role, Guid UserId, Course? Course)
{
    /// <summary>The teacher sees every question of the course, a student only their own.</summary>
    public bool CanSee(CourseQuestion question) => Role switch
    {
        CourseQuestionRole.Teacher => true,
        CourseQuestionRole.Student => question.StudentId == UserId,
        _ => false
    };
}

/// <summary>
/// Who the caller is for a course's questions (029 FR-015, research R3). It never looks at the Admin role:
/// unlike <c>CourseContentAccess</c>, being an Admin gives no access here (FR-016).
/// </summary>
public sealed class CourseQuestionAccess(
    ICurrentUser currentUser,
    ICourseRepository courseRepository,
    IEnrollmentRepository enrollmentRepository)
{
    public async Task<CourseQuestionAccessResult> ForAsync(Guid courseId, CancellationToken cancellationToken)
    {
        if (!currentUser.IsAuthenticated || currentUser.UserId is not { } userId)
        {
            return new CourseQuestionAccessResult(CourseQuestionRole.None, Guid.Empty, null);
        }

        var course = await courseRepository.GetByIdAsync(courseId, cancellationToken);
        if (course is null)
        {
            return new CourseQuestionAccessResult(CourseQuestionRole.None, userId, null);
        }

        // The owner is always on the teacher's side, also when they once joined the course as a student.
        if (course.TeacherId == userId && currentUser.IsInRole("Teacher"))
        {
            return new CourseQuestionAccessResult(CourseQuestionRole.Teacher, userId, course);
        }

        if (currentUser.IsInRole("Student"))
        {
            var enrollment = await enrollmentRepository.GetByCourseAndStudentAsync(courseId, userId, cancellationToken);
            if (enrollment is { Status: EnrollmentStatus.Active })
            {
                return new CourseQuestionAccessResult(CourseQuestionRole.Student, userId, course);
            }
        }

        return new CourseQuestionAccessResult(CourseQuestionRole.None, userId, course);
    }
}
