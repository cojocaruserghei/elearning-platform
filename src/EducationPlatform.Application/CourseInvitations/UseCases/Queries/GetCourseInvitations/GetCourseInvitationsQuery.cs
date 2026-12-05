using EducationPlatform.Domain.Enums;
using MediatR;

namespace EducationPlatform.Application.CourseInvitations.UseCases.Queries.GetCourseInvitations;

/// <summary>
/// Spec 008 User Story 4: one page of a course's invitations for its teacher, newest first.
/// <see cref="Status"/> filters by the shown status (data-model.md "Validity").
/// </summary>
public sealed record GetCourseInvitationsQuery(
    Guid CourseId,
    InvitationStatus? Status,
    int PageNumber,
    int PageSize) : IRequest<GetCourseInvitationsResult>;
