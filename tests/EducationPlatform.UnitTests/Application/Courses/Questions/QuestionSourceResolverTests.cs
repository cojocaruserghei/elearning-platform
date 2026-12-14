using EducationPlatform.Application.Courses.Questions.Models;
using EducationPlatform.Application.Courses.Questions.Services;
using EducationPlatform.Application.LiveClassrooms.Access;
using EducationPlatform.Application.LiveClassrooms.DTO;
using EducationPlatform.Application.Recordings.Models;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using EducationPlatform.UnitTests.Application.Courses.Materials;
using Moq;

namespace EducationPlatform.UnitTests.Application.Courses.Questions;

/// <summary>029 US3, FR-003 to FR-006, research R7.</summary>
public sealed class QuestionSourceResolverTests
{
    private static readonly DateTimeOffset Now = QuestionTestKit.Now;

    private readonly QuestionTestKit kit = new();

    [Theory]
    [InlineData(null)]
    [InlineData(0)]
    [InlineData(90)]
    [InlineData(600)]
    public async Task Recording_KeepsTheSessionTitleAndTime(int? time)
    {
        var recording = Recording(kit.Course.Id);

        var source = await ResolveAsync(QuestionSourceKind.Recording, recording.Id, time);

        Assert.Equal((QuestionSourceKind.Recording, recording.Id, "Week 3", time), (
            source.Kind,
            source.ItemId,
            source.Title,
            source.TimeSeconds));
    }

    [Fact]
    public async Task Recording_TimeAfterTheEnd_IsRefused()
    {
        var recording = Recording(kit.Course.Id);

        await AssertRefusedAsync(
            QuestionSourceKind.Recording, recording.Id, QuestionSourceError.InvalidSourceTime, time: 601);
    }

    [Fact]
    public async Task Recording_OfAnotherCourse_OrNotReady_OrDeleted_IsRefused()
    {
        var deleted = Recording(kit.Course.Id);
        deleted.Delete(Now);

        await AssertRefusedAsync(QuestionSourceKind.Recording, Recording(Guid.NewGuid()).Id);
        await AssertRefusedAsync(QuestionSourceKind.Recording, Recording(kit.Course.Id, ready: false).Id);
        await AssertRefusedAsync(QuestionSourceKind.Recording, deleted.Id);
    }

    [Theory]
    [InlineData("Slides", "Slides")]
    [InlineData(null, "week1.pdf")]
    public async Task Document_KeepsItsDisplayName(string? title, string expected)
    {
        var material = Material(ScanStatus.Clean, title);

        var source = await ResolveAsync(QuestionSourceKind.Document, material.Id);

        Assert.Equal((QuestionSourceKind.Document, material.Id, expected), (source.Kind, source.ItemId, source.Title));
    }

    [Theory]
    [InlineData(ScanStatus.Pending)]
    [InlineData(ScanStatus.Infected)]
    public async Task Document_ThatIsNotClean_IsRefused(ScanStatus status)
    {
        await AssertRefusedAsync(QuestionSourceKind.Document, Material(status).Id);
    }

    [Fact]
    public async Task Faq_KeepsTheQuestion()
    {
        var item = CourseFaqItem.Create(Guid.NewGuid(), kit.Course.Id, "Where?", "Here.", 0, Now);
        kit.Faq
            .Setup(x => x.GetByIdAsync(kit.Course.Id, item.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(item);

        var source = await ResolveAsync(QuestionSourceKind.Faq, item.Id);

        Assert.Equal((QuestionSourceKind.Faq, item.Id, "Where?"), (source.Kind, source.ItemId, source.Title));
    }

    [Theory]
    [InlineData(QuestionSourceKind.Recording)]
    [InlineData(QuestionSourceKind.Document)]
    [InlineData(QuestionSourceKind.Faq)]
    [InlineData(QuestionSourceKind.ChatMessage)]
    public async Task MissingItem_IsRefused(QuestionSourceKind kind)
    {
        // The document and FAQ repositories look only in the course, so another course's item is missing too.
        await AssertRefusedAsync(kind, Guid.NewGuid());
    }

    [Fact]
    public async Task ChatMessage_KeepsTheSessionSenderAndStart()
    {
        var message = ChatMessage(new string('a', 150));

        var source = await ResolveAsync(QuestionSourceKind.ChatMessage, message.Id);

        Assert.Equal(QuestionSourceKind.ChatMessage, source.Kind);
        Assert.Equal((message.Id, message.ClassroomId), (source.ItemId, source.ClassroomId));
        Assert.Equal(("Week 3", "Ana", new string('a', 100)), (source.Title, source.SenderName, source.Excerpt));
    }

    [Fact]
    public async Task ChatMessage_WithOnlyADocument_KeepsTheDocumentsName_WhileItExists()
    {
        var materialId = Guid.NewGuid();
        var message = ChatMessage(null, materialId);
        kit.ChatMessages
            .Setup(x => x.GetSharedMaterialCardsAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, SharedMaterialCard>
            {
                [materialId] = new(materialId, "week1.pdf", "application/pdf", 10, "Clean")
            });

        Assert.Equal("week1.pdf", (await ResolveAsync(QuestionSourceKind.ChatMessage, message.Id)).Excerpt);

        kit.ChatMessages
            .Setup(x => x.GetSharedMaterialCardsAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, SharedMaterialCard>());
        await AssertRefusedAsync(QuestionSourceKind.ChatMessage, message.Id);
    }

    [Fact]
    public async Task ChatMessage_OfAnotherCourse_IsRefused()
    {
        await AssertRefusedAsync(QuestionSourceKind.ChatMessage, ChatMessage("Hi", courseId: Guid.NewGuid()).Id);
    }

    [Fact]
    public async Task ChatMessage_WithoutChatAccess_IsRefused()
    {
        var message = ChatMessage("Hi");
        kit.ClassroomAccess
            .Setup(x => x.CheckAsync(message.ClassroomId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ClassroomAccessResult.Failure(ClassroomAccessError.Forbidden));

        await AssertRefusedAsync(QuestionSourceKind.ChatMessage, message.Id);
    }

    [Fact]
    public async Task ChatMessage_WhenRemovedFromTheChat_IsRefused()
    {
        var message = ChatMessage("Hi");
        kit.Blocks
            .Setup(x => x.IsBlockedAsync(message.ClassroomId, kit.StudentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        await AssertRefusedAsync(QuestionSourceKind.ChatMessage, message.Id);
    }

    private SessionRecording Recording(Guid courseId, bool ready = true)
    {
        var id = Guid.NewGuid();
        var sessionId = Guid.NewGuid();
        var recording = SessionRecording.Start(
            sessionId, id, $"recordings/{courseId}/{sessionId}/{id}/", "EG_1", Now.AddDays(-1));
        if (ready)
        {
            recording.Complete(recording.StorageKeyPrefix + "index.m3u8", 600, 1000, Now.AddHours(-20));
        }

        kit.Recordings
            .Setup(x => x.GetContextAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RecordingContext(recording, courseId, sessionId, "Week 3"));
        return recording;
    }

    private CourseMaterial Material(ScanStatus status, string? title = "Slides")
    {
        var material = ContentTestKit.Material(kit.Course.Id, status, title);
        kit.Materials
            .Setup(x => x.GetByIdAsync(kit.Course.Id, material.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(material);
        return material;
    }

    private ClassroomMessage ChatMessage(string? text, Guid? materialId = null, Guid? courseId = null)
    {
        var session = CourseSession.Create(
            courseId ?? kit.Course.Id, "Week 3", null, Now, Now.AddHours(1), Now.AddDays(-1));
        var classroom = LiveClassroom.Create(session.Id, Now);
        var message = ClassroomMessage.Create(classroom.Id, Guid.NewGuid(), "Ana", text, Now, materialId);

        kit.ChatMessages
            .Setup(x => x.GetByIdAsync(message.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(message);
        kit.ClassroomAccess
            .Setup(x => x.CheckAsync(classroom.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ClassroomAccessResult.Success(
                new ClassroomAccess(classroom, session, kit.Course, kit.StudentId, IsModerator: false)));
        return message;
    }

    private async Task<QuestionSource> ResolveAsync(QuestionSourceKind kind, Guid itemId, int? time = null)
    {
        var (source, error) = await kit.Sources.ResolveAsync(
            kit.Course.Id, new QuestionSourceChoice(kind, itemId, time), CancellationToken.None);

        Assert.Null(error);
        return source!;
    }

    private async Task AssertRefusedAsync(
        QuestionSourceKind kind,
        Guid itemId,
        QuestionSourceError expected = QuestionSourceError.InvalidSource,
        int? time = null)
    {
        var (source, error) = await kit.Sources.ResolveAsync(
            kit.Course.Id, new QuestionSourceChoice(kind, itemId, time), CancellationToken.None);

        Assert.Null(source);
        Assert.Equal(expected, error);
    }
}
