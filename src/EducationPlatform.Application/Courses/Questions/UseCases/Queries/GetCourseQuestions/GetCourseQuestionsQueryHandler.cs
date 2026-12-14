using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.Courses.Questions.Services;
using MediatR;

namespace EducationPlatform.Application.Courses.Questions.UseCases.Queries.GetCourseQuestions;

/// <summary>A student's own questions, or all of the course's for its teacher (029 FR-021, FR-022, research R10).</summary>
public sealed class GetCourseQuestionsQueryHandler(
    CourseQuestionAccess questionAccess,
    ICourseQuestionRepository questions) : IRequestHandler<GetCourseQuestionsQuery, GetCourseQuestionsResult>
{
    public async Task<GetCourseQuestionsResult> Handle(
        GetCourseQuestionsQuery request,
        CancellationToken cancellationToken)
    {
        var access = await questionAccess.ForAsync(request.CourseId, cancellationToken);

        switch (access.Role)
        {
            case CourseQuestionRole.Student:
                var own = await questions.ListForStudentAsync(
                    request.CourseId,
                    access.UserId,
                    request.Status,
                    request.PageNumber,
                    request.PageSize,
                    cancellationToken);

                return GetCourseQuestionsResult.Success(
                    own.Items.Select(item => item with { Student = null }).ToList(),
                    own.TotalCount,
                    waitingCount: null);

            case CourseQuestionRole.Teacher:
                var all = await questions.ListForTeacherAsync(
                    request.CourseId,
                    request.Status,
                    request.PageNumber,
                    request.PageSize,
                    cancellationToken);

                return GetCourseQuestionsResult.Success(
                    all.Items,
                    all.TotalCount,
                    await questions.CountWaitingInCourseAsync(request.CourseId, cancellationToken));

            default:
                return GetCourseQuestionsResult.Failure(GetCourseQuestionsError.NotFound);
        }
    }
}
