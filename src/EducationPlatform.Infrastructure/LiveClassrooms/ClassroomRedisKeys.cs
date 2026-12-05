namespace EducationPlatform.Infrastructure.LiveClassrooms;

internal static class ClassroomRedisKeys
{
    /// <summary>
    /// 004 Gap 6: every write renews the classroom's keys for this long. Closing the classroom sweeps
    /// them right away; the expiry only covers a sweep that never ran.
    /// </summary>
    public static readonly TimeSpan StateLifetime = TimeSpan.FromHours(24);
}
