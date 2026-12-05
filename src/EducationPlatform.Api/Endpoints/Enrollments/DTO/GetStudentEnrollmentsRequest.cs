namespace EducationPlatform.Api.Endpoints.Enrollments.DTO;

public sealed class GetStudentEnrollmentsRequest
{
    public Guid Id { get; set; }

    public int PageNumber { get; set; } = 1;

    public int PageSize { get; set; } = 20;
}
