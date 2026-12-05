namespace EducationPlatform.Api.Endpoints.Enrollments.DTO;

public sealed class EnrollStudentRequest
{
    public Guid Id { get; set; }

    /// <summary>The token from an invitation link (spec 008). Optional: an empty body works as before.</summary>
    public string? InvitationToken { get; set; }
}
