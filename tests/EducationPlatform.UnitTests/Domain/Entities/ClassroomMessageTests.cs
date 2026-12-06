using EducationPlatform.Domain.Entities;

namespace EducationPlatform.UnitTests.Domain.Entities;

public sealed class ClassroomMessageTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Create_TrimsTheNameAndContent()
    {
        var classroomId = Guid.NewGuid();
        var senderId = Guid.NewGuid();

        var message = ClassroomMessage.Create(classroomId, senderId, "  Sam  ", "  Hello  ", Now);

        Assert.NotEqual(Guid.Empty, message.Id);
        Assert.Equal(classroomId, message.ClassroomId);
        Assert.Equal(senderId, message.SenderId);
        Assert.Equal("Sam", message.SenderDisplayName);
        Assert.Equal("Hello", message.Content);
        Assert.Equal(Now, message.SentAt);
    }

    [Fact]
    public void Create_2000CharactersAfterTrimming_IsAllowed()
    {
        var message = ClassroomMessage.Create(Guid.NewGuid(), Guid.NewGuid(), "Sam", $" {new string('a', 2000)} ", Now);

        Assert.Equal(2000, message.Content.Length);
    }

    [Fact]
    public void Create_Over2000Characters_Throws()
    {
        Assert.Throws<ArgumentException>(
            () => ClassroomMessage.Create(Guid.NewGuid(), Guid.NewGuid(), "Sam", new string('a', 2001), Now));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_BlankContentOrName_Throws(string blank)
    {
        Assert.ThrowsAny<ArgumentException>(() => ClassroomMessage.Create(Guid.NewGuid(), Guid.NewGuid(), "Sam", blank, Now));
        Assert.ThrowsAny<ArgumentException>(() => ClassroomMessage.Create(Guid.NewGuid(), Guid.NewGuid(), blank, "Hi", Now));
    }

    [Fact]
    public void Create_EmptyIds_Throw()
    {
        Assert.Throws<ArgumentException>(() => ClassroomMessage.Create(Guid.Empty, Guid.NewGuid(), "Sam", "Hi", Now));
        Assert.Throws<ArgumentException>(() => ClassroomMessage.Create(Guid.NewGuid(), Guid.Empty, "Sam", "Hi", Now));
        Assert.Throws<ArgumentException>(() => ClassroomMessage.Create(Guid.NewGuid(), Guid.NewGuid(), "Sam", "Hi", Now, Guid.Empty));
    }

    // 017 data-model.md ClassroomMessage.Content and ClassroomMessage.SharedMaterialId.
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_MaterialWithoutText_IsAllowed(string? content)
    {
        var materialId = Guid.NewGuid();

        var message = ClassroomMessage.Create(Guid.NewGuid(), Guid.NewGuid(), "Sam", content, Now, materialId);

        Assert.Equal(string.Empty, message.Content);
        Assert.Equal(materialId, message.SharedMaterialId);
    }

    [Fact]
    public void Create_TextOnly_HasNoMaterial()
    {
        var message = ClassroomMessage.Create(Guid.NewGuid(), Guid.NewGuid(), "Sam", "Hello", Now);

        Assert.Null(message.SharedMaterialId);
    }

    [Fact]
    public void Create_TextAndMaterial_KeepsBoth()
    {
        var materialId = Guid.NewGuid();

        var message = ClassroomMessage.Create(Guid.NewGuid(), Guid.NewGuid(), "Sam", " Read this ", Now, materialId);

        Assert.Equal("Read this", message.Content);
        Assert.Equal(materialId, message.SharedMaterialId);
    }

    [Fact]
    public void Create_NeitherTextNorMaterial_Throws()
    {
        Assert.Throws<ArgumentException>(() => ClassroomMessage.Create(Guid.NewGuid(), Guid.NewGuid(), "Sam", null, Now));
    }

    [Fact]
    public void Create_MaterialWithTextOver2000Characters_StillThrows()
    {
        Assert.Throws<ArgumentException>(
            () => ClassroomMessage.Create(Guid.NewGuid(), Guid.NewGuid(), "Sam", new string('a', 2001), Now, Guid.NewGuid()));
    }
}
