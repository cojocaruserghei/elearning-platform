using EducationPlatform.Application.Courses.Questions.UseCases.Commands.AskQuestion;
using EducationPlatform.Application.Courses.Questions.UseCases.Commands.DeleteQuestion;
using EducationPlatform.Application.Courses.Questions.UseCases.Commands.SendReply;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPlatform.IntegrationTests.Courses;

/// <summary>029 research R4 and R5: requests that arrive at the same moment.</summary>
[Collection(PostgresCollection.Name)]
public sealed class QuestionConcurrencyTests(PostgresFixture fixture)
{
    [Fact]
    public async Task AsksAtOnce_CannotPassTheLimitOfTwentyWaiting()
    {
        var connectionString = await fixture.CreateDatabaseAsync();
        var (courseId, _, studentId) = await QuestionData.SeedCourseAsync(connectionString);
        await using (var context = PostgresFixture.CreateDbContext(connectionString))
        {
            for (var i = 0; i < CourseQuestion.MaxWaitingPerStudent - 1; i++)
            {
                QuestionData.AddQuestion(context, courseId, studentId, ContentData.Now.AddMinutes(i));
            }

            await context.SaveChangesAsync();
        }

        var results = await Task.WhenAll(Enumerable.Range(0, 5).Select(async i =>
        {
            await using var context = PostgresFixture.CreateDbContext(connectionString);
            return await new QuestionData.Handlers(context, studentId, "Student").AskAsync(courseId, $"Ask {i}");
        }));

        Assert.Single(results, result => result.Succeeded);
        Assert.Equal(4, results.Count(result => result.Error == AskQuestionError.TooManyWaiting));
        await using var verify = PostgresFixture.CreateDbContext(connectionString);
        Assert.Equal(20, await verify.CourseQuestions.CountAsync());
        Assert.Equal(20, await verify.CourseQuestionMessages.CountAsync());
    }

    [Fact]
    public async Task RepliesAtOnce_AreAllKept()
    {
        var connectionString = await fixture.CreateDatabaseAsync();
        var (courseId, teacherId, studentId) = await QuestionData.SeedCourseAsync(connectionString);
        Guid questionId;
        await using (var context = PostgresFixture.CreateDbContext(connectionString))
        {
            questionId = QuestionData.AddQuestion(context, courseId, studentId, ContentData.Now).Id;
            await context.SaveChangesAsync();
        }

        var results = await Task.WhenAll(Enumerable.Range(0, 5).Select(async i =>
        {
            await using var context = PostgresFixture.CreateDbContext(connectionString);
            return await new QuestionData.Handlers(context, teacherId, "Teacher")
                .ReplyAsync(courseId, questionId, $"Reply {i}");
        }));

        Assert.All(results, result => Assert.True(result.Succeeded));
        await using var verify = PostgresFixture.CreateDbContext(connectionString);
        var question = await verify.CourseQuestions.SingleAsync();
        var messages = await verify.CourseQuestionMessages.OrderBy(m => m.SentAt).ToListAsync();
        Assert.Equal(6, question.MessageCount);
        Assert.Equal(6, messages.Select(m => m.SentAt).Distinct().Count());
        Assert.Equal(messages[^1].Id, question.LastMessageId);
    }

    [Fact]
    public async Task FollowUpsAndRepliesAtOnce_AreAllKept_AndTheLastOneDecidesTheStatus()
    {
        var connectionString = await fixture.CreateDatabaseAsync();
        var (courseId, teacherId, studentId) = await QuestionData.SeedCourseAsync(connectionString);
        Guid questionId;
        await using (var context = PostgresFixture.CreateDbContext(connectionString))
        {
            questionId = QuestionData.AddQuestion(context, courseId, studentId, ContentData.Now).Id;
            await context.SaveChangesAsync();
        }

        var results = await Task.WhenAll(Enumerable.Range(0, 6).Select(async i =>
        {
            await using var context = PostgresFixture.CreateDbContext(connectionString);
            return i % 2 == 0
                ? (await new QuestionData.Handlers(context, studentId, "Student")
                    .FollowUpAsync(courseId, questionId, $"Follow-up {i}")).Succeeded
                : (await new QuestionData.Handlers(context, teacherId, "Teacher")
                    .ReplyAsync(courseId, questionId, $"Reply {i}")).Succeeded;
        }));

        Assert.All(results, Assert.True);
        await using var verify = PostgresFixture.CreateDbContext(connectionString);
        var question = await verify.CourseQuestions.SingleAsync();
        var messages = await verify.CourseQuestionMessages.OrderBy(m => m.SentAt).ToListAsync();
        Assert.Equal(7, messages.Count);
        Assert.Equal(7, messages.Select(m => m.SentAt).Distinct().Count());
        Assert.Equal(messages[^1].Id, question.LastMessageId);
        Assert.Equal(messages[^1].IsReply ? QuestionStatus.Answered : QuestionStatus.Waiting, question.Status);
    }

    [Fact]
    public async Task AReplyAndADeleteAtOnce_EndInExactlyOneOfTheTwo()
    {
        var connectionString = await fixture.CreateDatabaseAsync();
        var (courseId, teacherId, studentId) = await QuestionData.SeedCourseAsync(connectionString);

        for (var round = 0; round < 10; round++)
        {
            Guid questionId;
            await using (var context = PostgresFixture.CreateDbContext(connectionString))
            {
                questionId = QuestionData.AddQuestion(context, courseId, studentId, ContentData.Now).Id;
                await context.SaveChangesAsync();
            }

            await using var teacherContext = PostgresFixture.CreateDbContext(connectionString);
            await using var studentContext = PostgresFixture.CreateDbContext(connectionString);
            var replying = new QuestionData.Handlers(teacherContext, teacherId, "Teacher")
                .ReplyAsync(courseId, questionId, "Because.");
            var deleting = new QuestionData.Handlers(studentContext, studentId, "Student")
                .DeleteAsync(courseId, questionId);
            await Task.WhenAll(replying, deleting);
            var reply = await replying;
            var delete = await deleting;

            await using var verify = PostgresFixture.CreateDbContext(connectionString);
            var messages = await verify.CourseQuestionMessages.CountAsync(m => m.QuestionId == questionId);
            if (delete.Succeeded)
            {
                Assert.Equal(SendReplyError.NotFound, reply.Error);
                Assert.Equal(0, messages);
            }
            else
            {
                Assert.Equal(DeleteQuestionError.HasReply, delete.Error);
                Assert.True(reply.Succeeded);
                Assert.Equal(2, messages);
            }
        }
    }
}
