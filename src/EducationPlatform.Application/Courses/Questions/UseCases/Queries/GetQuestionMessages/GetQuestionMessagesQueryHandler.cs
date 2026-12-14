using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.Courses.Questions.Models;
using EducationPlatform.Application.Courses.Questions.Services;
using EducationPlatform.Domain.Entities;
using MediatR;

namespace EducationPlatform.Application.Courses.Questions.UseCases.Queries.GetQuestionMessages;

/// <summary>One part of a conversation, from the newest message back (029 FR-011, FR-024, research R10).</summary>
public sealed class GetQuestionMessagesQueryHandler(
    CourseQuestionAccess questionAccess,
    ICourseQuestionRepository questions,
    IUserProfileRepository userProfiles) : IRequestHandler<GetQuestionMessagesQuery, GetQuestionMessagesResult>
{
    public const int PageSize = 50;

    public async Task<GetQuestionMessagesResult> Handle(
        GetQuestionMessagesQuery request,
        CancellationToken cancellationToken)
    {
        var access = await questionAccess.ForAsync(request.CourseId, cancellationToken);
        if (access.Role == CourseQuestionRole.None)
        {
            return GetQuestionMessagesResult.Failure(GetQuestionMessagesError.NotFound);
        }

        var item = await questions.GetItemAsync(request.CourseId, request.QuestionId, cancellationToken);
        if (item is null || !access.CanSee(item.Question))
        {
            return GetQuestionMessagesResult.Failure(GetQuestionMessagesError.NotFound);
        }

        CourseQuestionMessage? before = null;
        if (request.Before is { } beforeId)
        {
            before = await questions.GetMessageAsync(request.QuestionId, beforeId, cancellationToken);
            if (before is null)
            {
                return GetQuestionMessagesResult.Failure(GetQuestionMessagesError.InvalidBefore);
            }
        }

        var (messages, hasEarlier) = await questions.GetMessagesAsync(
            request.QuestionId,
            before,
            PageSize,
            cancellationToken);

        var names = await userProfiles.GetDisplayNamesAsync(
            messages.Select(message => message.AuthorId).Distinct().ToList(),
            cancellationToken);

        return GetQuestionMessagesResult.Success(new QuestionConversation(
            access.Role == CourseQuestionRole.Teacher ? item : item with { Student = null },
            messages
                .Select(message => new QuestionMessageItem(
                    message,
                    names.TryGetValue(message.AuthorId, out var name) && !string.IsNullOrWhiteSpace(name) ? name : null,
                    message.AuthorId == access.UserId))
                .ToList(),
            hasEarlier));
    }
}
