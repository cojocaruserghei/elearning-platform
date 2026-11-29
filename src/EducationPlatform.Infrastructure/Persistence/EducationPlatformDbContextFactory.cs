using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace EducationPlatform.Infrastructure.Persistence;

public sealed class EducationPlatformDbContextFactory
    : IDesignTimeDbContextFactory<EducationPlatformDbContext>
{
    public EducationPlatformDbContext CreateDbContext(string[] args)
    {
        var configuration = new ConfigurationBuilder()
            .AddUserSecrets<EducationPlatformDbContextFactory>(
                optional: false)
            .Build();

        var connectionString =
            configuration.GetConnectionString("education-platform-db")
            ?? throw new InvalidOperationException(
                "PostgreSQL connection string is missing from User Secrets.");

        var options = new DbContextOptionsBuilder<EducationPlatformDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        return new EducationPlatformDbContext(options);
    }
}
