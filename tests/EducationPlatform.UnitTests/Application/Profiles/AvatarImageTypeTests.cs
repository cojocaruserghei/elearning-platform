using EducationPlatform.Application.Profiles.Services;
using EducationPlatform.UnitTests.Application.Courses.Materials;

namespace EducationPlatform.UnitTests.Application.Profiles;

/// <summary>014 FR-006, research R2: extension and magic bytes must agree.</summary>
public sealed class AvatarImageTypeTests
{
    public static TheoryData<string, byte[], AvatarImageKind> Matching => new()
    {
        { "me.jpg", FileSamples.Jpeg(), AvatarImageKind.Jpeg },
        { "me.JPEG", FileSamples.Jpeg(), AvatarImageKind.Jpeg },
        { "me.png", FileSamples.Png(), AvatarImageKind.Png },
        { "me.webp", FileSamples.Webp(), AvatarImageKind.Webp }
    };

    [Theory]
    [MemberData(nameof(Matching))]
    public void MatchingContent_IsAccepted(string fileName, byte[] content, AvatarImageKind kind)
    {
        var (check, detected) = AvatarImageType.Check(new MemoryStream(content), fileName);

        Assert.Equal(AvatarTypeCheck.Ok, check);
        Assert.Equal(kind, detected);
    }

    [Fact]
    public void TextNamedPng_IsAContentMismatch()
    {
        var (check, kind) = AvatarImageType.Check(new MemoryStream("not a picture at all"u8.ToArray()), "me.png");

        Assert.Equal(AvatarTypeCheck.ContentMismatch, check);
        Assert.Null(kind);
    }

    [Fact]
    public void PngNamedJpg_IsAContentMismatch() =>
        Assert.Equal(AvatarTypeCheck.ContentMismatch, AvatarImageType.Check(new MemoryStream(FileSamples.Png()), "me.jpg").Check);

    [Theory]
    [InlineData("me.gif")]
    [InlineData("me.pdf")]
    [InlineData("me")]
    public void OtherExtensions_AreNotAllowed(string fileName) =>
        Assert.Equal(AvatarTypeCheck.TypeNotAllowed, AvatarImageType.Check(new MemoryStream(FileSamples.Gif()), fileName).Check);

    [Fact]
    public void EmptyFile_IsEmpty() =>
        Assert.Equal(AvatarTypeCheck.EmptyFile, AvatarImageType.Check(new MemoryStream(), "me.png").Check);

    [Fact]
    public void Sniff_FindsTheFormat_AndRewinds()
    {
        var content = new MemoryStream(FileSamples.Webp());

        Assert.Equal(AvatarImageKind.Webp, AvatarImageType.Sniff(content));
        Assert.Equal(0, content.Position);
        Assert.Null(AvatarImageType.Sniff(new MemoryStream(FileSamples.Pdf())));
    }

    [Fact]
    public void ContentTypes_AreTheImageTypes()
    {
        Assert.Equal("image/jpeg", AvatarImageType.ContentTypeOf(AvatarImageKind.Jpeg));
        Assert.Equal("image/png", AvatarImageType.ContentTypeOf(AvatarImageKind.Png));
        Assert.Equal("image/webp", AvatarImageType.ContentTypeOf(AvatarImageKind.Webp));
    }
}
