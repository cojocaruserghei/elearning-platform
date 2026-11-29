using System.Threading;
using System.Threading.Tasks;
using FastEndpoints;

namespace EducationPlatform.Api.Endpoints.Health;

public class HealthCheckEndpoint : EndpointWithoutRequest<HealthCheckResponse>
{
    public override void Configure()
    {
        Get("/api/health");
        AllowAnonymous();
    }

    public override Task HandleAsync(CancellationToken ct)
    {
        Response = new HealthCheckResponse
        {
            Status = "Healthy",
            Application = "EducationPlatform"
        };

        return Task.CompletedTask;
    }
}
