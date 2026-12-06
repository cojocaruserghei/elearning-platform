namespace EducationPlatform.Application.LiveClassrooms.DTO;

/// <summary>
/// A document shared in the chat (017 data-model.md <c>SharedMaterialCard</c>). <see cref="ScanStatus"/> is
/// the material's status name: <c>Pending</c>, <c>Clean</c> or <c>Infected</c>.
/// </summary>
public sealed record SharedMaterialCard(
    Guid Id,
    string FileName,
    string ContentType,
    long SizeBytes,
    string ScanStatus);
