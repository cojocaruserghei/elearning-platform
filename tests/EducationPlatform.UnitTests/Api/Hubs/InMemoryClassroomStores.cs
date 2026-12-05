using EducationPlatform.Application.LiveClassrooms.DTO;
using EducationPlatform.Application.LiveClassrooms.Interfaces;

namespace EducationPlatform.UnitTests.Api.Hubs;

/// <summary>Same contract as the Redis presence store, kept in memory.</summary>
internal sealed class InMemoryPresenceStore : IClassroomPresenceStore
{
    private readonly Dictionary<(Guid Classroom, Guid Participant), HashSet<string>> connections = [];
    private readonly Dictionary<(Guid Classroom, Guid Participant), string> names = [];

    public IReadOnlyCollection<ClassroomParticipant> Participants(Guid classroomId) =>
        names
            .Where(entry => entry.Key.Classroom == classroomId)
            .Select(entry => new ClassroomParticipant(entry.Key.Participant, entry.Value))
            .ToArray();

    public IReadOnlyCollection<string> ConnectionsOf(Guid classroomId, Guid participantId) =>
        connections.TryGetValue((classroomId, participantId), out var set) ? set.ToArray() : [];

    public Task<bool> AddConnectionAsync(
        Guid classroomId,
        Guid participantId,
        string displayName,
        string connectionId,
        CancellationToken cancellationToken = default)
    {
        var key = (classroomId, participantId);

        if (!connections.TryGetValue(key, out var set))
        {
            connections[key] = set = [];
        }

        var isFirst = set.Add(connectionId) && set.Count == 1;

        if (isFirst)
        {
            names[key] = displayName.Trim();
        }

        return Task.FromResult(isFirst);
    }

    public Task<bool> RemoveConnectionAsync(
        Guid classroomId,
        Guid participantId,
        string connectionId,
        CancellationToken cancellationToken = default)
    {
        var key = (classroomId, participantId);

        if (!connections.TryGetValue(key, out var set) || !set.Remove(connectionId) || set.Count > 0)
        {
            return Task.FromResult(false);
        }

        connections.Remove(key);
        names.Remove(key);
        return Task.FromResult(true);
    }

    public Task<IReadOnlyCollection<ClassroomParticipant>> GetParticipantsAsync(
        Guid classroomId,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(Participants(classroomId));

    public Task ClearAsync(Guid classroomId, CancellationToken cancellationToken = default)
    {
        foreach (var key in names.Keys.Where(key => key.Classroom == classroomId).ToArray())
        {
            names.Remove(key);
            connections.Remove(key);
        }

        return Task.CompletedTask;
    }
}

/// <summary>Same contract as the Redis hand-raise store, kept in memory.</summary>
internal sealed class InMemoryHandRaiseStore : IClassroomHandRaiseStore
{
    private readonly List<(Guid Classroom, RaisedHand Hand)> hands = [];

    public IReadOnlyCollection<RaisedHand> Hands(Guid classroomId) =>
        hands
            .Where(entry => entry.Classroom == classroomId)
            .Select(entry => entry.Hand)
            .OrderBy(hand => hand.RaisedAt)
            .ToArray();

    public Task<bool> RaiseHandAsync(
        Guid classroomId,
        Guid participantId,
        string displayName,
        DateTimeOffset raisedAt,
        CancellationToken cancellationToken = default)
    {
        if (hands.Any(entry => entry.Classroom == classroomId && entry.Hand.UserId == participantId))
        {
            return Task.FromResult(false);
        }

        hands.Add((classroomId, new RaisedHand(participantId, displayName.Trim(), raisedAt)));
        return Task.FromResult(true);
    }

    public Task<bool> LowerHandAsync(
        Guid classroomId,
        Guid participantId,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(hands.RemoveAll(entry => entry.Classroom == classroomId && entry.Hand.UserId == participantId) > 0);

    public Task<IReadOnlyCollection<RaisedHand>> GetRaisedHandsAsync(
        Guid classroomId,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(Hands(classroomId));

    public Task ClearAsync(Guid classroomId, CancellationToken cancellationToken = default)
    {
        hands.RemoveAll(entry => entry.Classroom == classroomId);
        return Task.CompletedTask;
    }
}
