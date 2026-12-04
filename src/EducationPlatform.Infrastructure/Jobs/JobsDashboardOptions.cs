namespace EducationPlatform.Infrastructure.Jobs;

/// <summary>
/// The <c>Jobs:Dashboard</c> configuration section. The dashboard itself is mapped by the Api.
/// </summary>
public sealed class JobsDashboardOptions
{
    public bool Enabled { get; set; }

    public string Path { get; set; } = "/hangfire";
}
