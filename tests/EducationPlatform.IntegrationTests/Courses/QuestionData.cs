using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Courses.Questions.Services;
using EducationPlatform.Application.Courses.Questions.UseCases.Commands.AskQuestion;
using EducationPlatform.Application.Courses.Questions.UseCases.Commands.DeleteQuestion;
using EducationPlatform.Application.Courses.Questions.UseCases.Commands.SendFollowUp;
using EducationPlatform.Application.Courses.Questions.UseCases.Commands.SendReply;
using EducationPlatform.Application.Courses.Questions.UseCases.Queries.GetCourseQuestions;
using EducationPlatform.Application.Courses.Questions.UseCases.Queries.GetQuestionMessages;
using EducationPlatform.Application.Notifications.Interfaces;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Infrastructure.Persistence;
using EducationPlatform.Infrastructure.Persistence.Repositories;

namespace EducationPlatform.IntegrationTests.Courses;

/// <summary>Rows and handlers for the spec 029 integration tests.</summary>
internal static class QuestionData
{
    public static CourseQuestion AddQuestion(
        EducationPlatformDbContext context,
        Guid courseId,
        Guid studentId,
        DateTimeOffset at,
        string text = "Why?",
        QuestionSource? source = null)
    {
        var (question, message) = CourseQuestion.Ask(courseId, studentId, text, source, at);
        context.CourseQuestions.Add(question);
        context.CourseQuestionMessages.Add(message);
        return question;
    }

    /// <summary>A Published course with its teacher and one enrolled student.</summary>
    public static async Task<(Guid CourseId, Guid TeacherId, Guid StudentId)> SeedCourseAsync(string connectionString)
    {
        await using var context = PostgresFixture.CreateDbContext(connectionString);
        var teacher = ContentData.AddUser(context);
        var student = ContentData.AddUser(context);
        var course = ContentData.AddCourse(context, teacher.Id);
        course.Publish(ContentData.Now.AddDays(-9));
        context.Enrollments.Add(Enrollment.Create(course.Id, student.Id, ContentData.Now.AddDays(-1)));
        await context.SaveChangesAsync();
        return (course.Id, teacher.Id, student.Id);
    }

    internal sealed class Handlers(EducationPlatformDbContext context, Guid userId, string role)
    {
        private readonly CourseQuestionRepository questions = new(context);

        private readonly CourseQuestionAccess access =
            new(new FixedUser(userId, role), new CourseRepository(context), new EnrollmentRepository(context));

        public Task<AskQuestionResult> AskAsync(Guid courseId, string text) =>
            new AskQuestionCommandHandler(
                    access,
                    Sources(),
                    questions,
                    new UserProfileRepository(context),
                    new SilentNotifier(),
                    context,
                    TimeProvider.System)
                .Handle(new AskQuestionCommand(courseId, text), CancellationToken.None);

        /// <summary>For every source but a chat message, which also needs the classroom services.</summary>
        private QuestionSourceResolver Sources() =>
            new(
                new SessionRecordingRepository(context),
                new CourseMaterialRepository(context),
                new CourseFaqRepository(context),
                new ClassroomMessageRepository(context),
                classroomAccess: null!,
                blocks: null!);

        public Task<SendReplyResult> ReplyAsync(Guid courseId, Guid questionId, string text) =>
            new SendReplyCommandHandler(
                    access,
                    questions,
                    new EnrollmentRepository(context),
                    new UserProfileRepository(context),
                    new SilentNotifier(),
                    context,
                    TimeProvider.System)
                .Handle(new SendReplyCommand(courseId, questionId, text), CancellationToken.None);

        public Task<SendFollowUpResult> FollowUpAsync(Guid courseId, Guid questionId, string text) =>
            new SendFollowUpCommandHandler(
                    access,
                    questions,
                    new UserProfileRepository(context),
                    new SilentNotifier(),
                    context,
                    TimeProvider.System)
                .Handle(new SendFollowUpCommand(courseId, questionId, text), CancellationToken.None);

        public Task<DeleteQuestionResult> DeleteAsync(Guid courseId, Guid questionId) =>
            new DeleteQuestionCommandHandler(access, questions, context)
                .Handle(new DeleteQuestionCommand(courseId, questionId), CancellationToken.None);

        public Task<GetCourseQuestionsResult> ListAsync(Guid courseId) =>
            new GetCourseQuestionsQueryHandler(access, questions)
                .Handle(new GetCourseQuestionsQuery(courseId, null, 1, 20), CancellationToken.None);

        public Task<GetQuestionMessagesResult> ReadAsync(Guid courseId, Guid questionId) =>
            new GetQuestionMessagesQueryHandler(access, questions, new UserProfileRepository(context))
                .Handle(new GetQuestionMessagesQuery(courseId, questionId, null), CancellationToken.None);
    }

    /// <summary>Notifications have their own tests.</summary>
    private sealed class SilentNotifier : IQuestionNotifier
    {
        public Task StudentWroteAsync(
            Course course,
            CourseQuestion question,
            string? studentName,
            bool isFollowUp,
            CancellationToken cancellationToken) => Task.CompletedTask;

        public Task TeacherRepliedAsync(
            Course course,
            CourseQuestion question,
            CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed class FixedUser(Guid id, string role) : ICurrentUser
    {
        public Guid? UserId => id;

        public bool IsAuthenticated => true;

        public IReadOnlyCollection<string> Roles => [role];

        public bool IsInRole(string name) => name == role;
    }
}
