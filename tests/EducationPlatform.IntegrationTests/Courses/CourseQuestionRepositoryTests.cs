using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using EducationPlatform.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;

namespace EducationPlatform.IntegrationTests.Courses;

/// <summary>029 data-model.md and research R4, R7, R10 against PostgreSQL.</summary>
[Collection(PostgresCollection.Name)]
public sealed class CourseQuestionRepositoryTests(PostgresFixture fixture)
{
    private static readonly DateTimeOffset Now = ContentData.Now;

    [Fact]
    public async Task EachKindOfSource_AndNone_IsReadBackAsSaved()
    {
        var connectionString = await fixture.CreateDatabaseAsync();
        var (courseId, _, studentId) = await QuestionData.SeedCourseAsync(connectionString);
        var itemId = Guid.NewGuid();
        var classroomId = Guid.NewGuid();
        QuestionSource?[] sources =
        [
            null,
            QuestionSource.ForRecording(itemId, "Week 3", 0),
            QuestionSource.ForDocument(itemId, "Slides"),
            QuestionSource.ForFaq(itemId, "Where?"),
            QuestionSource.ForChatMessage(itemId, classroomId, "Week 3", "Ana", "Hi")
        ];

        await using var context = PostgresFixture.CreateDbContext(connectionString);
        var ids = sources
            .Select(source => QuestionData.AddQuestion(context, courseId, studentId, Now, source: source).Id)
            .ToList();
        await context.SaveChangesAsync();

        await using var reading = PostgresFixture.CreateDbContext(connectionString);
        var repository = new CourseQuestionRepository(reading);
        for (var i = 0; i < sources.Length; i++)
        {
            var read = (await repository.GetItemAsync(courseId, ids[i]))!.Question.Source;
            Assert.Equivalent(sources[i], read, strict: true);
        }
    }

    [Fact]
    public async Task Sources_StopBeingAvailableOnceTheItemIsGone_AndKeepTheirNames()
    {
        var connectionString = await fixture.CreateDatabaseAsync();
        var (courseId, teacherId, studentId) = await QuestionData.SeedCourseAsync(connectionString);
        await using var context = PostgresFixture.CreateDbContext(connectionString);
        var session = CourseSession.Create(courseId, "Week 3", null, Now, Now.AddHours(1), Now.AddDays(-1));
        context.CourseSessions.Add(session);
        var recordingId = Guid.NewGuid();
        var recording = SessionRecording.Start(
            session.Id, recordingId, $"recordings/{recordingId}/", $"EG_{recordingId:N}", Now);
        recording.Complete(recording.StorageKeyPrefix + "index.m3u8", 600, 1000, Now.AddHours(1));
        context.SessionRecordings.Add(recording);
        var material = ContentData.AddMaterial(context, courseId, teacherId);
        var faq = CourseFaqItem.Create(Guid.NewGuid(), courseId, "Where?", "Here.", 0, Now);
        context.CourseFaqItems.Add(faq);

        QuestionSource?[] sources =
        [
            null,
            QuestionSource.ForRecording(recordingId, "Week 3", 90),
            QuestionSource.ForDocument(material.Id, material.DisplayName),
            QuestionSource.ForFaq(faq.Id, faq.Question),
            QuestionSource.ForChatMessage(Guid.NewGuid(), Guid.NewGuid(), "Week 3", "Ana", "Hi")
        ];
        foreach (var (index, source) in sources.Index())
        {
            QuestionData.AddQuestion(context, courseId, studentId, Now.AddMinutes(-index), source: source);
        }

        await context.SaveChangesAsync();
        Assert.Equal([false, true, true, true, true], await AvailableAsync());

        recording.Delete(Now.AddDays(1));
        context.CourseMaterials.Remove(material);
        context.CourseFaqItems.Remove(faq);
        await context.SaveChangesAsync();
        Assert.Equal([false, false, false, false, true], await AvailableAsync());

        async Task<IEnumerable<bool>> AvailableAsync()
        {
            await using var reading = PostgresFixture.CreateDbContext(connectionString);
            var (items, _) = await new CourseQuestionRepository(reading).ListForStudentAsync(courseId, studentId, null, 1, 20);
            Assert.Equal(sources.Select(source => source?.Title), items.Select(item => item.Question.Source?.Title));
            return items.Select(item => item.SourceAvailable).ToList();
        }
    }

    [Fact]
    public async Task GetForUpdate_ReadsAndChangesAQuestion_OnlyInATransactionAndItsCourse()
    {
        var connectionString = await fixture.CreateDatabaseAsync();
        var (courseId, _, studentId) = await QuestionData.SeedCourseAsync(connectionString);
        await using var context = PostgresFixture.CreateDbContext(connectionString);
        var id = QuestionData.AddQuestion(
            context, courseId, studentId, Now, source: QuestionSource.ForFaq(Guid.NewGuid(), "Where?")).Id;
        await context.SaveChangesAsync();

        await using var writing = PostgresFixture.CreateDbContext(connectionString);
        var repository = new CourseQuestionRepository(writing);
        await Assert.ThrowsAsync<InvalidOperationException>(() => repository.GetForUpdateAsync(courseId, id));
        await Assert.ThrowsAsync<InvalidOperationException>(() => repository.LockStudentAsync(courseId, studentId));

        await writing.ExecuteInTransactionAsync(async ct =>
        {
            Assert.Null(await repository.GetForUpdateAsync(Guid.NewGuid(), id, ct));
            var question = (await repository.GetForUpdateAsync(courseId, id, ct))!;
            Assert.Equal("Where?", question.Source!.Title);
            question.Resolve();
            return await writing.SaveChangesAsync(ct);
        });

        await using var reading = PostgresFixture.CreateDbContext(connectionString);
        Assert.Equal(QuestionStatus.Resolved, (await reading.CourseQuestions.SingleAsync()).Status);
    }

    [Fact]
    public async Task StudentList_HasOnlyTheirOwn_NewestMessageFirst_InPages()
    {
        var connectionString = await fixture.CreateDatabaseAsync();
        var (courseId, teacherId, studentId) = await QuestionData.SeedCourseAsync(connectionString);
        await using var context = PostgresFixture.CreateDbContext(connectionString);
        var other = ContentData.AddUser(context);
        var first = QuestionData.AddQuestion(context, courseId, studentId, Now, "first");
        var second = QuestionData.AddQuestion(context, courseId, studentId, Now.AddMinutes(1), "second");
        var third = QuestionData.AddQuestion(context, courseId, studentId, Now.AddMinutes(2), "third");
        QuestionData.AddQuestion(context, courseId, other.Id, Now.AddMinutes(3));
        context.CourseQuestionMessages.Add(first.AddReply(teacherId, "answer", Now.AddMinutes(10)));
        await context.SaveChangesAsync();

        var repository = new CourseQuestionRepository(context);
        var page1 = await repository.ListForStudentAsync(courseId, studentId, null, 1, 2);
        var page2 = await repository.ListForStudentAsync(courseId, studentId, null, 2, 2);

        Assert.Equal([first.Id, third.Id], page1.Items.Select(item => item.Question.Id));
        Assert.Equal([second.Id], page2.Items.Select(item => item.Question.Id));
        Assert.Equal(3, page1.TotalCount);
        // The first message, not the newest one.
        Assert.Equal("first", page1.Items[0].Text);

        var answered = await repository.ListForStudentAsync(courseId, studentId, QuestionStatus.Answered, 1, 20);
        Assert.Equal(first.Id, Assert.Single(answered.Items).Question.Id);
        Assert.Equal(2, await repository.CountWaitingOfStudentAsync(courseId, studentId));
    }

    [Fact]
    public async Task TeacherList_PutsTheLongestWaitingFirst_AndStudentsWhoLeftAmongTheOthers()
    {
        var connectionString = await fixture.CreateDatabaseAsync();
        var (courseId, teacherId, studentId) = await QuestionData.SeedCourseAsync(connectionString);
        await using var context = PostgresFixture.CreateDbContext(connectionString);
        var gone = ContentData.AddUser(context);
        gone.DisplayName = " ";
        var enrollment = Enrollment.Create(courseId, gone.Id, Now.AddDays(-2));
        enrollment.Withdraw(Now.AddDays(-1));
        context.Enrollments.Add(enrollment);

        var answeredOld = QuestionData.AddQuestion(context, courseId, studentId, Now);
        context.CourseQuestionMessages.Add(answeredOld.AddReply(teacherId, "answer", Now.AddMinutes(1)));
        var waitingLongest = QuestionData.AddQuestion(context, courseId, studentId, Now.AddMinutes(2));
        // A later message doesn't change since when it waits.
        context.CourseQuestionMessages.Add(waitingLongest.AddFollowUp("and?", Now.AddMinutes(30)));
        var waitingLater = QuestionData.AddQuestion(context, courseId, studentId, Now.AddMinutes(3));
        var ofGone = QuestionData.AddQuestion(context, courseId, gone.Id, Now.AddMinutes(-60));
        await context.SaveChangesAsync();

        var repository = new CourseQuestionRepository(context);
        var all = await repository.ListForTeacherAsync(courseId, null, 1, 20);
        var waiting = await repository.ListForTeacherAsync(courseId, QuestionStatus.Waiting, 1, 20);
        var answered = await repository.ListForTeacherAsync(courseId, QuestionStatus.Answered, 1, 20);

        Assert.Equal(
            [waitingLongest.Id, waitingLater.Id, answeredOld.Id, ofGone.Id],
            all.Items.Select(item => item.Question.Id));
        Assert.Equal([waitingLongest.Id, waitingLater.Id], waiting.Items.Select(item => item.Question.Id));
        Assert.Equal([answeredOld.Id], answered.Items.Select(item => item.Question.Id));
        Assert.Equal((4, 2, 1), (all.TotalCount, waiting.TotalCount, answered.TotalCount));
        Assert.Equal(2, await repository.CountWaitingInCourseAsync(courseId));

        Assert.Equal(("User", true), (all.Items[0].Student!.DisplayName, all.Items[0].Student!.IsEnrolled));
        Assert.Equal((null, false), (all.Items[3].Student!.DisplayName, all.Items[3].Student!.IsEnrolled));
    }

    [Fact]
    public async Task Messages_AreReadBackwardsFromAMessage()
    {
        var connectionString = await fixture.CreateDatabaseAsync();
        var (courseId, teacherId, studentId) = await QuestionData.SeedCourseAsync(connectionString);
        await using var context = PostgresFixture.CreateDbContext(connectionString);
        var question = QuestionData.AddQuestion(context, courseId, studentId, Now, "0");
        var other = QuestionData.AddQuestion(context, courseId, studentId, Now, "other");
        for (var i = 1; i < 5; i++)
        {
            // All at the same clock time, so the entity's own ordering is what keeps them apart.
            context.CourseQuestionMessages.Add(question.AddReply(teacherId, i.ToString(), Now));
        }

        await context.SaveChangesAsync();

        await using var reading = PostgresFixture.CreateDbContext(connectionString);
        var repository = new CourseQuestionRepository(reading);
        var newest = await repository.GetMessagesAsync(question.Id, null, 3);
        var earlier = await repository.GetMessagesAsync(question.Id, newest.Messages[0], 3);

        Assert.Equal(["2", "3", "4"], newest.Messages.Select(m => m.Text));
        Assert.True(newest.HasEarlier);
        Assert.Equal(["0", "1"], earlier.Messages.Select(m => m.Text));
        Assert.False(earlier.HasEarlier);
        Assert.Null(await repository.GetMessageAsync(question.Id, other.LastMessageId));
    }

    [Fact]
    public async Task Remove_DeletesTheMessagesToo()
    {
        var connectionString = await fixture.CreateDatabaseAsync();
        var (courseId, _, studentId) = await QuestionData.SeedCourseAsync(connectionString);
        await using var context = PostgresFixture.CreateDbContext(connectionString);
        QuestionData.AddQuestion(context, courseId, studentId, Now);
        var kept = QuestionData.AddQuestion(context, courseId, studentId, Now);
        await context.SaveChangesAsync();

        await using var writing = PostgresFixture.CreateDbContext(connectionString);
        var question = await writing.CourseQuestions.SingleAsync(q => q.Id != kept.Id);
        new CourseQuestionRepository(writing).Remove(question);
        await writing.SaveChangesAsync();

        Assert.Equal(kept.Id, (await writing.CourseQuestionMessages.AsNoTracking().SingleAsync()).QuestionId);
    }
}
