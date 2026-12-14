namespace EducationPlatform.Domain.Enums;

/// <summary>
/// The kinds of in-app notification (spec 011 data-model.md). The numbers are stored: never renumber.
/// Types 5–9 are raised by later features (012, 013, 008); 10 by 017.
/// </summary>
public enum NotificationType
{
    DailyDigest = 1,
    SessionScheduled = 2,
    SessionRescheduled = 3,
    SessionCancelled = 4,
    MaterialAdded = 5,
    FaqUpdated = 6,
    MaterialRejected = 7,
    RecordingAvailable = 8,
    InvitationReceived = 9,

    /// <summary>017: a session of the course went live. In-app only, never emailed.</summary>
    SessionStarted = 10,

    /// <summary>025: a student enrolled in the teacher's course. Combined per course within 5 minutes.</summary>
    StudentEnrolled = 11,

    /// <summary>027: an Admin made the recipient the course's teacher.</summary>
    CourseAssigned = 12,

    /// <summary>027: an Admin moved the recipient's course to another teacher. Not a link: they lost access.</summary>
    CourseUnassigned = 13,

    /// <summary>029: a student asked or wrote again in the teacher's course. Combined per course within 5 minutes.</summary>
    StudentQuestion = 14,

    /// <summary>029: the teacher replied to the student's question. Combined per question within 5 minutes.</summary>
    QuestionAnswered = 15
}
