using EducationPlatform.Application.Courses.Questions.UseCases.Commands.SendReply;
using EducationPlatform.Application.Courses.Questions.UseCases.Queries.GetQuestionMessages;
using EducationPlatform.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPlatform.IntegrationTests.Courses;

/// <summary>029 US2 #5, FR-017: the questions follow the course to its new teacher.</summary>
[Collection(PostgresCollection.Name)]
public sealed class QuestionTeacherChangeTests(PostgresFixture fixture)
{
    [Fact]
    public async Task NewTeacher_ContinuesEveryConversation_AndTheFormerTeacherLosesThem()
    {
        var connectionString = await fixture.CreateDatabaseAsync();
        var (courseId, formerId, studentId) = await QuestionData.SeedCourseAsync(connectionString);
        Guid newId;
        Guid questionId;
        await using (var context = PostgresFixture.CreateDbContext(connectionString))
        {
            var asked = await new QuestionData.Handlers(context, studentId, "Student").AskAsync(courseId, "Why?");
            questionId = asked.Question!.Question.Id;
        }

        await using (var context = PostgresFixture.CreateDbContext(connectionString))
        {
            Assert.True((await new QuestionData.Handlers(context, formerId, "Teacher")
                .ReplyAsync(courseId, questionId, "Because.")).Succeeded);

            var newTeacher = ContentData.AddUser(context);
            newTeacher.DisplayName = "New teacher";
            newId = newTeacher.Id;
            (await context.Courses.SingleAsync()).ReassignTeacher(newId, ContentData.Now);
            await context.SaveChangesAsync();
        }

        await using var after = PostgresFixture.CreateDbContext(connectionString);
        var former = new QuestionData.Handlers(after, formerId, "Teacher");
        Assert.False((await former.ListAsync(courseId)).Succeeded);
        Assert.Equal(GetQuestionMessagesError.NotFound, (await former.ReadAsync(courseId, questionId)).Error);
        Assert.Equal(SendReplyError.NotFound, (await former.ReplyAsync(courseId, questionId, "Late")).Error);

        var current = new QuestionData.Handlers(after, newId, "Teacher");
        Assert.Equal(questionId, Assert.Single((await current.ListAsync(courseId)).Items).Question.Id);
        var reply = await current.ReplyAsync(courseId, questionId, "Also.");
        Assert.Equal(QuestionStatus.Answered, reply.Question!.Question.Status);

        var conversation = (await current.ReadAsync(courseId, questionId)).Conversation!;
        Assert.Equal([studentId, formerId, newId], conversation.Messages.Select(m => m.Message.AuthorId));
        Assert.Equal(["User", "User", "New teacher"], conversation.Messages.Select(m => m.AuthorName));
        Assert.Equal([false, false, true], conversation.Messages.Select(m => m.IsMine));
    }
}
