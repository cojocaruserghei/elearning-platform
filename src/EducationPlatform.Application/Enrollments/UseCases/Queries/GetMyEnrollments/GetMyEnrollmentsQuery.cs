using EducationPlatform.Application.Enrollments.DTO;
using MediatR;

namespace EducationPlatform.Application.Enrollments.UseCases.Queries.GetMyEnrollments;

public sealed record GetMyEnrollmentsQuery(
    int PageNumber = 1,
    int PageSize = 20)
    : IRequest<GetMyEnrollmentsResult>;
