using System.Reflection;
using System.Text.Json;
using EducationPlatform.Application.Common.Email;
using EducationPlatform.Application.Notifications.Emails;
using EducationPlatform.Infrastructure.Email;
using Microsoft.Extensions.Options;

namespace EducationPlatform.UnitTests.Infrastructure.Email;

/// <summary>
/// SC-003: every email type has a subject, HTML and text template in en, ro and ru, and each renders
/// with a sample model built from the record's constructor.
/// </summary>
public sealed class EmailTemplateSetTests
{
    private const string UnsafeText = "<b>Sample</b>";

    private static readonly EmailTemplateCatalog Catalog = new();

    public static TheoryData<string, string> TemplatesAndLanguages()
    {
        var data = new TheoryData<string, string>();
        foreach (var template in EmailTemplateCatalog.FindMessageTypes(typeof(IEmailMessage).Assembly).Keys)
        {
            foreach (var language in EmailLanguages.All)
            {
                data.Add(template, language);
            }
        }

        return data;
    }

    [Fact]
    public void Catalog_FindsTheMessageTypesAndNoMissingFile()
    {
        Assert.Contains("TestEmail", Catalog.MessageTypes.Keys);
        Assert.Contains("DailyDigest", Catalog.MessageTypes.Keys);
        Assert.Contains("SessionScheduled", Catalog.MessageTypes.Keys);
        Assert.Contains("SessionRescheduled", Catalog.MessageTypes.Keys);
        Assert.Contains("SessionCancelled", Catalog.MessageTypes.Keys);
        Assert.Contains("MaterialAdded", Catalog.MessageTypes.Keys);
        Assert.Contains("MaterialRejected", Catalog.MessageTypes.Keys);
        Assert.Contains("FaqUpdated", Catalog.MessageTypes.Keys);
        Assert.Contains("CourseInvitation", Catalog.MessageTypes.Keys);
        Assert.Contains("StudentEnrolled", Catalog.MessageTypes.Keys);
        Assert.Contains("StudentQuestion", Catalog.MessageTypes.Keys);
        Assert.Contains("QuestionAnswered", Catalog.MessageTypes.Keys);
        Assert.Empty(Catalog.FindMissing());
    }

    [Theory]
    [MemberData(nameof(TemplatesAndLanguages))]
    public void Template_ExistsAndRendersWithASampleModel(string template, string language)
    {
        foreach (var part in new[] { EmailTemplateCatalog.Subject, EmailTemplateCatalog.Html, EmailTemplateCatalog.Text })
        {
            Assert.False(
                string.IsNullOrWhiteSpace(Catalog.GetSource(EmailTemplateCatalog.BodyKey(template, language, part))),
                $"{template}/{language}.{part} is missing or empty.");
        }

        var model = SampleModel(Catalog.MessageTypes[template]);
        var json = JsonSerializer.Serialize(model, model.GetType(), EfEmailOutbox.ModelJsonOptions);

        var rendered = Renderer().Render(template, language, json, "https://app.example.com/unsubscribe?t=1");

        Assert.False(string.IsNullOrWhiteSpace(rendered.Subject));
        Assert.DoesNotContain('\n', rendered.Subject);
        Assert.DoesNotContain('\r', rendered.Subject);
        Assert.DoesNotContain(UnsafeText, rendered.Html);
        Assert.Contains("&lt;b&gt;Sample&lt;/b&gt;", rendered.Html);
        Assert.Contains(UnsafeText, rendered.Text);
        Assert.Contains("https://app.example.com/unsubscribe?t=1", rendered.Text);
        Assert.Contains("<html lang=\"" + language + "\">", rendered.Html);
    }

    [Theory]
    [InlineData("en", "You teach today", "Your sessions today")]
    [InlineData("ro", "Predați astăzi", "Sesiunile dvs. de astăzi")]
    [InlineData("ru", "Вы ведёте сегодня", "Ваши занятия сегодня")]
    public void DailyDigest_ShowsBothSections_WithTimesInUtc(string language, string teaching, string attending)
    {
        var course = Guid.Parse("0195f0a0-0000-7000-8000-000000000001");
        var model = new DailyDigestEmail(
            "Ana",
            "2026-12-05",
            [new DigestEmailItem(course, "Algebra", "Lesson 1", "09:00", "10:00")],
            [new DigestEmailItem(course, "Physics", "Lab", "13:30", "15:00")]);
        var json = JsonSerializer.Serialize(model, EfEmailOutbox.ModelJsonOptions);

        var rendered = Renderer().Render("DailyDigest", language, json, "https://app.example.com/unsubscribe?t=1");

        foreach (var body in new[] { rendered.Html, rendered.Text })
        {
            Assert.Contains(teaching, body);
            Assert.Contains(attending, body);
            Assert.Contains("09:00–10:00 UTC", body);
            Assert.Contains("13:30–15:00 UTC", body);
            Assert.Contains($"https://app.example.com/courses/{course}?tab=sessions", body);
        }

        Assert.Contains("2026-12-05", rendered.Subject);
    }

    [Fact]
    public void DailyDigest_WithOnlyTeaching_LeavesTheOtherSectionOut()
    {
        var model = new DailyDigestEmail(
            "Ana", "2026-12-05", [new DigestEmailItem(Guid.Empty, "Algebra", "Lesson 1", "09:00", "10:00")], []);
        var json = JsonSerializer.Serialize(model, EfEmailOutbox.ModelJsonOptions);

        var rendered = Renderer().Render("DailyDigest", "en", json, null);

        Assert.Contains("You teach today", rendered.Html);
        Assert.DoesNotContain("Your sessions today", rendered.Html);
    }

    [Theory]
    [InlineData("en", 1, false, "Ana enrolled in Algebra.")]
    [InlineData("en", 1, true, "Ana accepted your invitation to Algebra.")]
    [InlineData("en", 2, false, "Ana and 1 other student enrolled in Algebra.")]
    [InlineData("en", 5, true, "Ana and 4 other students enrolled in Algebra.")]
    [InlineData("ro", 1, false, "Ana s-a înscris la cursul Algebra.")]
    [InlineData("ro", 1, true, "Ana a acceptat invitația dvs. la cursul Algebra.")]
    [InlineData("ro", 2, false, "Ana și încă un student s-au înscris la cursul Algebra.")]
    [InlineData("ro", 5, false, "Ana și alți studenți (încă 4) s-au înscris la cursul Algebra.")]
    [InlineData("ru", 1, false, "Новый студент на курсе Algebra: Ana.")]
    [InlineData("ru", 1, true, "Приглашение на курс Algebra принято: Ana.")]
    [InlineData("ru", 5, false, "На курс Algebra записались новые студенты (5). Последний: Ana.")]
    public void StudentEnrolled_UsesTheRightWording_AndLinksToTheStudents(
        string language, int count, bool viaInvitation, string sentence)
    {
        var course = Guid.Parse("0195f0a0-0000-7000-8000-000000000002");
        var json = JsonSerializer.Serialize(
            new StudentEnrolledEmail("Maria", course, "Algebra", count, "Ana", viaInvitation),
            EfEmailOutbox.ModelJsonOptions);

        var rendered = Renderer().Render("StudentEnrolled", language, json, null);

        foreach (var body in new[] { rendered.Html, rendered.Text })
        {
            Assert.Contains(sentence, body);
            Assert.Contains($"https://app.example.com/courses/{course}?tab=students", body);
        }
    }

    [Theory]
    [InlineData("en", "A student enrolled in Algebra.")]
    [InlineData("ro", "Un student s-a înscris la cursul Algebra.")]
    [InlineData("ru", "Новый студент на курсе Algebra: Студент.")]
    public void StudentEnrolled_WithoutAName_SaysAStudent(string language, string sentence)
    {
        var json = JsonSerializer.Serialize(
            new StudentEnrolledEmail("Maria", Guid.Empty, "Algebra", 1, "", false),
            EfEmailOutbox.ModelJsonOptions);

        var rendered = Renderer().Render("StudentEnrolled", language, json, null);

        Assert.Contains(sentence, rendered.Text);
        Assert.DoesNotContain("  ", rendered.Subject);
    }

    [Theory]
    [InlineData("en", 1, false, "Ana", "Ana asked a question in Algebra")]
    [InlineData("en", 1, true, "Ana", "Ana wrote back in Algebra")]
    [InlineData("en", 1, false, "", "A student asked a question in Algebra")]
    [InlineData("en", 3, true, "Ana", "3 new messages from students in Algebra")]
    [InlineData("ro", 1, false, "Ana", "Ana a pus o întrebare la cursul Algebra")]
    [InlineData("ro", 1, true, "", "Un student a scris din nou la cursul Algebra")]
    [InlineData("ro", 3, false, "Ana", "3 mesaje noi de la studenți la cursul Algebra")]
    [InlineData("ro", 20, false, "Ana", "20 de mesaje noi de la studenți la cursul Algebra")]
    [InlineData("ro", 101, false, "Ana", "101 mesaje noi de la studenți la cursul Algebra")]
    [InlineData("ru", 1, false, "Ana", "Новый вопрос на курсе Algebra: Ana")]
    [InlineData("ru", 1, true, "", "Новое сообщение на курсе Algebra: Студент")]
    [InlineData("ru", 3, false, "Ana", "3 новых сообщения от студентов на курсе Algebra")]
    [InlineData("ru", 5, false, "Ana", "5 новых сообщений от студентов на курсе Algebra")]
    [InlineData("ru", 12, false, "Ana", "12 новых сообщений от студентов на курсе Algebra")]
    [InlineData("ru", 21, false, "Ana", "21 новое сообщение от студентов на курсе Algebra")]
    public void StudentQuestion_SaysTheSameInSubjectAndBody_AndLinksToTheQuestion(
        string language, int count, bool isFollowUp, string student, string sentence)
    {
        var course = Guid.Parse("0195f0a0-0000-7000-8000-000000000003");
        var question = Guid.Parse("0195f0a0-0000-7000-8000-000000000004");

        AssertQuestionEmail(
            new StudentQuestionEmail("Maria", course, "Algebra", count, student, isFollowUp, question),
            "StudentQuestion",
            language,
            sentence,
            $"https://app.example.com/courses/{course}?tab=questions&question={question}");
    }

    [Theory]
    [InlineData("en", 1, "Your question in Algebra was answered")]
    [InlineData("en", 3, "3 new replies to your question in Algebra")]
    [InlineData("ro", 1, "Ați primit un răspuns la întrebarea dvs. de la cursul Algebra")]
    [InlineData("ro", 3, "3 răspunsuri noi la întrebarea dvs. de la cursul Algebra")]
    [InlineData("ro", 20, "20 de răspunsuri noi la întrebarea dvs. de la cursul Algebra")]
    [InlineData("ru", 1, "На ваш вопрос на курсе Algebra ответили")]
    [InlineData("ru", 2, "2 новых ответа на ваш вопрос на курсе Algebra")]
    [InlineData("ru", 5, "5 новых ответов на ваш вопрос на курсе Algebra")]
    public void QuestionAnswered_SaysTheSameInSubjectAndBody_AndLinksToTheQuestion(
        string language, int count, string sentence)
    {
        var course = Guid.Parse("0195f0a0-0000-7000-8000-000000000003");
        var question = Guid.Parse("0195f0a0-0000-7000-8000-000000000004");

        AssertQuestionEmail(
            new QuestionAnsweredEmail("Ana", course, "Algebra", question, count),
            "QuestionAnswered",
            language,
            sentence,
            $"https://app.example.com/courses/{course}?tab=questions&question={question}");
    }

    private static void AssertQuestionEmail(object model, string template, string language, string sentence, string link)
    {
        var json = JsonSerializer.Serialize(model, model.GetType(), EfEmailOutbox.ModelJsonOptions);

        var rendered = Renderer().Render(template, language, json, null);

        Assert.Equal(sentence, rendered.Subject);
        Assert.Contains($"{sentence}.", rendered.Text);
        // The encoder writes a Cyrillic fallback name as character references.
        Assert.Contains($"{sentence}.", System.Net.WebUtility.HtmlDecode(rendered.Html));
        Assert.Contains(link, rendered.Text);
        Assert.Contains($"href=\"{link.Replace("&", "&amp;")}\"", rendered.Html);
    }

    private static EmailTemplateRenderer Renderer() =>
        new(Catalog, Options.Create(new EmailSettings { PublicBaseUrl = "https://app.example.com" }));

    // Builds the record from its widest public constructor, with a sample value per parameter type.
    private static object SampleModel(Type type)
    {
        var constructor = type.GetConstructors(BindingFlags.Public | BindingFlags.Instance)
            .OrderByDescending(c => c.GetParameters().Length)
            .First();

        var arguments = constructor.GetParameters().Select(p => SampleValue(p.ParameterType)).ToArray();
        return constructor.Invoke(arguments);
    }

    // A list parameter (IReadOnlyList<T>, ...) gets one sample item built the same way.
    private static Type? ListItemType(Type type) =>
        type.IsGenericType && type.GetGenericArguments() is [var item] &&
        typeof(IEnumerable<>).MakeGenericType(item).IsAssignableFrom(type)
            ? item
            : null;

    private static object SampleList(Type itemType)
    {
        var list = (System.Collections.IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(itemType))!;
        list.Add(itemType.IsClass && itemType != typeof(string) ? SampleModel(itemType) : SampleValue(itemType));
        return list;
    }

    private static object? SampleValue(Type type)
    {
        var underlying = Nullable.GetUnderlyingType(type) ?? type;

        return underlying switch
        {
            _ when underlying == typeof(string) => UnsafeText,
            _ when underlying == typeof(int) => 3,
            _ when underlying == typeof(long) => 3L,
            _ when underlying == typeof(decimal) => 3.5m,
            _ when underlying == typeof(bool) => true,
            _ when underlying == typeof(DateTimeOffset) => new DateTimeOffset(2026, 12, 5, 10, 0, 0, TimeSpan.Zero),
            _ when underlying == typeof(DateTime) => new DateTime(2026, 12, 5, 10, 0, 0, DateTimeKind.Utc),
            _ when underlying == typeof(DateOnly) => new DateOnly(2026, 12, 5),
            _ when underlying == typeof(Uri) => new Uri("https://app.example.com/sample"),
            _ when underlying == typeof(Guid) => Guid.Empty,
            _ when underlying.IsEnum => Enum.GetValues(underlying).GetValue(0),
            _ when ListItemType(underlying) is { } itemType => SampleList(itemType),
            _ => throw new NotSupportedException(
                $"Add a sample value for {underlying.Name} to {nameof(EmailTemplateSetTests)}.")
        };
    }
}
