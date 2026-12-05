namespace EducationPlatform.Application.LiveClassrooms.Access;

/// <summary>
/// The one access check for classrooms (004 Gap 7). It doesn't look at the classroom status or the
/// block list: each use case decides that.
/// </summary>
public interface IClassroomAccessService
{
    Task<ClassroomAccessResult> CheckAsync(
        Guid classroomId,
        CancellationToken cancellationToken = default);
}
