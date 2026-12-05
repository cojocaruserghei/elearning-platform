using EducationPlatform.Api.Endpoints.Identity;
using EducationPlatform.Api.Extensions;
using EducationPlatform.Api.Hubs;
using EducationPlatform.Api.Services;
using EducationPlatform.Application.Common.Behaviors;
using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Courses.UseCases.Commands.CreateCourse;
using EducationPlatform.Application.LiveClassrooms.Access;
using EducationPlatform.Application.LiveClassrooms.Interfaces;
using EducationPlatform.Infrastructure;
using EducationPlatform.Infrastructure.Identity;
using FastEndpoints;
using FastEndpoints.Swagger;
using FluentValidation;
using Microsoft.AspNetCore.Authentication.BearerToken;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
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

builder.AddServiceDefaults();

builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddFastEndpoints();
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
builder.Services.AddExceptionHandler<ValidationExceptionHandler>();

builder.Services.AddSignalR()
    .AddStackExchangeRedis(builder.Configuration.GetConnectionString("redis")
                           ?? throw new InvalidOperationException(
                               "Redis connection string is missing."));

var app = builder.Build();

app.UseExceptionHandler();

app.UseCors("Frontend");

if (app.Environment.IsDevelopment())
{
    app.UseSwaggerGen();
}

await using (var scope = app.Services.CreateAsyncScope())
{
    var seeder = scope.ServiceProvider.GetRequiredService<IdentitySeeder>();
    await seeder.SeedAsync();
}

app.Use(async (context, next) =>
{
    if (context.Request.Path.StartsWithSegments("/hubs/classrooms") &&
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

app.MapPost("/api/identity/login", async (
        LoginRequest request,
        SignInManager<ApplicationUser> signInManager) =>
    {
        var user = await signInManager.UserManager.FindByEmailAsync(request.Email);
        if (user is not { IsActive: true })
        {
            return Results.Problem("Invalid email or password", statusCode: StatusCodes.Status401Unauthorized);
        }

        signInManager.AuthenticationScheme = IdentityConstants.BearerScheme;

        var result = await signInManager.PasswordSignInAsync(
            user.UserName!,
            request.Password,
            isPersistent: false,
            lockoutOnFailure: true);

        if (!result.Succeeded)
        {
            return Results.Problem(
                "Invalid email or password.",
                statusCode: StatusCodes.Status401Unauthorized);
        }

        return Results.Empty;
    })
    .WithTags("Identity")
    .AllowAnonymous();

app.MapPost("/api/identity/refresh", async (
        RefreshTokenRequest request,
        SignInManager<ApplicationUser> signInManager,
        IOptionsMonitor<BearerTokenOptions> bearerTokenOptions,
        TimeProvider timeProvider) =>
    {
        var protector = bearerTokenOptions
            .Get(IdentityConstants.BearerScheme)
            .RefreshTokenProtector;

        var ticket = protector.Unprotect(request.RefreshToken);

        if (ticket?.Properties?.ExpiresUtc is not { } expiresUtc ||
            timeProvider.GetUtcNow() >= expiresUtc)
        {
            return Results.Challenge();
        }

        var user = await signInManager.ValidateSecurityStampAsync(
            ticket.Principal);

        if (user is not { IsActive: true })
        {
            return Results.Challenge();
        }

        var principal = await signInManager.CreateUserPrincipalAsync(user);

        return Results.SignIn(
            principal,
            authenticationScheme: IdentityConstants.BearerScheme);
    })
    .WithTags("Identity")
    .AllowAnonymous();

app.UseFastEndpoints();
app.MapDefaultEndpoints();

app.MapHub<ClassroomHub>("/hubs/classrooms/{classroomId:guid}");

app.Run();
