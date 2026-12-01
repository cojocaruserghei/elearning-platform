var builder = DistributedApplication.CreateBuilder(args);

var postgres = builder.AddConnectionString("education-platform-db");
var redis = builder.AddConnectionString("redis");

builder.AddExternalService(
    "postgres-server",
    "postgresql://localhost:5432");

builder.AddExternalService(
    "redis-server",
    "redis://localhost:6379");

builder.AddExternalService(
    "livekit",
    "http://localhost:7880");


var api = builder.AddDotnetProject(
    "api",
    "../EducationPlatform.Api/EducationPlatform.Api.csproj")
    .WithReference(postgres)
    .WithReference(redis);



builder.Build().Run();
