using EducationPlatform.Application.Courses.Materials.UseCases.Commands.UploadCourseMaterial;
using EducationPlatform.Domain.Entities;

namespace EducationPlatform.UnitTests.Application.Courses.Materials;

/// <summary>data-model.md <c>CourseMaterial.Title</c>, <c>Description</c> and <c>FileName</c>.</summary>
public sealed class UploadCourseMaterialCommandValidatorTests
{
    private readonly UploadCourseMaterialCommandValidator validator = new();

    [Fact]
    public void Valid_Passes() =>
        Assert.True(validator.Validate(Command()).IsValid);

    [Fact]
    public void MaxLengths_Pass() =>
        Assert.True(validator.Validate(Command(
            title: new string('t', CourseMaterial.MaxTitleLength),
            description: new string('d', CourseMaterial.MaxDescriptionLength))).IsValid);

    [Fact]
    public void TitleTooLong_Fails() =>
        Assert.False(validator.Validate(Command(title: new string('t', CourseMaterial.MaxTitleLength + 1))).IsValid);

    [Fact]
    public void DescriptionTooLong_Fails() =>
        Assert.False(validator.Validate(
            Command(description: new string('d', CourseMaterial.MaxDescriptionLength + 1))).IsValid);

    [Fact]
    public void SurroundingSpaces_DoNotCountTowardTheLimit() =>
        Assert.True(validator.Validate(Command(title: $"  {new string('t', CourseMaterial.MaxTitleLength)}  ")).IsValid);

    [Theory]
    [InlineData("")]
    [InlineData("..")]
    [InlineData("\u0001")]
    public void UnusableFileName_Fails(string fileName) =>
        Assert.False(validator.Validate(Command(fileName: fileName)).IsValid);

    [Fact]
    public void EmptyCourseId_Fails() =>
        Assert.False(validator.Validate(Command() with { CourseId = Guid.Empty }).IsValid);

    private static UploadCourseMaterialCommand Command(
        string fileName = "notes.pdf",
        string? title = "Week 1",
        string? description = null) =>
        new(Guid.NewGuid(), new MemoryStream(FileSamples.Pdf()), fileName, 72, title, description);
}
