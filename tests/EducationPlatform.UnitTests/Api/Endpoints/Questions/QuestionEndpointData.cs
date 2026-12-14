using EducationPlatform.Application.Courses.Questions.Models;
using EducationPlatform.Domain.Entities;

namespace EducationPlatform.UnitTests.Api.Endpoints.Questions;

/// <summary>A question with a reply, for the 029 endpoint tests.</summary>
internal static class QuestionEndpointData
{
    public static readonly DateTimeOffset Now = new(2026, 12, 13, 10, 0, 0, TimeSpan.Zero);

    public static QuestionListItem Item(Guid courseId, bool withStudent = true)
    {
        var source = QuestionSource.ForRecording(Guid.NewGuid(), "Week 3", 760);
        var question = CourseQuestion.Ask(courseId, Guid.NewGuid(), "Why?", source, Now).Question;
        return new QuestionListItem(
            question,
            "Why?",
            withStudent ? new QuestionStudent(question.StudentId, "Ana Popescu", true) : null,
            SourceAvailable: true);
    }

    public static QuestionMessageItem Reply(QuestionListItem item) =>
        new(item.Question.AddReply(Guid.NewGuid(), "Because.", Now.AddMinutes(5)), "Ion Rusu", IsMine: true);
}
