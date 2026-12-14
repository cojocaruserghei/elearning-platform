using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.Courses.Questions.Services;
using EducationPlatform.Application.Enrollments.Interfaces;
using EducationPlatform.Domain.Enums;
using MediatR;

namespace EducationPlatform.Application.Courses.Questions.UseCases.Commands.ResolveQuestion;

/// <summary>The student who asked or the course's teacher closes a question (029 US4, FR-013, research R6).</summary>
public sealed class ResolveQuestionCommandHandler(
    CourseQuestionAccess questionAccess,
    ICourseQuestionRepository questions,
    IEnrollmentRepository enrollments,
    IUnitOfWork unitOfWork) : IRequestHandler<ResolveQuestionCommand, ResolveQuestionResult>
{
    public async Task<ResolveQuestionResult> Handle(
        ResolveQuestionCommand request,
        CancellationToken cancellationToken)
    {
        var access = await questionAccess.ForAsync(request.CourseId, cancellationToken);
        if (access.Role == CourseQuestionRole.None)
        {
            return ResolveQuestionResult.Failure(ResolveQuestionError.NotFound);
        }

        return await unitOfWork.ExecuteInTransactionAsync(
            async ct =>
            {
                var question = await questions.GetForUpdateAsync(request.CourseId, request.QuestionId, ct);
                if (question is null || !access.CanSee(question))
                {
                    return ResolveQuestionResult.Failure(ResolveQuestionError.NotFound);
                }

                if (access.Course!.Status == CourseStatus.Archived)
                {
                    return ResolveQuestionResult.Failure(ResolveQuestionError.CourseArchived);
                }

                if (access.Role == CourseQuestionRole.Teacher)
                {
                    var enrollment = await enrollments.GetByCourseAndStudentAsync(
                        request.CourseId,
                        question.StudentId,
                        ct);
                    if (enrollment is not { Status: EnrollmentStatus.Active })
                    {
                        return ResolveQuestionResult.Failure(ResolveQuestionError.StudentNotEnrolled);
                    }
                }

                if (question.Status != QuestionStatus.Resolved)
                {
                    if (question.LastMessageId != request.LastMessageId)
                    {
                        return ResolveQuestionResult.Failure(ResolveQuestionError.NewMessage);
                    }

                    question.Resolve();
                    await unitOfWork.SaveChangesAsync(ct);
                }

                var item = await questions.GetItemAsync(request.CourseId, request.QuestionId, ct);
                return ResolveQuestionResult.Success(
                    access.Role == CourseQuestionRole.Teacher ? item! : item! with { Student = null });
            },
            cancellationToken);
    }
}
