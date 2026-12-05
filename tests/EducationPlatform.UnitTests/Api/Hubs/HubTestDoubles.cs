using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Connections.Features;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.SignalR;

namespace EducationPlatform.UnitTests.Api.Hubs;

/// <summary>
/// One SignalR connection. SignalR creates a new hub instance for every call on the same connection,
/// so the tests share one context across several hub instances.
/// </summary>
internal sealed class FakeHubCallerContext : HubCallerContext
{
    private readonly ClaimsPrincipal user;

    public FakeHubCallerContext(Guid userId, string role, Guid? routeClassroomId)
    {
        user = new ClaimsPrincipal(new ClaimsIdentity(
            [
                new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
                new Claim(ClaimTypes.Role, role)
            ],
            "Test"));

        var httpContext = new DefaultHttpContext();

        if (routeClassroomId is Guid classroomId)
        {
            httpContext.Request.RouteValues["classroomId"] = classroomId.ToString();
        }

        Features.Set<IHttpContextFeature>(new HttpContextFeature { HttpContext = httpContext });
    }

    public bool Aborted { get; private set; }

    public override string ConnectionId { get; } = Guid.NewGuid().ToString("N");

    public override string? UserIdentifier => user.FindFirstValue(ClaimTypes.NameIdentifier);

    public override ClaimsPrincipal? User => user;

    public override IDictionary<object, object?> Items { get; } = new Dictionary<object, object?>();

    public override IFeatureCollection Features { get; } = new FeatureCollection();

    public override CancellationToken ConnectionAborted => CancellationToken.None;

    public override void Abort() => Aborted = true;

    private sealed class HttpContextFeature : IHttpContextFeature
    {
        public HttpContext? HttpContext { get; set; }
    }
}

internal sealed record SentMessage(string Target, string Method, object?[] Arguments);

/// <summary>Records every message the hub sends, with who it was sent to.</summary>
internal sealed class RecordingHubClients : IHubCallerClients
{
    public List<SentMessage> Sent { get; } = [];

    public ISingleClientProxy Caller => Proxy("caller");

    IClientProxy IHubCallerClients<IClientProxy>.Caller => Caller;

    public IClientProxy Others => Proxy("others");

    public IClientProxy All => Proxy("all");

    public IClientProxy OthersInGroup(string groupName) => Proxy($"others-in-group:{groupName}");

    public IClientProxy AllExcept(IReadOnlyList<string> excludedConnectionIds) => Proxy("all-except");

    public ISingleClientProxy Client(string connectionId) => Proxy($"client:{connectionId}");

    IClientProxy IHubClients<IClientProxy>.Client(string connectionId) => Client(connectionId);

    public IClientProxy Clients(IReadOnlyList<string> connectionIds) => Proxy("clients");

    public IClientProxy Group(string groupName) => Proxy($"group:{groupName}");

    public IClientProxy GroupExcept(string groupName, IReadOnlyList<string> excludedConnectionIds) =>
        Proxy($"group-except:{groupName}");

    public IClientProxy Groups(IReadOnlyList<string> groupNames) => Proxy("groups");

    public IClientProxy User(string userId) => Proxy($"user:{userId}");

    public IClientProxy Users(IReadOnlyList<string> userIds) => Proxy("users");

    public IEnumerable<SentMessage> To(string target, string method) =>
        Sent.Where(message => message.Target == target && message.Method == method);

    public IEnumerable<SentMessage> Named(string method) =>
        Sent.Where(message => message.Method == method);

    private RecordingProxy Proxy(string target) => new(target, Sent);

    private sealed class RecordingProxy(string target, List<SentMessage> sent) : ISingleClientProxy
    {
        public Task SendCoreAsync(string method, object?[] args, CancellationToken cancellationToken = default)
        {
            sent.Add(new SentMessage(target, method, args));
            return Task.CompletedTask;
        }

        public Task<T> InvokeCoreAsync<T>(string method, object?[] args, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }
}

internal sealed class RecordingGroupManager : IGroupManager
{
    public HashSet<(string ConnectionId, string GroupName)> Memberships { get; } = [];

    public Task AddToGroupAsync(string connectionId, string groupName, CancellationToken cancellationToken = default)
    {
        Memberships.Add((connectionId, groupName));
        return Task.CompletedTask;
    }

    public Task RemoveFromGroupAsync(string connectionId, string groupName, CancellationToken cancellationToken = default)
    {
        Memberships.Remove((connectionId, groupName));
        return Task.CompletedTask;
    }
}
