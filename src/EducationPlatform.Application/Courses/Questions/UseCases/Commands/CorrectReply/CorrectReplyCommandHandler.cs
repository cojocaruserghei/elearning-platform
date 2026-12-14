using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.Courses.Questions.Models;
using EducationPlatform.Application.Courses.Questions.Services;
using EducationPlatform.Application.Enrollments.Interfaces;
using EducationPlatform.Domain.Enums;
using MediatR;

namespace EducationPlatform.Application.Courses.Questions.UseCases.Commands.CorrectReply;

/// <summary>
/// The teacher replaces the text of a reply they wrote (029 US6, FR-014). The question's state doesn't change
/// and nobody is notified.
/// </summary>
public sealed class CorrectReplyCommandHandler(
    CourseQuestionAccess questionAccess,
    ICourseQuestionRepository questions,
    IEnrollmentRepository enrollments,
    IUserProfileRepository userProfiles,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : IRequestHandler<CorrectReplyCommand, CorrectReplyResult>
{
    public async Task<CorrectReplyResult> Handle(CorrectReplyCommand request, CancellationToken cancellationToken)
    {
        var access = await questionAccess.ForAsync(request.CourseId, cancellationToken);
        if (access.Role != CourseQuestionRole.Teacher)
        {
            return CorrectReplyResult.Failure(CorrectReplyError.NotFound);
        }

        return await unitOfWork.ExecuteInTransactionAsync(
            async ct =>
            {
                var question = await questions.GetForUpdateAsync(request.CourseId, request.QuestionId, ct);
                var message = question is null
                    ? null
                    : await questions.GetMessageAsync(question.Id, request.MessageId, ct);
                if (question is null || message is not { IsReply: true })
                {
                    return CorrectReplyResult.Failure(CorrectReplyError.NotFound);
                }

                if (access.Course!.Status == CourseStatus.Archived)
                {
                    return CorrectReplyResult.Failure(CorrectReplyError.CourseArchived);
                }

                var enrollment = await enrollments.GetByCourseAndStudentAsync(
                    request.CourseId,
                    question.StudentId,
                    ct);
                if (enrollment is not { Status: EnrollmentStatus.Active })
                {
                    return CorrectReplyResult.Failure(CorrectReplyError.StudentNotEnrolled);
                }

                if (message.AuthorId != access.UserId)
                {
                    return CorrectReplyResult.Failure(CorrectReplyError.NotYourReply);
                }

                message.Correct(request.Text, timeProvider.GetUtcNow());
                await unitOfWork.SaveChangesAsync(ct);

                var authorName = await userProfiles.GetDisplayNameAsync(access.UserId, ct);
                return CorrectReplyResult.Success(new QuestionMessageItem(
                    message,
                    string.IsNullOrWhiteSpace(authorName) ? null : authorName,
                    IsMine: true));
            },
            cancellationToken);
    }
}
