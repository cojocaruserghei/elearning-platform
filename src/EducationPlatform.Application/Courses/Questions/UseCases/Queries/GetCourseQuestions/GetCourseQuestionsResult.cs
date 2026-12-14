using EducationPlatform.Application.Courses.Questions.Models;

namespace EducationPlatform.Application.Courses.Questions.UseCases.Queries.GetCourseQuestions;

/// <summary><paramref name="WaitingCount"/> is only for the teacher.</summary>
public sealed record GetCourseQuestionsResult(
    bool Succeeded,
    GetCourseQuestionsError? Error,
    IReadOnlyList<QuestionListItem> Items,
    int TotalCount,
    int? WaitingCount)
{
    public static GetCourseQuestionsResult Success(
        IReadOnlyList<QuestionListItem> items,
        int totalCount,
        int? waitingCount) =>
        new(true, null, items, totalCount, waitingCount);

    public static GetCourseQuestionsResult Failure(GetCourseQuestionsError error) => new(false, error, [], 0, null);
}
