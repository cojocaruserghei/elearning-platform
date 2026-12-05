using EducationPlatform.Infrastructure.Email;
using EducationPlatform.IntegrationTests.Jobs;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace EducationPlatform.IntegrationTests.Email;

/// <summary>
/// The production job and email registrations (<c>AddBackgroundJobs</c>, <c>AddEmailDelivery</c>) on a
/// test database, in Development, with optional overrides such as a fake <see cref="IEmailSender"/>.
/// </summary>
public static class EmailTestHost
{
    public static JobsTestHost Create(
        string connectionString,
        Action<IServiceCollection>? configure = null,
        IReadOnlyDictionary<string, string?>? settings = null)
    {
        var values = new Dictionary<string, string?>
        {
            ["Email:Smtp:Host"] = "localhost",
            ["Email:Smtp:Port"] = "1025",
            ["Email:Smtp:Security"] = "None",
            ["Email:From:Address"] = "no-reply@education-platform.test",
            ["Email:PublicBaseUrl"] = "http://localhost:5173",
        };

        foreach (var (key, value) in settings ?? new Dictionary<string, string?>())
        {
            values[key] = value;
        }

        var configuration = new ConfigurationBuilder().AddInMemoryCollection(values).Build();

        return new JobsTestHost(connectionString, services =>
        {
            services.AddEmailDelivery(configuration);
            configure?.Invoke(services);
        });
    }
}
