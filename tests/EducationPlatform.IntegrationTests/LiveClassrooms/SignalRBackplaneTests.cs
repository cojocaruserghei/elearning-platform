using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace EducationPlatform.IntegrationTests.LiveClassrooms;

/// <summary>
/// Smoke test of the Redis backplane (004 T046): a group message sent on one API instance reaches a
/// client connected to another. Both instances configure SignalR the way Program.cs does.
/// </summary>
[Collection(RedisCollection.Name)]
public sealed class SignalRBackplaneTests(RedisFixture fixture)
{
    [Fact]
    public async Task GroupMessage_SentOnOneInstance_ReachesAClientOnTheOther()
    {
        await using var first = await StartInstanceAsync();
        await using var second = await StartInstanceAsync();
        var group = $"classroom-{Guid.NewGuid():N}";

        await using var sender = await ConnectAsync(first.GetTestServer());
        await using var receiver = await ConnectAsync(second.GetTestServer());
        var received = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        receiver.On<string>("MessageReceived", message => received.TrySetResult(message));

        await sender.InvokeAsync(nameof(BackplaneHub.Join), group);
        await receiver.InvokeAsync(nameof(BackplaneHub.Join), group);
        await sender.InvokeAsync(nameof(BackplaneHub.Send), group, "Hello from the first instance");

        Assert.Equal("Hello from the first instance", await received.Task.WaitAsync(TimeSpan.FromSeconds(10)));
    }

    private async Task<WebApplication> StartInstanceAsync()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddSignalR().AddStackExchangeRedis(fixture.ConnectionString);

        var app = builder.Build();
        app.MapHub<BackplaneHub>("/hubs/backplane");
        await app.StartAsync();
        return app;
    }

    private static async Task<HubConnection> ConnectAsync(TestServer server)
    {
        var connection = new HubConnectionBuilder()
            .WithUrl(
                new Uri(server.BaseAddress, "hubs/backplane"),
                HttpTransportType.LongPolling,
                options => options.HttpMessageHandlerFactory = _ => server.CreateHandler())
            .Build();

        await connection.StartAsync();
        return connection;
    }

    public sealed class BackplaneHub : Hub
    {
        public Task Join(string group) => Groups.AddToGroupAsync(Context.ConnectionId, group);

        public Task Send(string group, string message) =>
            Clients.Group(group).SendAsync("MessageReceived", message);
    }
}
