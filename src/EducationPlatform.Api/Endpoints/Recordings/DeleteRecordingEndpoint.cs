using EducationPlatform.Api.Endpoints.Materials;
using EducationPlatform.Application.Recordings.UseCases.Commands.DeleteRecording;
using FastEndpoints;
using MediatR;

namespace EducationPlatform.Api.Endpoints.Recordings;

/// <summary><c>DELETE /api/recordings/{recordingId}</c>: Admins only (spec 013 US3, research R12).</summary>
public sealed class DeleteRecordingEndpoint(ISender sender) : EndpointWithoutRequest
{
    public override void Configure()
    {
        Delete("/api/recordings/{RecordingId:guid}");
        Policies("AdminOnly");
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var result = await sender.Send(new DeleteRecordingCommand(Route<Guid>("RecordingId")), ct);

        switch (result.Error)
        {
            case null:
                await Send.NoContentAsync(ct);
                return;

            case DeleteRecordingError.NotFound:
                await CourseContentProblems.NotFoundAsync(HttpContext, ct);
                return;

            case DeleteRecordingError.RecordingInProgress:
                await CourseContentProblems.SendAsync(
                    HttpContext,
                    StatusCodes.Status409Conflict,
                    "RecordingInProgress",
                    "Recording is in progress.",
                    "A recording can be deleted once it is ready or has failed.",
                    ct);
                return;

            case DeleteRecordingError.ConcurrentChange:
                await CourseContentProblems.SendAsync(
                    HttpContext,
                    StatusCodes.Status409Conflict,
                    "ConcurrentChange",
                    "Recording changed.",
                    "The recording was changed by another request. Reload and try again.",
                    ct);
                return;

            default:
                throw new InvalidOperationException($"Unexpected delete recording error: {result.Error}");
        }
    }
}
