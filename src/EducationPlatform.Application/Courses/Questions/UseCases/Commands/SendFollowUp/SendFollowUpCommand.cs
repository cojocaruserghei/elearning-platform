using MediatR;

namespace EducationPlatform.Application.Courses.Questions.UseCases.Commands.SendFollowUp;

public sealed record SendFollowUpCommand(Guid CourseId, Guid QuestionId, string Text) : IRequest<SendFollowUpResult>;
