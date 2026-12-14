using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.Courses.Questions.Models;
using EducationPlatform.Application.Courses.Questions.Services;
using EducationPlatform.Application.Notifications.Interfaces;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using MediatR;

namespace EducationPlatform.Application.Courses.Questions.UseCases.Commands.SendFollowUp;

/// <summary>The student who asked writes again (029 US4, FR-007, FR-010, research R4).</summary>
public sealed class SendFollowUpCommandHandler(
    CourseQuestionAccess questionAccess,
    ICourseQuestionRepository questions,
    IUserProfileRepository userProfiles,
    IQuestionNotifier notifier,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : IRequestHandler<SendFollowUpCommand, SendFollowUpResult>
{
    public async Task<SendFollowUpResult> Handle(SendFollowUpCommand request, CancellationToken cancellationToken)
    {
        var access = await questionAccess.ForAsync(request.CourseId, cancellationToken);
        if (access.Role != CourseQuestionRole.Student)
        {
            return SendFollowUpResult.Failure(SendFollowUpError.NotFound);
        }

        return await unitOfWork.ExecuteInTransactionAsync(
            async ct =>
            {
                var question = await questions.GetForUpdateAsync(request.CourseId, request.QuestionId, ct);
                if (question is null || !access.CanSee(question))
                {
                    return SendFollowUpResult.Failure(SendFollowUpError.NotFound);
                }

                if (access.Course!.Status != CourseStatus.Published)
                {
                    return SendFollowUpResult.Failure(SendFollowUpError.CourseNotPublished);
                }

                if (question.StudentMessagesInRow >= CourseQuestion.MaxStudentMessagesInRow)
                {
                    return SendFollowUpResult.Failure(SendFollowUpError.TooManyInRow);
                }

                var message = question.AddFollowUp(request.Text, timeProvider.GetUtcNow());
                await questions.AddMessageAsync(message, ct);

                var authorName = await userProfiles.GetDisplayNameAsync(access.UserId, ct);
                await notifier.StudentWroteAsync(access.Course, question, authorName, isFollowUp: true, ct);
                await unitOfWork.SaveChangesAsync(ct);

                var item = await questions.GetItemAsync(request.CourseId, request.QuestionId, ct);

                return SendFollowUpResult.Success(
                    item! with { Student = null },
                    new QuestionMessageItem(
                        message,
                        string.IsNullOrWhiteSpace(authorName) ? null : authorName,
                        IsMine: true));
            },
            cancellationToken);
    }
}
