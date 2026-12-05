using MediatR;

namespace EducationPlatform.Application.Enrollments.UseCases.Queries.GetStudentEnrollments;

public sealed record GetStudentEnrollmentsQuery(
    Guid StudentId,
    int PageNumber = 1,
    int PageSize = 20)
    : IRequest<GetStudentEnrollmentsResult>;
