using MediatR;

namespace EducationPlatform.Application.Courses.Questions.UseCases.Commands.ResolveQuestion;

/// <summary><paramref name="LastMessageId"/>: the newest message the person has on screen (029 research R6).</summary>
public sealed record ResolveQuestionCommand(Guid CourseId, Guid QuestionId, Guid LastMessageId)
    : IRequest<ResolveQuestionResult>;
