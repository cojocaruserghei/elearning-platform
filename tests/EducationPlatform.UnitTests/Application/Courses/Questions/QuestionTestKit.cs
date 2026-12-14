using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.Courses.Questions.Models;
using EducationPlatform.Application.Courses.Questions.Services;
using EducationPlatform.Application.Courses.Questions.UseCases.Commands.AskQuestion;
using EducationPlatform.Application.Courses.Questions.UseCases.Commands.CorrectReply;
using EducationPlatform.Application.Courses.Questions.UseCases.Commands.DeleteQuestion;
using EducationPlatform.Application.Courses.Questions.UseCases.Commands.ResolveQuestion;
using EducationPlatform.Application.Courses.Questions.UseCases.Commands.SendFollowUp;
using EducationPlatform.Application.Courses.Questions.UseCases.Commands.SendReply;
using EducationPlatform.Application.Courses.Questions.UseCases.Queries.GetCourseQuestions;
using EducationPlatform.Application.Courses.Questions.UseCases.Queries.GetQuestionMessages;
using EducationPlatform.Application.Enrollments.Interfaces;
using EducationPlatform.Application.LiveClassrooms.Access;
using EducationPlatform.Application.LiveClassrooms.Interfaces;
using EducationPlatform.Application.Notifications.Interfaces;
using EducationPlatform.Application.Recordings.Interfaces;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using EducationPlatform.UnitTests.Application.Courses.Materials;
using Moq;

namespace EducationPlatform.UnitTests.Application.Courses.Questions;

/// <summary>
/// A Published course with its teacher and one enrolled student, and the 029 handlers run as any caller.
/// </summary>
internal sealed class QuestionTestKit
{
    public static readonly DateTimeOffset Now = new(2026, 12, 13, 10, 0, 0, TimeSpan.Zero);

    private readonly Dictionary<Guid, Enrollment> enrollments = [];

    public QuestionTestKit()
    {
        Course = Course.Create("Algebra 101", null, TeacherId, Now.AddDays(-10));
        Course.Publish(Now.AddDays(-9));
        Repository = new FakeQuestionRepository(UnitOfWork, IsEnrolled, Names);

        Courses.Setup(x => x.GetByIdAsync(Course.Id, It.IsAny<CancellationToken>())).ReturnsAsync(Course);
        Enrollments
            .Setup(x => x.GetByCourseAndStudentAsync(Course.Id, It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Guid _, Guid student, CancellationToken _) => enrollments.GetValueOrDefault(student));
        Profiles
            .Setup(x => x.GetDisplayNameAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Guid id, CancellationToken _) => Names.GetValueOrDefault(id));
        Profiles
            .Setup(x => x.GetDisplayNamesAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlyCollection<Guid> ids, CancellationToken _) =>
                Names.Where(pair => ids.Contains(pair.Key)).ToDictionary());

        Notifier = new RecordingQuestionNotifier(UnitOfWork);
        Enroll(StudentId);
        Names[TeacherId] = "Ion Rusu";
        Names[StudentId] = "Ana Popescu";
    }

    public Guid TeacherId { get; } = Guid.NewGuid();

    public Guid StudentId { get; } = Guid.NewGuid();

    public Course Course { get; }

    public Dictionary<Guid, string> Names { get; } = [];

    public FakeUnitOfWork UnitOfWork { get; } = new();

    public FakeQuestionRepository Repository { get; }

    public RecordingQuestionNotifier Notifier { get; }

    public Mock<ICourseRepository> Courses { get; } = new();

    public Mock<IEnrollmentRepository> Enrollments { get; } = new();

    public Mock<IUserProfileRepository> Profiles { get; } = new();

    public Mock<ISessionRecordingRepository> Recordings { get; } = new();

    public Mock<ICourseMaterialRepository> Materials { get; } = new();

    public Mock<ICourseFaqRepository> Faq { get; } = new();

    public Mock<IClassroomMessageRepository> ChatMessages { get; } = new();

    public Mock<IClassroomAccessService> ClassroomAccess { get; } = new();

    public Mock<IClassroomBlockStore> Blocks { get; } = new();

    public QuestionSourceResolver Sources => new(
        Recordings.Object,
        Materials.Object,
        Faq.Object,
        ChatMessages.Object,
        ClassroomAccess.Object,
        Blocks.Object);

    public ContentTestKit.FixedTimeProvider Time { get; } = new(Now);

    public void Enroll(Guid studentId) =>
        enrollments[studentId] = Enrollment.Create(Course.Id, studentId, Now.AddDays(-5));

    public void Withdraw(Guid studentId) => enrollments[studentId].Withdraw(Now.AddDays(-1));

    public bool IsEnrolled(Guid studentId) =>
        enrollments.TryGetValue(studentId, out var enrollment) && enrollment.Status == EnrollmentStatus.Active;

    /// <summary>A question already in the store.</summary>
    public CourseQuestion Seed(Guid? studentId = null, string text = "Why?", DateTimeOffset? at = null)
    {
        var (question, message) = CourseQuestion.Ask(
            Course.Id,
            studentId ?? StudentId,
            text,
            null,
            at ?? Now.AddHours(-1));
        Repository.Questions.Add(question);
        Repository.Messages.Add(message);
        return question;
    }

    public Caller AsStudent() => As(StudentId, "Student");

    public Caller AsTeacher() => As(TeacherId, "Teacher");

    /// <summary>No user ID means not signed in.</summary>
    public Caller As(Guid? userId, params string[] roles)
    {
        var user = new Mock<ICurrentUser>();
        user.SetupGet(x => x.IsAuthenticated).Returns(userId is not null);
        user.SetupGet(x => x.UserId).Returns(userId);
        user.SetupGet(x => x.Roles).Returns(roles);
        user.Setup(x => x.IsInRole(It.IsAny<string>())).Returns<string>(roles.Contains);
        return new Caller(this, user.Object);
    }

    internal sealed class Caller(QuestionTestKit kit, ICurrentUser user)
    {
        public CourseQuestionAccess Access { get; } = new(user, kit.Courses.Object, kit.Enrollments.Object);

        public Task<AskQuestionResult> AskAsync(
            string text = "Why?",
            Guid? courseId = null,
            QuestionSourceChoice? source = null) =>
            new AskQuestionCommandHandler(
                    Access,
                    kit.Sources,
                    kit.Repository,
                    kit.Profiles.Object,
                    kit.Notifier,
                    kit.UnitOfWork,
                    kit.Time)
                .Handle(new AskQuestionCommand(courseId ?? kit.Course.Id, text, source), CancellationToken.None);

        public Task<SendReplyResult> ReplyAsync(Guid questionId, string text = "Because.") =>
            new SendReplyCommandHandler(
                    Access,
                    kit.Repository,
                    kit.Enrollments.Object,
                    kit.Profiles.Object,
                    kit.Notifier,
                    kit.UnitOfWork,
                    kit.Time)
                .Handle(new SendReplyCommand(kit.Course.Id, questionId, text), CancellationToken.None);

        public Task<SendFollowUpResult> FollowUpAsync(Guid questionId, string text = "And?") =>
            new SendFollowUpCommandHandler(
                    Access,
                    kit.Repository,
                    kit.Profiles.Object,
                    kit.Notifier,
                    kit.UnitOfWork,
                    kit.Time)
                .Handle(new SendFollowUpCommand(kit.Course.Id, questionId, text), CancellationToken.None);

        public Task<ResolveQuestionResult> ResolveAsync(Guid questionId, Guid? lastMessageId = null) =>
            new ResolveQuestionCommandHandler(Access, kit.Repository, kit.Enrollments.Object, kit.UnitOfWork)
                .Handle(
                    new ResolveQuestionCommand(
                        kit.Course.Id,
                        questionId,
                        lastMessageId
                            ?? kit.Repository.Questions.SingleOrDefault(q => q.Id == questionId)?.LastMessageId
                            ?? Guid.NewGuid()),
                    CancellationToken.None);

        public Task<DeleteQuestionResult> DeleteAsync(Guid questionId) =>
            new DeleteQuestionCommandHandler(Access, kit.Repository, kit.UnitOfWork)
                .Handle(new DeleteQuestionCommand(kit.Course.Id, questionId), CancellationToken.None);

        public Task<CorrectReplyResult> CorrectAsync(Guid questionId, Guid messageId, string text = "Corrected.") =>
            new CorrectReplyCommandHandler(
                    Access,
                    kit.Repository,
                    kit.Enrollments.Object,
                    kit.Profiles.Object,
                    kit.UnitOfWork,
                    kit.Time)
                .Handle(new CorrectReplyCommand(kit.Course.Id, questionId, messageId, text), CancellationToken.None);

        public Task<GetCourseQuestionsResult> ListAsync(QuestionStatus? status = null, Guid? courseId = null) =>
            new GetCourseQuestionsQueryHandler(Access, kit.Repository)
                .Handle(new GetCourseQuestionsQuery(courseId ?? kit.Course.Id, status, 1, 20), CancellationToken.None);

        public Task<GetQuestionMessagesResult> ReadAsync(Guid questionId, Guid? before = null) =>
            new GetQuestionMessagesQueryHandler(Access, kit.Repository, kit.Profiles.Object)
                .Handle(new GetQuestionMessagesQuery(kit.Course.Id, questionId, before), CancellationToken.None);
    }

    /// <summary>Who was told about what, and that it was before the save that stores the message.</summary>
    internal sealed class RecordingQuestionNotifier(FakeUnitOfWork unitOfWork) : IQuestionNotifier
    {
        public List<(string Event, Guid QuestionId, string? StudentName)> Calls { get; } = [];

        public Task StudentWroteAsync(
            Course course,
            CourseQuestion question,
            string? studentName,
            bool isFollowUp,
            CancellationToken cancellationToken) =>
            Record(isFollowUp ? "FollowUp" : "Asked", question, studentName);

        public Task TeacherRepliedAsync(
            Course course,
            CourseQuestion question,
            CancellationToken cancellationToken) =>
            Record("Replied", question, null);

        private Task Record(string name, CourseQuestion question, string? studentName)
        {
            Assert.True(unitOfWork.InTransaction);
            Assert.False(unitOfWork.SavedInTransaction, "The notification must be saved with the message.");
            Calls.Add((name, question.Id, studentName));
            return Task.CompletedTask;
        }
    }

    internal sealed class FakeUnitOfWork : IUnitOfWork
    {
        public bool InTransaction { get; private set; }

        public int Saves { get; private set; }

        public bool SavedInTransaction { get; private set; }

        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            Assert.True(InTransaction, "Question writes must be saved inside the transaction that holds the lock.");
            Saves++;
            SavedInTransaction = true;
            return Task.FromResult(1);
        }

        public void DiscardChanges()
        {
        }

        public async Task<T> ExecuteInTransactionAsync<T>(
            Func<CancellationToken, Task<T>> work,
            CancellationToken cancellationToken = default)
        {
            InTransaction = true;
            SavedInTransaction = false;
            try
            {
                return await work(cancellationToken);
            }
            finally
            {
                InTransaction = false;
            }
        }
    }

    /// <summary>Keeps rows in lists; the real queries are covered by the integration tests.</summary>
    internal sealed class FakeQuestionRepository(
        FakeUnitOfWork unitOfWork,
        Func<Guid, bool> isEnrolled,
        IReadOnlyDictionary<Guid, string> names) : ICourseQuestionRepository
    {
        public List<CourseQuestion> Questions { get; } = [];

        public List<CourseQuestionMessage> Messages { get; } = [];

        public bool StudentLocked { get; private set; }

        public Task AddAsync(CourseQuestion question, CancellationToken cancellationToken = default)
        {
            Questions.Add(question);
            return Task.CompletedTask;
        }

        public Task AddMessageAsync(CourseQuestionMessage message, CancellationToken cancellationToken = default)
        {
            Messages.Add(message);
            return Task.CompletedTask;
        }

        public Task<QuestionListItem?> GetItemAsync(
            Guid courseId,
            Guid questionId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(Find(courseId, questionId) is { } question ? ToItem(question) : null);

        public Task<CourseQuestion?> GetForUpdateAsync(
            Guid courseId,
            Guid questionId,
            CancellationToken cancellationToken = default)
        {
            Assert.True(unitOfWork.InTransaction);
            return Task.FromResult(Find(courseId, questionId));
        }

        public Task<CourseQuestionMessage?> GetMessageAsync(
            Guid questionId,
            Guid messageId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(Messages.SingleOrDefault(m => m.Id == messageId && m.QuestionId == questionId));

        public Task LockStudentAsync(Guid courseId, Guid studentId, CancellationToken cancellationToken = default)
        {
            Assert.True(unitOfWork.InTransaction);
            StudentLocked = true;
            return Task.CompletedTask;
        }

        public Task<int> CountWaitingOfStudentAsync(
            Guid courseId,
            Guid studentId,
            CancellationToken cancellationToken = default)
        {
            Assert.True(StudentLocked, "The count is only safe after the lock.");
            return Task.FromResult(Questions.Count(q =>
                q.CourseId == courseId && q.StudentId == studentId && q.Status == QuestionStatus.Waiting));
        }

        public Task<(IReadOnlyList<QuestionListItem> Items, int TotalCount)> ListForStudentAsync(
            Guid courseId,
            Guid studentId,
            QuestionStatus? status,
            int pageNumber,
            int pageSize,
            CancellationToken cancellationToken = default) =>
            Page(Questions.Where(q => q.CourseId == courseId && q.StudentId == studentId), status);

        public Task<(IReadOnlyList<QuestionListItem> Items, int TotalCount)> ListForTeacherAsync(
            Guid courseId,
            QuestionStatus? status,
            int pageNumber,
            int pageSize,
            CancellationToken cancellationToken = default) =>
            Page(Questions.Where(q => q.CourseId == courseId), status);

        public Task<int> CountWaitingInCourseAsync(Guid courseId, CancellationToken cancellationToken = default) =>
            Task.FromResult(Questions.Count(q =>
                q.CourseId == courseId && q.Status == QuestionStatus.Waiting && isEnrolled(q.StudentId)));

        public Task<(IReadOnlyList<CourseQuestionMessage> Messages, bool HasEarlier)> GetMessagesAsync(
            Guid questionId,
            CourseQuestionMessage? before,
            int limit,
            CancellationToken cancellationToken = default)
        {
            var messages = Messages
                .Where(m => m.QuestionId == questionId && (before is null || m.SentAt < before.SentAt))
                .OrderBy(m => m.SentAt)
                .ToList();

            return Task.FromResult<(IReadOnlyList<CourseQuestionMessage>, bool)>(
                (messages.TakeLast(limit).ToList(), messages.Count > limit));
        }

        public void Remove(CourseQuestion question) => Questions.Remove(question);

        private CourseQuestion? Find(Guid courseId, Guid questionId) =>
            Questions.SingleOrDefault(q => q.Id == questionId && q.CourseId == courseId);

        private Task<(IReadOnlyList<QuestionListItem>, int)> Page(
            IEnumerable<CourseQuestion> questions,
            QuestionStatus? status)
        {
            var items = questions.Where(q => status is null || q.Status == status).Select(ToItem).ToList();
            return Task.FromResult<(IReadOnlyList<QuestionListItem>, int)>((items, items.Count));
        }

        private QuestionListItem ToItem(CourseQuestion question) =>
            new(
                question,
                Messages.Where(m => m.QuestionId == question.Id).MinBy(m => m.SentAt)!.Text,
                new QuestionStudent(
                    question.StudentId,
                    names.GetValueOrDefault(question.StudentId),
                    isEnrolled(question.StudentId)),
                SourceAvailable: false);
    }
}
