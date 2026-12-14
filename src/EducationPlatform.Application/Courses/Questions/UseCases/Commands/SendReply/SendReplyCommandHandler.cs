using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.Courses.Questions.Models;
using EducationPlatform.Application.Courses.Questions.Services;
using EducationPlatform.Application.Enrollments.Interfaces;
using EducationPlatform.Application.Notifications.Interfaces;
using EducationPlatform.Domain.Enums;
using MediatR;

namespace EducationPlatform.Application.Courses.Questions.UseCases.Commands.SendReply;

/// <summary>The course's current teacher replies (029 US1, FR-008, FR-010, research R4).</summary>
public sealed class SendReplyCommandHandler(
    CourseQuestionAccess questionAccess,
    ICourseQuestionRepository questions,
    IEnrollmentRepository enrollments,
    IUserProfileRepository userProfiles,
    IQuestionNotifier notifier,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : IRequestHandler<SendReplyCommand, SendReplyResult>
{
    public async Task<SendReplyResult> Handle(SendReplyCommand request, CancellationToken cancellationToken)
    {
        var access = await questionAccess.ForAsync(request.CourseId, cancellationToken);
        if (access.Role != CourseQuestionRole.Teacher)
        {
            return SendReplyResult.Failure(SendReplyError.NotFound);
        }

        return await unitOfWork.ExecuteInTransactionAsync(
            async ct =>
            {
                var question = await questions.GetForUpdateAsync(request.CourseId, request.QuestionId, ct);
                if (question is null)
                {
                    return SendReplyResult.Failure(SendReplyError.NotFound);
                }

                if (access.Course!.Status == CourseStatus.Archived)
                {
                    return SendReplyResult.Failure(SendReplyError.CourseArchived);
                }

                var enrollment = await enrollments.GetByCourseAndStudentAsync(
                    request.CourseId,
                    question.StudentId,
                    ct);
                if (enrollment is not { Status: EnrollmentStatus.Active })
                {
                    return SendReplyResult.Failure(SendReplyError.StudentNotEnrolled);
                }

                var message = question.AddReply(access.UserId, request.Text, timeProvider.GetUtcNow());
                await questions.AddMessageAsync(message, ct);
                await notifier.TeacherRepliedAsync(access.Course, question, ct);
                await unitOfWork.SaveChangesAsync(ct);

                var item = await questions.GetItemAsync(request.CourseId, request.QuestionId, ct);
                var authorName = await userProfiles.GetDisplayNameAsync(access.UserId, ct);

                return SendReplyResult.Success(
                    item!,
                    new QuestionMessageItem(
                        message,
                        string.IsNullOrWhiteSpace(authorName) ? null : authorName,
                        IsMine: true));
            },
            cancellationToken);
    }
}
