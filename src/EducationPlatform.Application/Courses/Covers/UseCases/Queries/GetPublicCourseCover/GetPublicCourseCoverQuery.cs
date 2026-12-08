using MediatR;

namespace EducationPlatform.Application.Courses.Covers.UseCases.Queries.GetPublicCourseCover;

/// <summary>One size (<c>card</c> or <c>banner</c>) of a Published course's current cover (019 research R5).</summary>
public sealed record GetPublicCourseCoverQuery(Guid CourseId, Guid CoverId, string Size)
    : IRequest<GetPublicCourseCoverResult>;
