using EducationPlatform.Domain.Entities;

namespace EducationPlatform.UnitTests.Domain.Entities;

public sealed class CourseFaqItemTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 6, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Create_ValidInput_TrimsAndSetsTimes()
    {
        var item = CourseFaqItem.Create(Guid.NewGuid(), Guid.NewGuid(), "  Where?  ", "  Here.  ", 3, Now);

        Assert.Equal("Where?", item.Question);
        Assert.Equal("Here.", item.Answer);
        Assert.Equal(3, item.SortOrder);
        Assert.Equal(Now, item.CreatedAt);
        Assert.Equal(Now, item.UpdatedAt);
    }

    [Theory]
    [InlineData("", "Answer")]
    [InlineData("  ", "Answer")]
    [InlineData("Question", "")]
    [InlineData("Question", "   ")]
    public void Create_EmptyText_Throws(string question, string answer) =>
        Assert.Throws<ArgumentException>(() =>
            CourseFaqItem.Create(Guid.NewGuid(), Guid.NewGuid(), question, answer, 0, Now));

    [Fact]
    public void Create_TooLongText_Throws()
    {
        Assert.Throws<ArgumentException>(() => CourseFaqItem.Create(
            Guid.NewGuid(), Guid.NewGuid(), new string('q', CourseFaqItem.MaxQuestionLength + 1), "A", 0, Now));
        Assert.Throws<ArgumentException>(() => CourseFaqItem.Create(
            Guid.NewGuid(), Guid.NewGuid(), "Q", new string('a', CourseFaqItem.MaxAnswerLength + 1), 0, Now));
    }

    [Fact]
    public void Create_MaxLengths_AreAllowed()
    {
        var item = CourseFaqItem.Create(
            Guid.NewGuid(),
            Guid.NewGuid(),
            new string('q', CourseFaqItem.MaxQuestionLength),
            new string('a', CourseFaqItem.MaxAnswerLength),
            0,
            Now);

        Assert.Equal(CourseFaqItem.MaxQuestionLength, item.Question.Length);
    }

    [Fact]
    public void Create_InvalidIdsOrOrder_Throw()
    {
        Assert.Throws<ArgumentException>(() => CourseFaqItem.Create(Guid.Empty, Guid.NewGuid(), "Q", "A", 0, Now));
        Assert.Throws<ArgumentException>(() => CourseFaqItem.Create(Guid.NewGuid(), Guid.Empty, "Q", "A", 0, Now));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            CourseFaqItem.Create(Guid.NewGuid(), Guid.NewGuid(), "Q", "A", -1, Now));
    }

    [Fact]
    public void Update_ChangesTextAndUpdatedAt()
    {
        var item = CourseFaqItem.Create(Guid.NewGuid(), Guid.NewGuid(), "Q", "A", 0, Now);

        item.Update("New?", "New.", Now.AddHours(1));

        Assert.Equal("New?", item.Question);
        Assert.Equal("New.", item.Answer);
        Assert.Equal(Now, item.CreatedAt);
        Assert.Equal(Now.AddHours(1), item.UpdatedAt);
    }

    [Fact]
    public void MoveTo_ChangesOrderAndUpdatedAt()
    {
        var item = CourseFaqItem.Create(Guid.NewGuid(), Guid.NewGuid(), "Q", "A", 0, Now);

        item.MoveTo(5, Now.AddHours(1));

        Assert.Equal(5, item.SortOrder);
        Assert.Equal(Now.AddHours(1), item.UpdatedAt);
        Assert.Throws<ArgumentOutOfRangeException>(() => item.MoveTo(-1, Now));
    }
}
