namespace EducationPlatform.Api.Endpoints.AdminDashboard.DTO;

/// <summary>The query string of <c>GET /api/admin/dashboard/trend</c> (028 contract).</summary>
public sealed class EnrollmentTrendRequest
{
    /// <summary><c>Last30Days</c> (default), <c>Last12Weeks</c> or <c>Last12Months</c>.</summary>
    public string? Range { get; set; }

    /// <summary>The Admin's IANA time zone, for example <c>Europe/Chisinau</c>.</summary>
    public string? TimeZone { get; set; }
}
