using EducationPlatform.Api.Endpoints.Courses.DTO;
using EducationPlatform.Api.Endpoints.Materials;
using EducationPlatform.Application.Courses.Covers.UseCases.Commands.UploadCourseCover;
using FastEndpoints;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace EducationPlatform.Api.Endpoints.Courses;

/// <summary>
/// <c>PUT /api/courses/{id}/cover</c>: one picture and its 16:9 area, scanned and cropped in the background
/// (019 contracts/course-cover-api.md). The owner or an Admin.
/// </summary>
public sealed class UploadCourseCoverEndpoint(ISender sender) : Endpoint<UploadCourseCoverRequest, UploadCourseCoverResponse>
{
    /// <summary>5 MB of file plus 64 KB for the form; larger bodies get 413 before the form is read.</summary>
    public const long MaxRequestBodyBytes = (5 * 1024 * 1024) + (64 * 1024);

    public override void Configure()
    {
        Put("/api/courses/{id:guid}/cover");
        Policies("TeacherOrAdmin");
        AllowFileUploads();
        Options(builder => builder
            .WithMetadata(new RequestSizeLimitAttribute(MaxRequestBodyBytes))
            .AddEndpointFilter(RejectOversizedBodyAsync));
    }

    /// <summary>Answers 413 from <c>Content-Length</c>, as the avatar upload does.</summary>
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
                "A picture can be at most 5 MB.",
                httpContext.RequestAborted);
            return Results.Empty;
        }

        return await next(context);
    }

    public override async Task HandleAsync(UploadCourseCoverRequest req, CancellationToken ct)
    {
        if (req.File is null || req.File.Length == 0)
        {
            await SendFileProblemAsync(UploadCourseCoverError.EmptyFile, ct);
            return;
        }

        UploadCourseCoverResult result;
        await using (var content = new MemoryStream())
        {
            // The type check needs a seekable stream; the body is at most 5 MB.
            await using (var upload = req.File.OpenReadStream())
            {
                await upload.CopyToAsync(content, ct);
            }

            content.Position = 0;
            result = await sender.Send(
                new UploadCourseCoverCommand(
                    req.Id,
                    content,
                    content.Length,
                    req.CropX,
                    req.CropY,
                    req.CropWidth,
                    req.CropHeight),
                ct);
        }

        switch (result.Error)
        {
            case null:
                await Send.ResponseAsync(
                    new UploadCourseCoverResponse(result.CoverUploadStatus!.Value.ToString()),
                    StatusCodes.Status202Accepted,
                    ct);
                return;

            case UploadCourseCoverError.NotFound:
                await CourseContentProblems.NotFoundAsync(HttpContext, ct);
                return;

            case UploadCourseCoverError.Forbidden:
                await CourseContentProblems.ForbiddenAsync(HttpContext, ct);
                return;

            case UploadCourseCoverError.EmptyFile:
            case UploadCourseCoverError.UnsupportedType:
            case UploadCourseCoverError.InvalidCrop:
                await SendFileProblemAsync(result.Error.Value, ct);
                return;

            default:
                throw new InvalidOperationException($"Unexpected upload cover error: {result.Error}");
        }
    }

    private Task SendFileProblemAsync(UploadCourseCoverError error, CancellationToken ct) =>
        CourseContentProblems.SendAsync(
            HttpContext,
            StatusCodes.Status400BadRequest,
            error.ToString(),
            "The picture was not accepted.",
            error switch
            {
                UploadCourseCoverError.EmptyFile => "The file is empty or missing.",
                UploadCourseCoverError.UnsupportedType => "Allowed types: JPEG, PNG and WebP.",
                _ => "The cover area must be 16:9 and at least 640 x 360 pixels."
            },
            ct);
}
