using EducationPlatform.Application.LiveClassrooms.DTO;

namespace EducationPlatform.Application.LiveClassrooms.UseCases.Queries.GetClassroomChatHistory;

public sealed record GetClassroomChatHistoryResult(
    IReadOnlyList<ClassroomChatMessage>? Items,
    int TotalCount,
    int PageNumber,
    int PageSize,
    GetClassroomChatHistoryError? Error)
{
    public bool Succeeded => Items is not null;

    public int TotalPages =>
        PageSize == 0 ? 0 : (int)Math.Ceiling((double)TotalCount / PageSize);

    public static GetClassroomChatHistoryResult Success(
        IReadOnlyList<ClassroomChatMessage> items,
        int totalCount,
        int pageNumber,
        int pageSize) =>
        new(items, totalCount, pageNumber, pageSize, null);

    public static GetClassroomChatHistoryResult Failure(GetClassroomChatHistoryError error) =>
        new(null, 0, 0, 0, error);
}
