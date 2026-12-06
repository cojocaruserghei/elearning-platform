namespace EducationPlatform.Application.LiveClassrooms.Interfaces;

/// <summary>
/// Takes a student out of every Open classroom of a course once they no longer belong to it
/// (017 research R6): withdrawal or removal by staff.
/// </summary>
public interface ICourseClassroomEvictor
{
    Task EvictStudentAsync(
        Guid courseId,
        Guid studentId,
        CancellationToken cancellationToken = default);
}
