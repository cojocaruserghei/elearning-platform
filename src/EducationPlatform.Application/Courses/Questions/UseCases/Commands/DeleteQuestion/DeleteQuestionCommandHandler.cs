using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.Courses.Questions.Services;
using EducationPlatform.Domain.Enums;
using MediatR;

namespace EducationPlatform.Application.Courses.Questions.UseCases.Commands.DeleteQuestion;

/// <summary>
/// The student who asked removes a question nobody has replied to (029 US6, FR-025, BR-002). The lock makes a
/// reply at the same moment wait, so exactly one of the two happens (research R4).
/// </summary>
public sealed class DeleteQuestionCommandHandler(
    CourseQuestionAccess questionAccess,
    ICourseQuestionRepository questions,
    IUnitOfWork unitOfWork) : IRequestHandler<DeleteQuestionCommand, DeleteQuestionResult>
{
    public async Task<DeleteQuestionResult> Handle(DeleteQuestionCommand request, CancellationToken cancellationToken)
    {
        var access = await questionAccess.ForAsync(request.CourseId, cancellationToken);
        if (access.Role != CourseQuestionRole.Student)
        {
            return DeleteQuestionResult.Failure(DeleteQuestionError.NotFound);
        }

        return await unitOfWork.ExecuteInTransactionAsync(
            async ct =>
            {
                var question = await questions.GetForUpdateAsync(request.CourseId, request.QuestionId, ct);
                if (question is null || !access.CanSee(question))
                {
                    return DeleteQuestionResult.Failure(DeleteQuestionError.NotFound);
                }

                if (access.Course!.Status == CourseStatus.Archived)
                {
                    return DeleteQuestionResult.Failure(DeleteQuestionError.CourseArchived);
                }

                if (question.HasReply)
                {
                    return DeleteQuestionResult.Failure(DeleteQuestionError.HasReply);
                }

                question.EnsureCanBeDeleted();
                questions.Remove(question);
                await unitOfWork.SaveChangesAsync(ct);

                return DeleteQuestionResult.Success();
            },
            cancellationToken);
    }
}
