using System.Collections.Concurrent;
using Microsoft.AspNetCore.SignalR;

namespace EducationPlatform.Api.Hubs;

/// <summary>
/// The classroom connections this API instance holds, so it can close a removed participant's ones
/// (004 FR-011a). Each instance learns about removals through the eviction channel.
/// </summary>
public sealed class ClassroomConnectionRegistry
{
    private readonly ConcurrentDictionary<string, Entry> connections = new();

    public void Register(Guid classroomId, Guid participantId, HubCallerContext context) =>
        connections[context.ConnectionId] = new Entry(classroomId, participantId, context);

    public void Unregister(string connectionId) =>
        connections.TryRemove(connectionId, out _);

    /// <returns>How many connections were closed.</returns>
    public int Abort(Guid classroomId, Guid participantId)
    {
        var aborted = 0;

        foreach (var (connectionId, entry) in connections)
        {
            if (entry.ClassroomId == classroomId &&
                entry.ParticipantId == participantId &&
                connections.TryRemove(connectionId, out _))
            {
                entry.Context.Abort();
                aborted++;
            }
        }

        return aborted;
    }

    private sealed record Entry(Guid ClassroomId, Guid ParticipantId, HubCallerContext Context);
}
