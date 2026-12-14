using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;

namespace EducationPlatform.UnitTests.Domain.Entities;

/// <summary>029 data-model.md "QuestionSource".</summary>
public sealed class QuestionSourceTests
{
    private readonly Guid itemId = Guid.NewGuid();

    [Fact]
    public void Recording_KeepsTheOptionalTime()
    {
        var withTime = QuestionSource.ForRecording(itemId, " Week 3 ", 760);

        Assert.Equal(QuestionSourceKind.Recording, withTime.Kind);
        Assert.Equal(itemId, withTime.ItemId);
        Assert.Equal("Week 3", withTime.Title);
        Assert.Equal(760, withTime.TimeSeconds);
        Assert.Null(withTime.ClassroomId);
        Assert.Null(withTime.SenderName);
        Assert.Null(withTime.Excerpt);
        Assert.Null(QuestionSource.ForRecording(itemId, "Week 3", null).TimeSeconds);
        Assert.Equal(0, QuestionSource.ForRecording(itemId, "Week 3", 0).TimeSeconds);
    }

    [Fact]
    public void DocumentAndFaq_KeepOnlyTheName()
    {
        var document = QuestionSource.ForDocument(itemId, "Slides");
        var faq = QuestionSource.ForFaq(itemId, "Where?");

        Assert.Equal((QuestionSourceKind.Document, "Slides"), (document.Kind, document.Title));
        Assert.Equal((QuestionSourceKind.Faq, "Where?"), (faq.Kind, faq.Title));
        Assert.Null(document.TimeSeconds);
        Assert.Null(faq.ClassroomId);
    }

    [Fact]
    public void ChatMessage_KeepsChatSenderAndExcerpt()
    {
        var classroomId = Guid.NewGuid();

        var source = QuestionSource.ForChatMessage(itemId, classroomId, "Week 3", "Ana", new string('x', 150));

        Assert.Equal(QuestionSourceKind.ChatMessage, source.Kind);
        Assert.Equal(classroomId, source.ClassroomId);
        Assert.Equal("Ana", source.SenderName);
        Assert.Equal(new string('x', 100), source.Excerpt);
        Assert.Null(source.TimeSeconds);
    }

    [Fact]
    public void Cutting_NeverSplitsACharacterPair()
    {
        var source = QuestionSource.ForFaq(itemId, new string('x', 299) + "😀 and more");

        Assert.Equal(new string('x', 299), source.Title);
    }

    [Fact]
    public void BadInput_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => QuestionSource.ForRecording(itemId, "Week 3", -1));
        Assert.Throws<ArgumentException>(() => QuestionSource.ForDocument(Guid.Empty, "Slides"));
        Assert.Throws<ArgumentException>(() => QuestionSource.ForFaq(itemId, " "));
        Assert.Throws<ArgumentException>(
            () => QuestionSource.ForChatMessage(itemId, Guid.Empty, "Week 3", "Ana", "Hi"));
    }
}
