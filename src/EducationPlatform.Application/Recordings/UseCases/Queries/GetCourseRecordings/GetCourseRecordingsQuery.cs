using MediatR;

namespace EducationPlatform.Application.Recordings.UseCases.Queries.GetCourseRecordings;

public sealed record GetCourseRecordingsQuery(Guid CourseId) : IRequest<GetCourseRecordingsResult>;
