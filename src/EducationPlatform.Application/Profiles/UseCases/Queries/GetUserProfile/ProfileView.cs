namespace EducationPlatform.Application.Profiles.UseCases.Queries.GetUserProfile;

/// <summary>How much of a profile the caller sees (research R6).</summary>
public enum ProfileView
{
    /// <summary>Self and Admins: every field.</summary>
    Full,

    /// <summary>A teacher linked through an enrollment: name, avatar and bio only (SC-001).</summary>
    Limited
}
