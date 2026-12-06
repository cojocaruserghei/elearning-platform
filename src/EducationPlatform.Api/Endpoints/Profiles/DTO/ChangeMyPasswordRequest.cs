namespace EducationPlatform.Api.Endpoints.Profiles.DTO;

/// <summary>The JSON body of <c>POST /api/me/password</c>. Never logged.</summary>
public sealed record ChangeMyPasswordRequest(string CurrentPassword, string NewPassword)
{
    public override string ToString() => nameof(ChangeMyPasswordRequest);
}
