using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.Courses.Models;
using MediatR;

namespace EducationPlatform.Application.Courses.UseCases.Queries.GetCourseTeacherChanges;

/// <summary>Admin-only (027 research R9). The users' names are resolved in one query.</summary>
public sealed class GetCourseTeacherChangesQueryHandler(
    ICurrentUser currentUser,
    ICourseRepository courseRepository,
    ICourseTeacherChangeRepository teacherChangeRepository,
    IUserProfileRepository userProfiles)
    : IRequestHandler<GetCourseTeacherChangesQuery, GetCourseTeacherChangesResult>
{
    public async Task<GetCourseTeacherChangesResult> Handle(
        GetCourseTeacherChangesQuery request,
        CancellationToken cancellationToken)
    {
        if (!currentUser.IsAuthenticated || currentUser.UserId is null || !currentUser.IsInRole("Admin"))
        {
            return GetCourseTeacherChangesResult.Failure(GetCourseTeacherChangesError.Forbidden);
        }

        var course = await courseRepository.GetByIdAsync(request.CourseId, cancellationToken);

        if (course is null)
        {
            return GetCourseTeacherChangesResult.Failure(GetCourseTeacherChangesError.NotFound);
        }

        var changes = await teacherChangeRepository.ListByCourseAsync(course.Id, cancellationToken);

        var names = await userProfiles.GetDisplayNamesAsync(
            changes
                .SelectMany(change => new[] { change.ChangedByUserId, change.PreviousTeacherId, change.NewTeacherId })
                .Distinct()
                .ToList(),
            cancellationToken);

        HistoryUser User(Guid id) =>
            new(id, names.TryGetValue(id, out var name) && !string.IsNullOrWhiteSpace(name) ? name : null);

        return GetCourseTeacherChangesResult.Success(
            changes
                .Select(change => new CourseTeacherChangeItem(
                    change.Id,
                    change.ChangedAt,
                    User(change.ChangedByUserId),
                    User(change.PreviousTeacherId),
                    User(change.NewTeacherId)))
                .ToList());
    }
}
