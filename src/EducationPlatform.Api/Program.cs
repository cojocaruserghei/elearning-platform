using EducationPlatform.Api.Extensions;
using EducationPlatform.Api.Hubs;
using EducationPlatform.Api.Services;
using EducationPlatform.Application.Common.Behaviors;
using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Courses.UseCases.Commands.CreateCourse;
using EducationPlatform.Application.LiveClassrooms.Access;
using EducationPlatform.Application.LiveClassrooms.Interfaces;
using EducationPlatform.Application.Notifications.Interfaces;
using EducationPlatform.Infrastructure;
using EducationPlatform.Infrastructure.Identity;
using EducationPlatform.Infrastructure.Persistence;
using EducationPlatform.Api.Endpoints.Dev;
using EducationPlatform.Api.Endpoints.Identity;
using FastEndpoints;
using FastEndpoints.Swagger;
using FluentValidation;
using Microsoft.AspNetCore.HttpOverrides;
using NSwag;

var builder = WebApplication.CreateBuilder(args);


var allowedOrigins =
    builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
    ?? Array.Empty<string>();

builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
    {
        policy
            .WithOrigins(allowedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});

// Local-network access (docs/local-network.md): Caddy terminates HTTPS and the Vite dev server forwards to the
// API, so the request's scheme comes from X-Forwarded-Proto. Only proxies on this computer (the default known
// proxies are loopback) are trusted. Absolute links such as recording playlists then keep https.
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
});

builder.AddServiceDefaults();

builder.Services.AddInfrastructure(builder.Configuration);
// 023: Google sign-in, on only when its client id and secret are configured.
builder.Services.AddGoogleSignIn(builder.Configuration, GoogleSignInRedirects.ConfigureEvents);
// 009 research R11: the test email endpoint exists only in Development.
builder.Services.AddFastEndpoints(options =>
    options.Filter = type =>
        builder.Environment.IsDevelopment() || type != typeof(QueueTestEmailEndpoint));
builder.Services.SwaggerDocument(options =>
{
    options.EnableJWTBearerAuth = false;

    // Use the feature segment instead of grouping everything under "api".
    options.AutoTagPathSegmentIndex = 2;

    options.DocumentSettings = settings =>
    {
        settings.AddAuth("Bearer", new OpenApiSecurityScheme
        {
            Type = OpenApiSecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "Identity Access Token",
            Description = "Enter your Identity access token."
        });
    };
});

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, CurrentUser>();
builder.Services.AddScoped<IClassroomNotifier, SignalRClassroomNotifier>();
builder.Services.AddScoped<INotificationRealtime, SignalRNotificationRealtime>();
builder.Services.AddScoped<IClassroomAccessService, ClassroomAccessService>();
builder.Services.AddSingleton<ClassroomConnectionRegistry>();
builder.Services.AddHostedService<ClassroomEvictionListener>();

builder.Services.AddMediatR(cfg =>
{
    cfg.LicenseKey = builder.Configuration["MediatR:LicenseKey"];

    cfg.RegisterServicesFromAssembly(
        typeof(CreateCourseCommand).Assembly);

    cfg.AddOpenBehavior(typeof(ValidationBehavior<,>));
});
builder.Services.AddValidatorsFromAssembly(
    typeof(CreateCourseCommand).Assembly);

builder.Services.AddSingleton(TimeProvider.System);

builder.Services.AddAuthorizationBuilder()
    .AddPolicy("AdminOnly", policy =>
        policy.RequireRole("Admin"))
    .AddPolicy("TeacherOrAdmin", policy =>
        policy.RequireRole("Teacher", "Admin"))
    .AddPolicy("AuthenticatedUser", policy =>
        policy.RequireAuthenticatedUser());
builder.Services.AddProblemDetails();
builder.Services.AddIdentityRateLimiting();
builder.Services.AddCatalogRateLimiting();
builder.Services.AddCourseCoverRateLimiting();
builder.Services.AddInvitationRateLimiting();
builder.Services.AddUnsubscribeRateLimiting();
builder.Services.AddExceptionHandler<ValidationExceptionHandler>();

builder.Services.AddSignalR()
    .AddStackExchangeRedis(builder.Configuration.GetConnectionString("redis")
                           ?? throw new InvalidOperationException(
                               "Redis connection string is missing."));

var app = builder.Build();

app.UseForwardedHeaders();

app.UseExceptionHandler();

app.UseCors("Frontend");

// 005 FR-003a: login, register and refresh.
app.UseRateLimiter();

if (app.Environment.IsDevelopment())
{
    app.UseSwaggerGen();
}

await using (var scope = app.Services.CreateAsyncScope())
{
    // Bring the schema up to date before anything reads it; the seeder below needs the Identity tables.
    await scope.ServiceProvider.GetRequiredService<DatabaseMigrator>().MigrateAsync();

    var seeder = scope.ServiceProvider.GetRequiredService<IdentitySeeder>();
    await seeder.SeedAsync();
}

app.Use(async (context, next) =>
{
    if ((context.Request.Path.StartsWithSegments("/hubs/classrooms") ||
         context.Request.Path.StartsWithSegments("/hubs/notifications")) &&
        context.Request.Query.TryGetValue("access_token", out var accessToken) &&
        !string.IsNullOrWhiteSpace(accessToken.ToString()) &&
        !context.Request.Headers.ContainsKey("Authorization"))
    {
        context.Request.Headers.Authorization =
            $"Bearer {accessToken}";
    }

    await next();
});

app.UseAuthentication();
app.UseAuthorization();

app.MapJobsDashboard();

app.UseFastEndpoints();
app.MapDefaultEndpoints();

app.MapHub<ClassroomHub>("/hubs/classrooms/{classroomId:guid}");
app.MapHub<NotificationsHub>("/hubs/notifications");

app.Run();
