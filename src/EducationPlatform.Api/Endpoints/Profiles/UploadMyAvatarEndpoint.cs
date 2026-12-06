using EducationPlatform.Api.Endpoints.Profiles.DTO;
using EducationPlatform.Api.Endpoints.Materials;
using EducationPlatform.Application.Profiles.UseCases.Commands.UploadMyAvatar;
using FastEndpoints;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace EducationPlatform.Api.Endpoints.Profiles;

/// <summary><c>PUT /api/me/avatar</c>: one picture, scanned and resized in the background (014 US1 AC3).</summary>
public sealed class UploadMyAvatarEndpoint(ISender sender) : Endpoint<UploadMyAvatarRequest, UploadMyAvatarResponse>
{
    /// <summary>2 MB of file plus 64 KB for the form; larger bodies get 413 before the form is read.</summary>
    public const long MaxRequestBodyBytes = (2 * 1024 * 1024) + (64 * 1024);

    public override void Configure()
    {
        Put("/api/me/avatar");
        Policies("AuthenticatedUser");
        AllowFileUploads();
        Options(builder => builder
            .WithMetadata(new RequestSizeLimitAttribute(MaxRequestBodyBytes))
            .AddEndpointFilter(RejectOversizedBodyAsync));
    }

    /// <summary>Answers 413 from <c>Content-Length</c>, as 012's upload does.</summary>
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
                "A picture can be at most 2 MB.",
                httpContext.RequestAborted);
            return Results.Empty;
        }

        return await next(context);
    }

    public override async Task HandleAsync(UploadMyAvatarRequest req, CancellationToken ct)
    {
        if (req.File is null)
        {
            await SendFileProblemAsync(UploadMyAvatarError.EmptyFile, ct);
            return;
        }

        UploadMyAvatarResult result;
        await using (var content = new MemoryStream())
        {
            // The type check needs a seekable stream; the body is at most 2 MB.
            await using (var upload = req.File.OpenReadStream())
            {
                await upload.CopyToAsync(content, ct);
            }

            content.Position = 0;
            result = await sender.Send(new UploadMyAvatarCommand(req.File.FileName, content, content.Length), ct);
        }

        switch (result.Error)
        {
            case null:
                await Send.ResponseAsync(
                    new UploadMyAvatarResponse(result.AvatarStatus!.Value.ToString()),
                    StatusCodes.Status202Accepted,
                    ct);
                return;

            case UploadMyAvatarError.NotFound:
                await ProfileProblems.NotFoundAsync(HttpContext, ct);
                return;

            case UploadMyAvatarError.EmptyFile:
            case UploadMyAvatarError.TooLarge:
            case UploadMyAvatarError.TypeNotAllowed:
            case UploadMyAvatarError.ContentMismatch:
                await SendFileProblemAsync(result.Error.Value, ct);
                return;

            default:
                throw new InvalidOperationException($"Unexpected upload avatar error: {result.Error}");
        }
    }

    private Task SendFileProblemAsync(UploadMyAvatarError error, CancellationToken ct) =>
        CourseContentProblems.SendAsync(
            HttpContext,
            StatusCodes.Status400BadRequest,
            error.ToString(),
            "The picture was not accepted.",
            error switch
            {
                UploadMyAvatarError.TooLarge => "A picture can be at most 2 MB.",
                UploadMyAvatarError.EmptyFile => "The file is empty or missing.",
                UploadMyAvatarError.TypeNotAllowed => "Allowed types: JPEG, PNG and WebP.",
                _ => "The file's content does not match its extension."
            },
            ct);
}
