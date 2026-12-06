namespace EducationPlatform.Application.Courses.Materials.UseCases.Commands.DeleteCourseMaterial;

public sealed record DeleteCourseMaterialResult(bool Succeeded, DeleteCourseMaterialError? Error)
{
    public static DeleteCourseMaterialResult Success() => new(true, null);

    public static DeleteCourseMaterialResult Failure(DeleteCourseMaterialError error) => new(false, error);
}
