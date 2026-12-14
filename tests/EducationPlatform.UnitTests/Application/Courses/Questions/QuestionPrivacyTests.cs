using EducationPlatform.Application.Courses.Questions.UseCases.Commands.AskQuestion;

namespace EducationPlatform.UnitTests.Application.Courses.Questions;

/// <summary>
/// 029 US2, SC-003: every operation, called as each kind of person. Only the student who asked and the
/// course's teacher get through; everyone else gets the same answer as for a question that doesn't exist.
/// </summary>
public sealed class QuestionPrivacyTests
{
    public enum Person
    {
        StudentWhoAsked,
        OtherEnrolledStudent,
        WithdrawnStudent,
        OwningTeacher,
        FormerTeacher,
        OtherTeacher,
        Admin,
        SignedOut
    }

    public enum Operation
    {
        Read,
        Reply,
        FollowUp,
        Resolve,
        Delete,
        Correct
    }

    public static TheoryData<Person, Operation, bool> Matrix()
    {
        var data = new TheoryData<Person, Operation, bool>();
        foreach (var person in Enum.GetValues<Person>())
        {
            data.Add(person, Operation.Read, person is Person.StudentWhoAsked or Person.OwningTeacher);
            data.Add(person, Operation.Reply, person is Person.OwningTeacher);
            data.Add(person, Operation.FollowUp, person is Person.StudentWhoAsked);
            data.Add(person, Operation.Resolve, person is Person.StudentWhoAsked or Person.OwningTeacher);
            data.Add(person, Operation.Delete, person is Person.StudentWhoAsked);
            data.Add(person, Operation.Correct, person is Person.OwningTeacher);
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(Matrix))]
    public async Task OnlyTheTwoSides_GetThrough(Person person, Operation operation, bool allowed)
    {
        var kit = new QuestionTestKit();
        var caller = CallerFor(kit, person);
        var question = kit.Seed(person == Person.WithdrawnStudent ? Withdrawn(kit) : null);

        var messageId = Guid.NewGuid();
        if (operation == Operation.Correct)
        {
            var reply = question.AddReply(kit.TeacherId, "Because.", QuestionTestKit.Now);
            kit.Repository.Messages.Add(reply);
            messageId = reply.Id;
        }

        var real = await CallAsync(caller, operation, question.Id, messageId);
        var madeUp = await CallAsync(caller, operation, Guid.NewGuid(), messageId);

        Assert.Equal("NotFound", madeUp);
        Assert.Equal(allowed ? null : "NotFound", real);
    }

    [Theory]
    [InlineData(Person.StudentWhoAsked, 1)]
    [InlineData(Person.OwningTeacher, 1)]
    [InlineData(Person.OtherEnrolledStudent, 0)]
    [InlineData(Person.WithdrawnStudent, null)]
    [InlineData(Person.FormerTeacher, null)]
    [InlineData(Person.OtherTeacher, null)]
    [InlineData(Person.Admin, null)]
    [InlineData(Person.SignedOut, null)]
    public async Task List_ShowsItOnlyToTheTwoSides(Person person, int? expectedCount)
    {
        var kit = new QuestionTestKit();
        var caller = CallerFor(kit, person);
        kit.Seed();

        var result = await caller.ListAsync();

        Assert.Equal(expectedCount is not null, result.Succeeded);
        Assert.Equal(expectedCount ?? 0, result.TotalCount);
        Assert.Equal(expectedCount ?? 0, result.Items.Count);
        Assert.Equal(person == Person.OwningTeacher ? 1 : null, result.WaitingCount);
    }

    [Theory]
    [InlineData(Person.WithdrawnStudent)]
    [InlineData(Person.OwningTeacher)]
    [InlineData(Person.FormerTeacher)]
    [InlineData(Person.OtherTeacher)]
    [InlineData(Person.Admin)]
    public async Task Ask_WithoutAnEnrollment_AnswersTheSameWithAndWithoutQuestions(Person person)
    {
        var kit = new QuestionTestKit();
        var caller = CallerFor(kit, person);

        var before = (await caller.AskAsync()).Error;
        kit.Seed();
        var after = (await caller.AskAsync()).Error;

        Assert.Equal(AskQuestionError.NotEnrolled, before);
        Assert.Equal(before, after);
    }

    [Fact]
    public async Task AdminWhoIsTheCoursesTeacher_ReadsAsItsTeacher()
    {
        var kit = new QuestionTestKit();
        var question = kit.Seed();

        var caller = kit.As(kit.TeacherId, "Admin", "Teacher");

        Assert.True((await caller.ReadAsync(question.Id)).Succeeded);
        Assert.Equal(1, (await caller.ListAsync()).WaitingCount);
    }

    private static QuestionTestKit.Caller CallerFor(QuestionTestKit kit, Person person)
    {
        switch (person)
        {
            case Person.StudentWhoAsked:
                return kit.AsStudent();
            case Person.OtherEnrolledStudent:
                var other = Guid.NewGuid();
                kit.Enroll(other);
                return kit.As(other, "Student");
            case Person.WithdrawnStudent:
                return kit.As(Withdrawn(kit), "Student");
            case Person.OwningTeacher:
                return kit.AsTeacher();
            case Person.FormerTeacher:
                kit.Course.ReassignTeacher(Guid.NewGuid(), QuestionTestKit.Now);
                return kit.AsTeacher();
            case Person.OtherTeacher:
                return kit.As(Guid.NewGuid(), "Teacher");
            case Person.Admin:
                return kit.As(Guid.NewGuid(), "Admin");
            default:
                return kit.As(null);
        }
    }

    /// <summary>The student who asked, after they left.</summary>
    private static Guid Withdrawn(QuestionTestKit kit)
    {
        if (kit.IsEnrolled(kit.StudentId))
        {
            kit.Withdraw(kit.StudentId);
        }

        return kit.StudentId;
    }

    private static async Task<string?> CallAsync(
        QuestionTestKit.Caller caller,
        Operation operation,
        Guid questionId,
        Guid messageId) =>
        operation switch
        {
            Operation.Read => (await caller.ReadAsync(questionId)).Error?.ToString(),
            Operation.Reply => (await caller.ReplyAsync(questionId)).Error?.ToString(),
            Operation.FollowUp => (await caller.FollowUpAsync(questionId)).Error?.ToString(),
            Operation.Resolve => (await caller.ResolveAsync(questionId)).Error?.ToString(),
            Operation.Delete => (await caller.DeleteAsync(questionId)).Error?.ToString(),
            Operation.Correct => (await caller.CorrectAsync(questionId, messageId)).Error?.ToString(),
            _ => throw new ArgumentOutOfRangeException(nameof(operation))
        };
}
