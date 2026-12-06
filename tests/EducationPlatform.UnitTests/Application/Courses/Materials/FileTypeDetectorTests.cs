using EducationPlatform.Application.Courses.Materials;

namespace EducationPlatform.UnitTests.Application.Courses.Materials;

/// <summary>Spec 012 FR-003, research R4.</summary>
public sealed class FileTypeDetectorTests
{
    public static TheoryData<string, byte[]> Matching() => new()
    {
        { "notes.pdf", FileSamples.Pdf() },
        { "chart.png", FileSamples.Png() },
        { "photo.jpg", FileSamples.Jpeg() },
        { "photo.JPEG", FileSamples.Jpeg() },
        { "anim.gif", FileSamples.Gif() },
        { "image.webp", FileSamples.Webp() },
        { "old.doc", FileSamples.Ole2() },
        { "old.xls", FileSamples.Ole2() },
        { "old.ppt", FileSamples.Ole2() },
        { "report.docx", FileSamples.Ooxml("word/") },
        { "table.xlsx", FileSamples.Ooxml("xl/") },
        { "slides.pptx", FileSamples.Ooxml("ppt/") }
    };

    [Theory]
    [MemberData(nameof(Matching))]
    public void Check_MatchingContent_IsOk(string fileName, byte[] content) =>
        Assert.Equal(FileTypeCheck.Ok, FileTypeDetector.Check(new MemoryStream(content), fileName));

    public static TheoryData<string, byte[]> Mismatching() => new()
    {
        { "renamed.pdf", FileSamples.Exe() },
        { "renamed.png", FileSamples.Exe() },
        { "photo.png", FileSamples.Jpeg() },
        { "notes.pdf", FileSamples.Png() },
        { "image.webp", FileSamples.Pdf() },
        { "old.doc", FileSamples.Pdf() },
        { "archive.docx", FileSamples.Zip() },
        { "report.docx", FileSamples.Ooxml("xl/") },
        { "table.xlsx", FileSamples.Ooxml("word/") },
        { "report.docx", FileSamples.Ooxml("word/", withContentTypes: false) },
        { "macros.docx", FileSamples.Ooxml("word/", withMacros: true) },
        { "macros.xlsx", FileSamples.Ooxml("xl/", withMacros: true) },
        { "broken.docx", [0x50, 0x4B, 0x03, 0x04, 1, 2, 3, 4, 5, 6, 7, 8, 9] }
    };

    [Theory]
    [MemberData(nameof(Mismatching))]
    public void Check_MismatchingContent_IsContentMismatch(string fileName, byte[] content) =>
        Assert.Equal(FileTypeCheck.ContentMismatch, FileTypeDetector.Check(new MemoryStream(content), fileName));

    [Theory]
    [InlineData("report.pdf.exe")]
    [InlineData("script.svg")]
    [InlineData("macros.docm")]
    [InlineData("archive.zip")]
    [InlineData("noextension")]
    [InlineData("trailingdot.")]
    public void Check_ExtensionNotOnTheList_IsRefused(string fileName) =>
        Assert.Equal(
            FileTypeCheck.ExtensionNotAllowed,
            FileTypeDetector.Check(new MemoryStream(FileSamples.Pdf()), fileName));

    [Fact]
    public void Check_EmptyStream_IsEmptyFile() =>
        Assert.Equal(FileTypeCheck.EmptyFile, FileTypeDetector.Check(new MemoryStream(), "notes.pdf"));

    [Fact]
    public void Check_LeavesTheStreamAtTheStart()
    {
        var stream = new MemoryStream(FileSamples.Ooxml("word/"));

        FileTypeDetector.Check(stream, "report.docx");

        Assert.Equal(0, stream.Position);
    }

    [Theory]
    [InlineData("Report.PDF", "pdf")]
    [InlineData("report.pdf.exe", "exe")]
    [InlineData("noextension", null)]
    public void GetExtension_ReturnsTheLastOneLowerCase(string fileName, string? expected) =>
        Assert.Equal(expected, FileTypeDetector.GetExtension(fileName));

    [Fact]
    public void ContentTypeFor_IsTheCanonicalType() =>
        Assert.Equal(
            "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            FileTypeDetector.ContentTypeFor("docx"));
}
