using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Enrollments.Interfaces;
using MediatR;

namespace EducationPlatform.Application.Enrollments.UseCases.Queries.GetMyEnrollments;

public sealed class GetMyEnrollmentsQueryHandler(
    ICurrentUser currentUser,
    IEnrollmentRepository enrollmentRepository)
    : IRequestHandler<GetMyEnrollmentsQuery, GetMyEnrollmentsResult>
{
    public async Task<GetMyEnrollmentsResult> Handle(
        GetMyEnrollmentsQuery request,
        CancellationToken cancellationToken)
    {
        if (!currentUser.IsAuthenticated ||
            currentUser.UserId is null ||
            !currentUser.IsInRole("Student"))
        {
            return GetMyEnrollmentsResult.Failure(
                GetMyEnrollmentsError.Forbidden);
        }

        var (items, totalCount) = await enrollmentRepository.GetByStudentAsync(
            currentUser.UserId.Value,
            request.PageNumber,
            request.PageSize,
            cancellationToken);

        return GetMyEnrollmentsResult.Success(
            items,
            totalCount,
            request.PageNumber,
            request.PageSize);
    }
}
