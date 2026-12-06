using EducationPlatform.Api.Endpoints.Materials.DTO;
using EducationPlatform.Application.Courses.Materials.UseCases.Commands.UploadCourseMaterial;
using EducationPlatform.Domain.Entities;
using FastEndpoints;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace EducationPlatform.Api.Endpoints.Materials;

/// <summary><c>POST /api/courses/{courseId}/materials</c>: one file per request (spec 012 US1).</summary>
public sealed class UploadCourseMaterialEndpoint(ISender sender)
    : Endpoint<UploadCourseMaterialRequest, MaterialResponse>
{
    /// <summary>25 MB of file plus 64 KB for the form's other parts; Kestrel answers 413 above it.</summary>
    public const long MaxRequestBodyBytes = CourseMaterial.MaxSizeBytes + (64 * 1024);

    public override void Configure()
    {
        Post("/api/courses/{CourseId:guid}/materials");
        Policies("AuthenticatedUser");
        AllowFileUploads();
        Options(builder => builder
            .WithMetadata(new RequestSizeLimitAttribute(MaxRequestBodyBytes))
            .AddEndpointFilter(RejectOversizedBodyAsync));
    }

    /// <summary>
    /// Answers 413 from <c>Content-Length</c> before the form is read (contracts/materials-api.md).
    /// Without it, Kestrel's limit fires inside form binding, which FastEndpoints reports as a generic 400.
    /// </summary>
    public static async ValueTask<object?> RejectOversizedBodyAsync(
        EndpointFilterInvocationContext context,
        EndpointFilterDelegate next)
    {
        var httpContext = context.HttpContext;
        if (httpContext.Request.ContentLength > MaxRequestBodyBytes)
        {
            await CourseContentProblems.SendAsync(
                httpContext,
                StatusCodes.Status413PayloadTooLarge,
                "PayloadTooLarge",
                "Request is too large.",
                "A material can be at most 25 MB.",
                httpContext.RequestAborted);
            return Results.Empty;
        }

        return await next(context);
    }

    public override async Task HandleAsync(UploadCourseMaterialRequest req, CancellationToken ct)
    {
        var courseId = Route<Guid>("CourseId");

        if (req.File is null)
        {
            await SendFileProblemAsync(UploadCourseMaterialError.EmptyFile, ct);
            return;
        }

        UploadCourseMaterialResult result;
        await using (var content = req.File.OpenReadStream())
        {
            result = await sender.Send(
                new UploadCourseMaterialCommand(
                    courseId,
                    content,
                    req.File.FileName,
                    req.File.Length,
                    req.Title,
                    req.Description),
                ct);
        }

        if (!result.Succeeded)
        {
            await SendErrorAsync(result, ct);
            return;
        }

        var material = result.Material!;
        HttpContext.Response.Headers.Location = $"/api/courses/{material.CourseId}/materials/{material.Id}";
        await Send.ResponseAsync(MaterialResponse.From(material), StatusCodes.Status201Created, ct);
    }

    private Task SendErrorAsync(UploadCourseMaterialResult result, CancellationToken ct)
    {
        switch (result.Error)
        {
            case UploadCourseMaterialError.NotFound:
                return CourseContentProblems.NotFoundAsync(HttpContext, ct);

            case UploadCourseMaterialError.Forbidden:
                return CourseContentProblems.ForbiddenAsync(HttpContext, ct);

            case UploadCourseMaterialError.CourseArchived:
                return CourseContentProblems.CourseArchivedAsync(HttpContext, ct);

            case UploadCourseMaterialError.QuotaExceeded:
                var quota = result.Quota!;
                return CourseContentProblems.SendAsync(
                    HttpContext,
                    StatusCodes.Status409Conflict,
                    "QuotaExceeded",
                    "Course storage is full.",
                    "The file does not fit in the course's storage quota.",
                    ct,
                    new Dictionary<string, object?>
                    {
                        ["quotaBytes"] = quota.QuotaBytes,
                        ["usedBytes"] = quota.UsedBytes,
                        ["remainingBytes"] = quota.RemainingBytes
                    });

            case UploadCourseMaterialError.TooLarge:
            case UploadCourseMaterialError.EmptyFile:
            case UploadCourseMaterialError.ExtensionNotAllowed:
            case UploadCourseMaterialError.ContentMismatch:
                return SendFileProblemAsync(result.Error.Value, ct);

            default:
                throw new InvalidOperationException($"Unexpected upload material error: {result.Error}");
        }
    }

    // research R4: 400 with one reason.
    private Task SendFileProblemAsync(UploadCourseMaterialError error, CancellationToken ct) =>
        CourseContentProblems.SendAsync(
            HttpContext,
            StatusCodes.Status400BadRequest,
            error.ToString(),
            "The file was not accepted.",
            error switch
            {
                UploadCourseMaterialError.TooLarge => "Files can be at most 25 MB.",
                UploadCourseMaterialError.EmptyFile => "The file is empty or missing.",
                UploadCourseMaterialError.ExtensionNotAllowed =>
                    "Allowed types: PDF, Word, Excel, PowerPoint, PNG, JPEG, GIF and WebP.",
                _ => "The file's content does not match its extension."
            },
            ct);
}
