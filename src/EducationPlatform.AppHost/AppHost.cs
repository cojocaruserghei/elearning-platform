using Aspire.Hosting;
using Projects;

var builder = DistributedApplication.CreateBuilder(args);

var postgres = builder.AddConnectionString("education-platform-db");
var redis = builder.AddConnectionString("redis");

var api = builder.AddDotnetProject(
    "api",
    "../EducationPlatform.Api/EducationPlatform.Api.csproj")
    .WithReference(postgres)
    .WithReference(redis);

builder.Build().Run();
