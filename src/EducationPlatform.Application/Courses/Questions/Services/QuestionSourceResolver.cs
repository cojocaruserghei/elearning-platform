using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.Courses.Questions.Models;
using EducationPlatform.Application.LiveClassrooms.Access;
using EducationPlatform.Application.LiveClassrooms.Interfaces;
using EducationPlatform.Application.Recordings.Interfaces;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;

namespace EducationPlatform.Application.Courses.Questions.Services;

public enum QuestionSourceError
{
    /// <summary>Missing, in another course, or not something the student can open.</summary>
    InvalidSource,

    /// <summary>After the end of the recording.</summary>
    InvalidSourceTime
}

/// <summary><paramref name="Source"/> is set exactly when <paramref name="Error"/> is null.</summary>
public sealed record QuestionSourceResolution(QuestionSource? Source, QuestionSourceError? Error);

/// <summary>
/// Checks what a question points to and keeps its name as it is now (029 FR-003 to FR-006, research R7). The
/// caller has already been found to be an enrolled student of the course, which is what recordings, documents
/// and the FAQ ask for; a chat has its own access check.
/// </summary>
public sealed class QuestionSourceResolver(
    ISessionRecordingRepository recordings,
    ICourseMaterialRepository materials,
    ICourseFaqRepository faq,
    IClassroomMessageRepository messages,
    IClassroomAccessService classroomAccess,
    IClassroomBlockStore blocks)
{
    private static readonly QuestionSourceResolution Invalid = new(null, QuestionSourceError.InvalidSource);

    public Task<QuestionSourceResolution> ResolveAsync(
        Guid courseId,
        QuestionSourceChoice choice,
        CancellationToken cancellationToken) => choice.Kind switch
        {
            QuestionSourceKind.Recording => RecordingAsync(courseId, choice, cancellationToken),
            QuestionSourceKind.Document => DocumentAsync(courseId, choice.ItemId, cancellationToken),
            QuestionSourceKind.Faq => FaqAsync(courseId, choice.ItemId, cancellationToken),
            QuestionSourceKind.ChatMessage => ChatMessageAsync(courseId, choice.ItemId, cancellationToken),
            _ => throw new ArgumentOutOfRangeException(nameof(choice), choice.Kind, "Unknown kind of source.")
        };

    private async Task<QuestionSourceResolution> RecordingAsync(
        Guid courseId,
        QuestionSourceChoice choice,
        CancellationToken cancellationToken)
    {
        var context = await recordings.GetContextAsync(choice.ItemId, cancellationToken);
        if (context is null || context.CourseId != courseId || context.Recording.Status != RecordingStatus.Ready)
        {
            return Invalid;
        }

        return choice.TimeSeconds > (context.Recording.DurationSeconds ?? 0)
            ? new QuestionSourceResolution(null, QuestionSourceError.InvalidSourceTime)
            : Valid(QuestionSource.ForRecording(choice.ItemId, context.SessionTitle, choice.TimeSeconds));
    }

    private async Task<QuestionSourceResolution> DocumentAsync(
        Guid courseId,
        Guid materialId,
        CancellationToken cancellationToken)
    {
        var material = await materials.GetByIdAsync(courseId, materialId, cancellationToken);
        return material is { ScanStatus: ScanStatus.Clean }
            ? Valid(QuestionSource.ForDocument(material.Id, material.DisplayName))
            : Invalid;
    }

    private async Task<QuestionSourceResolution> FaqAsync(
        Guid courseId,
        Guid itemId,
        CancellationToken cancellationToken)
    {
        var item = await faq.GetByIdAsync(courseId, itemId, cancellationToken);
        return item is null ? Invalid : Valid(QuestionSource.ForFaq(item.Id, item.Question));
    }

    private async Task<QuestionSourceResolution> ChatMessageAsync(
        Guid courseId,
        Guid messageId,
        CancellationToken cancellationToken)
    {
        var message = await messages.GetByIdAsync(messageId, cancellationToken);
        if (message is null)
        {
            return Invalid;
        }

        var access = (await classroomAccess.CheckAsync(message.ClassroomId, cancellationToken)).Access;
        if (access is null ||
            access.Session.CourseId != courseId ||
            (!access.IsModerator &&
                await blocks.IsBlockedAsync(message.ClassroomId, access.UserId, cancellationToken)))
        {
            return Invalid;
        }

        var excerpt = message.Content;
        if (excerpt.Length == 0 && message.SharedMaterialId is { } materialId)
        {
            var cards = await messages.GetSharedMaterialCardsAsync([materialId], cancellationToken);
            excerpt = cards.TryGetValue(materialId, out var card) ? card.FileName : string.Empty;
        }

        // A message whose only content was a document that is gone has nothing left to ask about.
        return excerpt.Length == 0
            ? Invalid
            : Valid(QuestionSource.ForChatMessage(
                message.Id,
                message.ClassroomId,
                access.Session.Title,
                message.SenderDisplayName,
                excerpt));
    }

    private static QuestionSourceResolution Valid(QuestionSource source) => new(source, null);
}
