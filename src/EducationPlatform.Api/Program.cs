using FastEndpoints;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Hosting;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.Services.AddFastEndpoints();

var app = builder.Build();

app.UseFastEndpoints();
app.MapDefaultEndpoints();

app.Run();
