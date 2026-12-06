using EducationPlatform.Application.Common.Jobs;

namespace EducationPlatform.Application.Notifications.Jobs.SendMaterialAddedEmail;

/// <summary>
/// Emails one combined <c>MaterialAdded</c> notification when its 5-minute window closes (011 research
/// R7, 012 research R7). IDs only.
/// </summary>
public sealed record SendMaterialAddedEmailJob(Guid NotificationId, Guid UserId) : IJob;
