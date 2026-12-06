namespace EducationPlatform.Application.Courses.Materials.UseCases.Commands.UploadCourseMaterial;

public enum UploadCourseMaterialError
{
    NotFound,
    Forbidden,
    CourseArchived,
    TooLarge,
    EmptyFile,
    ExtensionNotAllowed,
    ContentMismatch,
    QuotaExceeded
}
