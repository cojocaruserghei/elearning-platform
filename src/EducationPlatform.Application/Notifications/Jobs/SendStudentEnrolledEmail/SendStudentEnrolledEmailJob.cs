using EducationPlatform.Application.Common.Jobs;

namespace EducationPlatform.Application.Notifications.Jobs.SendStudentEnrolledEmail;

/// <summary>Emails one combined <c>StudentEnrolled</c> notification when its 5-minute window closes (025 research R5). IDs only.</summary>
public sealed record SendStudentEnrolledEmailJob(Guid NotificationId, Guid UserId) : IJob;
