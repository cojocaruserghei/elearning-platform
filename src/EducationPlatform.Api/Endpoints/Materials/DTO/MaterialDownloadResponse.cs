namespace EducationPlatform.Api.Endpoints.Materials.DTO;

/// <summary>A signed URL valid for 5 minutes (research R9).</summary>
public sealed record MaterialDownloadResponse(string Url, DateTimeOffset ExpiresAt);
