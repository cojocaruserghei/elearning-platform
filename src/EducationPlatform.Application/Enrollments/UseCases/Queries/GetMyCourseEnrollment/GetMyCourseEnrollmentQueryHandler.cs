using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Enrollments.Interfaces;
using MediatR;

namespace EducationPlatform.Application.Enrollments.UseCases.Queries.GetMyCourseEnrollment;

/// <summary>
/// The signed-in student's enrollment in one course, in any status. This is the resource the enroll
/// endpoint's <c>Location</c> header points to.
/// </summary>
public sealed class GetMyCourseEnrollmentQueryHandler(
    ICurrentUser currentUser,
    IEnrollmentRepository enrollmentRepository)
    : IRequestHandler<GetMyCourseEnrollmentQuery, GetMyCourseEnrollmentResult>
{
    public async Task<GetMyCourseEnrollmentResult> Handle(
        GetMyCourseEnrollmentQuery request,
        CancellationToken cancellationToken)
    {
        if (!currentUser.IsAuthenticated ||
            currentUser.UserId is null ||
            !currentUser.IsInRole("Student"))
        {
            return GetMyCourseEnrollmentResult.Failure(
                GetMyCourseEnrollmentError.Forbidden);
        }

        var enrollment = await enrollmentRepository.GetByCourseAndStudentAsync(
            request.CourseId,
            currentUser.UserId.Value,
            cancellationToken);

        return enrollment is null
            ? GetMyCourseEnrollmentResult.Failure(GetMyCourseEnrollmentError.NotFound)
            : GetMyCourseEnrollmentResult.Success(enrollment);
    }
}
