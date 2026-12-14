using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.Courses.Questions.Models;
using EducationPlatform.Application.Courses.Questions.Services;
using EducationPlatform.Application.Notifications.Interfaces;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using MediatR;

namespace EducationPlatform.Application.Courses.Questions.UseCases.Commands.AskQuestion;

/// <summary>A student asks the course's teacher (029 US1, US3, FR-001, FR-003, FR-007, research R5).</summary>
public sealed class AskQuestionCommandHandler(
    CourseQuestionAccess questionAccess,
    QuestionSourceResolver sourceResolver,
    ICourseQuestionRepository questions,
    IUserProfileRepository userProfiles,
    IQuestionNotifier notifier,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : IRequestHandler<AskQuestionCommand, AskQuestionResult>
{
    public async Task<AskQuestionResult> Handle(AskQuestionCommand request, CancellationToken cancellationToken)
    {
        var access = await questionAccess.ForAsync(request.CourseId, cancellationToken);
        if (access.Role != CourseQuestionRole.Student)
        {
            // Anyone signed in can see a Published course, so this says nothing about any question.
            return AskQuestionResult.Failure(access.Course?.Status == CourseStatus.Published
                ? AskQuestionError.NotEnrolled
                : AskQuestionError.NotFound);
        }

        if (access.Course!.Status != CourseStatus.Published)
        {
            return AskQuestionResult.Failure(AskQuestionError.CourseNotPublished);
        }

        QuestionSource? source = null;
        if (request.Source is { } choice)
        {
            (source, var sourceError) = await sourceResolver.ResolveAsync(request.CourseId, choice, cancellationToken);
            if (sourceError is not null)
            {
                return AskQuestionResult.Failure(sourceError == QuestionSourceError.InvalidSourceTime
                    ? AskQuestionError.InvalidSourceTime
                    : AskQuestionError.InvalidSource);
            }
        }

        return await unitOfWork.ExecuteInTransactionAsync(
            async ct =>
            {
                await questions.LockStudentAsync(request.CourseId, access.UserId, ct);

                var waiting = await questions.CountWaitingOfStudentAsync(request.CourseId, access.UserId, ct);
                if (waiting >= CourseQuestion.MaxWaitingPerStudent)
                {
                    return AskQuestionResult.Failure(AskQuestionError.TooManyWaiting);
                }

                var (question, message) = CourseQuestion.Ask(
                    request.CourseId,
                    access.UserId,
                    request.Text,
                    source,
                    timeProvider.GetUtcNow());

                await questions.AddAsync(question, ct);
                await questions.AddMessageAsync(message, ct);
                await notifier.StudentWroteAsync(
                    access.Course,
                    question,
                    await userProfiles.GetDisplayNameAsync(access.UserId, ct),
                    isFollowUp: false,
                    ct);
                await unitOfWork.SaveChangesAsync(ct);

                return AskQuestionResult.Success(
                    new QuestionListItem(question, message.Text, Student: null, SourceAvailable: source is not null));
            },
            cancellationToken);
    }
}
