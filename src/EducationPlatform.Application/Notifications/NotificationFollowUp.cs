using EducationPlatform.Application.Common.Jobs;
using EducationPlatform.Domain.Entities;

namespace EducationPlatform.Application.Notifications;

/// <summary>
/// A job to run when a combinable notification's window closes (011 contracts/notification-publisher.md,
/// "Plugging in a later feature"). The publisher schedules it once, when it adds a new notification;
/// notifications combined into that one don't schedule another. It keeps the job's type, which
/// <see cref="IJobScheduler.Schedule{TJob}"/> needs.
/// </summary>
public abstract class NotificationFollowUp
{
    private NotificationFollowUp()
    {
    }

    public static NotificationFollowUp Of<TJob>(Func<Notification, TJob> create)
        where TJob : IJob =>
        new Typed<TJob>(create);

    public abstract void ScheduleOn(IJobScheduler scheduler, Notification notification, DateTimeOffset runAt);

    private sealed class Typed<TJob>(Func<Notification, TJob> create) : NotificationFollowUp
        where TJob : IJob
    {
        public override void ScheduleOn(IJobScheduler scheduler, Notification notification, DateTimeOffset runAt) =>
            scheduler.Schedule(create(notification), runAt);
    }
}
