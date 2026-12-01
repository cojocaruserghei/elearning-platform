using MediatR;

namespace EducationPlatform.Application.Courses.UseCases.Commands.UpdateCourseDetails;

public sealed record UpdateCourseDetailsCommand(
    Guid Id,
    string Title,
    string? Description) : IRequest<UpdateCourseDetailsResult>;
