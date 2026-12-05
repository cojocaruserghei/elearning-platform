using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Enrollments.Interfaces;
using MediatR;

namespace EducationPlatform.Application.Enrollments.UseCases.Queries.GetStudentEnrollments;

/// <summary>
/// FR-009d: every enrollment of one student, in every course and status. Admins can read any student;
/// a teacher only a student who is or was enrolled in one of their courses. Everyone else gets NotFound,
/// so the answer doesn't reveal whether the student exists.
/// </summary>
public sealed class GetStudentEnrollmentsQueryHandler(
    ICurrentUser currentUser,
    IEnrollmentRepository enrollmentRepository)
    : IRequestHandler<GetStudentEnrollmentsQuery, GetStudentEnrollmentsResult>
{
    public async Task<GetStudentEnrollmentsResult> Handle(
        GetStudentEnrollmentsQuery request,
        CancellationToken cancellationToken)
    {
        if (!currentUser.IsAuthenticated || currentUser.UserId is null)
        {
            return GetStudentEnrollmentsResult.Failure(GetStudentEnrollmentsError.NotFound);
        }

        var allowed = currentUser.IsInRole("Admin") ||
            (currentUser.IsInRole("Teacher") &&
             await enrollmentRepository.IsStudentLinkedToTeacherAsync(
                 request.StudentId,
                 currentUser.UserId.Value,
                 cancellationToken));

        if (!allowed)
        {
            return GetStudentEnrollmentsResult.Failure(GetStudentEnrollmentsError.NotFound);
        }

        var (items, totalCount) = await enrollmentRepository.GetByStudentAsync(
            request.StudentId,
            request.PageNumber,
            request.PageSize,
            cancellationToken);

        return GetStudentEnrollmentsResult.Success(
            items,
            totalCount,
            request.PageNumber,
            request.PageSize);
    }
}
