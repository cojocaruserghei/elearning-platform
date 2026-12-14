using EducationPlatform.Application.Common.Jobs;

namespace EducationPlatform.Application.Notifications.Jobs.SendQuestionAnsweredEmail;

/// <summary>Emails one combined <c>QuestionAnswered</c> notification when its 5-minute window closes (029). IDs only.</summary>
public sealed record SendQuestionAnsweredEmailJob(Guid NotificationId, Guid UserId) : IJob;
