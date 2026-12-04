namespace EducationPlatform.Application.Common.Jobs;

/// <summary>
/// Marker for a background job payload. Implement it with a record that holds IDs and simple values
/// only (no emails, names or tokens): payloads are stored as JSON in the job storage. The handler
/// reloads current data by ID when the job runs.
/// </summary>
public interface IJob;
