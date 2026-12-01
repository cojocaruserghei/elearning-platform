namespace EducationPlatform.Application.Enrollments.Exceptions;

public sealed class DuplicateEnrollmentException(Exception innerException)
    : Exception(
        "The student is already enrolled in this course.",
        innerException);
