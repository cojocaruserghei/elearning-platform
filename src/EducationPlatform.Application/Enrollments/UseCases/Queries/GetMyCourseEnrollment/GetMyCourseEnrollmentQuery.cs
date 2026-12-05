using MediatR;

namespace EducationPlatform.Application.Enrollments.UseCases.Queries.GetMyCourseEnrollment;

public sealed record GetMyCourseEnrollmentQuery(Guid CourseId)
    : IRequest<GetMyCourseEnrollmentResult>;
