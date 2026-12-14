using MediatR;

namespace EducationPlatform.Application.Courses.Questions.UseCases.Commands.SendReply;

public sealed record SendReplyCommand(Guid CourseId, Guid QuestionId, string Text) : IRequest<SendReplyResult>;
