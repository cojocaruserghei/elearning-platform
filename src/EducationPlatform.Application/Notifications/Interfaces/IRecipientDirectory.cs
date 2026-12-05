namespace EducationPlatform.Application.Notifications.Interfaces;

public interface IRecipientDirectory
{
    /// <summary>
    /// The users among <paramref name="userIds"/> that exist and are active, with their email choice,
    /// in one query (research R3). Unknown and deactivated users are left out.
    /// </summary>
    Task<IReadOnlyList<Recipient>> GetActiveRecipientsAsync(
        IReadOnlyCollection<Guid> userIds,
        CancellationToken cancellationToken = default);

    /// <summary>Whether the user exists (active or not).</summary>
    Task<bool> ExistsAsync(Guid userId, CancellationToken cancellationToken = default);
}
