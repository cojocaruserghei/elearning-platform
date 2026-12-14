using EducationPlatform.Application.Common.Jobs;

namespace EducationPlatform.Application.Notifications.Jobs.SendStudentQuestionEmail;

/// <summary>Emails one combined <c>StudentQuestion</c> notification when its 5-minute window closes (029). IDs only.</summary>
public sealed record SendStudentQuestionEmailJob(Guid NotificationId, Guid UserId) : IJob;
