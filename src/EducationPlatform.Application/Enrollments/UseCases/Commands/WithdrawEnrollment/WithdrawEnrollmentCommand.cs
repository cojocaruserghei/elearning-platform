using MediatR;

namespace EducationPlatform.Application.Enrollments.UseCases.Commands.WithdrawEnrollment;

public sealed record WithdrawEnrollmentCommand(Guid CourseId)
    : IRequest<WithdrawEnrollmentResult>;
