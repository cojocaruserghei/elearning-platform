using MediatR;

namespace EducationPlatform.Application.Enrollments.UseCases.Commands.EnrollStudent;

public sealed record EnrollStudentCommand(Guid CourseId)
    : IRequest<EnrollStudentResult>;
