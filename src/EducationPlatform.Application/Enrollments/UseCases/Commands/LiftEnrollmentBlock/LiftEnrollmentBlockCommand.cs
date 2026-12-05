using MediatR;

namespace EducationPlatform.Application.Enrollments.UseCases.Commands.LiftEnrollmentBlock;

public sealed record LiftEnrollmentBlockCommand(Guid CourseId, Guid StudentId)
    : IRequest<LiftEnrollmentBlockResult>;
