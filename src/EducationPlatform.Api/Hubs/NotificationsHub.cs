using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace EducationPlatform.Api.Hubs;

/// <summary>
/// 022: the send-only, per-user notifications hub (contracts/notifications-hub.md). It has no client
/// methods; the server picks each message's recipient from the notification itself.
/// </summary>
[Authorize(Roles = "Admin,Teacher,Student")]
public sealed class NotificationsHub : Hub
{
}
