namespace EducationPlatform.Api.Endpoints.Materials.DTO;

/// <summary>Newest first; <c>usage</c> is null for students (contracts/materials-api.md).</summary>
public sealed record GetCourseMaterialsResponse(
    IReadOnlyList<MaterialResponse> Materials,
    MaterialUsageResponse? Usage);

public sealed record MaterialUsageResponse(long UsedBytes, long QuotaBytes);
