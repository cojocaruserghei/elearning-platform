namespace EducationPlatform.Api.Endpoints.Health;

public class HealthCheckResponse
{
    public string Status { get; init; } = string.Empty;

    public string Application { get; init; } = string.Empty;
}
