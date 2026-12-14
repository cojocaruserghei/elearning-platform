using MediatR;

namespace EducationPlatform.Application.Courses.Questions.UseCases.Commands.CorrectReply;

public sealed record CorrectReplyCommand(Guid CourseId, Guid QuestionId, Guid MessageId, string Text)
    : IRequest<CorrectReplyResult>;
