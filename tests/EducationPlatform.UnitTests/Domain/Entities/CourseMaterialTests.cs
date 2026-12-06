using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;

namespace EducationPlatform.UnitTests.Domain.Entities;

public sealed class CourseMaterialTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 6, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Create_ValidInput_IsPendingWithTrimmedText()
    {
        var material = Create(title: "  Week 1  ", description: "  Slides  ");

        Assert.Equal(ScanStatus.Pending, material.ScanStatus);
        Assert.Equal("Week 1", material.Title);
        Assert.Equal("Slides", material.Description);
        Assert.Equal("week1.pdf", material.FileName);
        Assert.Null(material.ScannedAt);
        Assert.True(material.CountsTowardQuota);
        Assert.Equal("Week 1", material.DisplayName);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_EmptyTitleAndDescription_BecomeNull(string? value)
    {
        var material = Create(title: value, description: value);

        Assert.Null(material.Title);
        Assert.Null(material.Description);
        Assert.Equal("week1.pdf", material.DisplayName);
    }

    [Fact]
    public void Create_TitleTooLong_Throws() =>
        Assert.Throws<ArgumentException>(() => Create(title: new string('a', CourseMaterial.MaxTitleLength + 1)));

    [Fact]
    public void Create_DescriptionTooLong_Throws() =>
        Assert.Throws<ArgumentException>(() =>
            Create(description: new string('a', CourseMaterial.MaxDescriptionLength + 1)));

    [Theory]
    [InlineData(0L)]
    [InlineData(-1L)]
    [InlineData(CourseMaterial.MaxSizeBytes + 1)]
    public void Create_SizeOutOfRange_Throws(long size) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => Create(size: size));

    [Fact]
    public void Create_MaxSize_IsAllowed() =>
        Assert.Equal(CourseMaterial.MaxSizeBytes, Create(size: CourseMaterial.MaxSizeBytes).SizeBytes);

    [Theory]
    [InlineData("")]
    [InlineData("..")]
    [InlineData("../")]
    [InlineData("\u0001\u0002")]
    public void Create_UnusableFileName_Throws(string fileName) =>
        Assert.Throws<ArgumentException>(() => Create(fileName: fileName));

    [Fact]
    public void Create_EmptyContentType_Throws() =>
        Assert.Throws<ArgumentException>(() => Create(contentType: " "));

    [Fact]
    public void Create_ContentTypeTooLong_Throws() =>
        Assert.Throws<ArgumentException>(() =>
            Create(contentType: new string('a', CourseMaterial.MaxContentTypeLength + 1)));

    [Fact]
    public void Create_StorageKeyTooLong_Throws() =>
        Assert.Throws<ArgumentException>(() =>
            Create(storageKey: new string('k', CourseMaterial.MaxStorageKeyLength + 1)));

    [Fact]
    public void Create_EmptyIds_Throw()
    {
        Assert.Throws<ArgumentException>(() => Create(id: Guid.Empty));
        Assert.Throws<ArgumentException>(() => Create(courseId: Guid.Empty));
        Assert.Throws<ArgumentException>(() => Create(uploadedById: Guid.Empty));
    }

    [Theory]
    [InlineData("../../etc/passwd.pdf", "passwd.pdf")]
    [InlineData("C:\\Users\\dana\\notes.docx", "notes.docx")]
    [InlineData("  report\u0007.pdf  ", "report.pdf")]
    [InlineData("Отчёт.pdf", "Отчёт.pdf")]
    public void SanitizeFileName_RemovesPathsAndControlCharacters(string input, string expected) =>
        Assert.Equal(expected, CourseMaterial.SanitizeFileName(input));

    [Fact]
    public void SanitizeFileName_LongName_KeepsExtension()
    {
        var name = CourseMaterial.SanitizeFileName(new string('a', 400) + ".pdf");

        Assert.NotNull(name);
        Assert.Equal(CourseMaterial.MaxFileNameLength, name.Length);
        Assert.EndsWith(".pdf", name, StringComparison.Ordinal);
    }

    [Fact]
    public void MarkClean_FromPending_SetsStatusAndTime()
    {
        var material = Create();

        material.MarkClean(Now.AddMinutes(1));

        Assert.Equal(ScanStatus.Clean, material.ScanStatus);
        Assert.Equal(Now.AddMinutes(1), material.ScannedAt);
        Assert.True(material.CountsTowardQuota);
    }

    [Fact]
    public void MarkInfected_FromPending_StopsCountingTowardQuota()
    {
        var material = Create();

        material.MarkInfected(Now.AddMinutes(1));

        Assert.Equal(ScanStatus.Infected, material.ScanStatus);
        Assert.Equal(Now.AddMinutes(1), material.ScannedAt);
        Assert.False(material.CountsTowardQuota);
    }

    [Fact]
    public void ScanResult_WhenNotPending_Throws()
    {
        var material = Create();
        material.MarkClean(Now);

        Assert.Throws<InvalidOperationException>(() => material.MarkClean(Now));
        Assert.Throws<InvalidOperationException>(() => material.MarkInfected(Now));
    }

    private static CourseMaterial Create(
        Guid? id = null,
        Guid? courseId = null,
        string? title = null,
        string? description = null,
        string fileName = "week1.pdf",
        string contentType = "application/pdf",
        long size = 1000,
        string storageKey = "courses/c/materials/m",
        Guid? uploadedById = null) =>
        CourseMaterial.Create(
            id ?? Guid.NewGuid(),
            courseId ?? Guid.NewGuid(),
            title,
            description,
            fileName,
            contentType,
            size,
            storageKey,
            uploadedById ?? Guid.NewGuid(),
            Now);
}
