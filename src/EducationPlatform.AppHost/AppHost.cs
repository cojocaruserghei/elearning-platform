using Aspire.Hosting;
using Projects;

var builder = DistributedApplication.CreateBuilder(args);


var api = builder.AddDotnetProject(
    "api",
    "../EducationPlatform.Api/EducationPlatform.Api.csproj");
builder.Build().Run();
