namespace EducationPlatform.Application.Enrollments.UseCases.Commands.EnrollStudent;

public enum EnrollStudentError
{
    Forbidden,
    CourseNotFound,
    CourseNotAvailable,
    AlreadyEnrolled,
    RemovedByStaff,

    /// <summary>
    /// Spec 008: the token is unknown, belongs to another course, or its invitation can't be used any more.
    /// </summary>
    InvitationNotValid,

    /// <summary>Spec 008 FR-008: the token's invitation is for another student or email address.</summary>
    InvitationForAnotherUser
}
