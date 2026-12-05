using System.Net.Http.Json;
using System.Text.Json.Serialization;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;

namespace EducationPlatform.IntegrationTests;

/// <summary>
/// A Mailpit container (the same image as compose.yaml): SMTP on <see cref="SmtpPort"/>, and an HTTP
/// API that the tests read messages through.
/// </summary>
public sealed class MailpitFixture : IAsyncLifetime
{
    private const string Image = "axllent/mailpit:latest";
    private const int SmtpContainerPort = 1025;
    private const int HttpContainerPort = 8025;

    private readonly IContainer container = new ContainerBuilder(Image)
        .WithPortBinding(SmtpContainerPort, assignRandomHostPort: true)
        .WithPortBinding(HttpContainerPort, assignRandomHostPort: true)
        .WithWaitStrategy(Wait.ForUnixContainer()
            .UntilHttpRequestIsSucceeded(request => request.ForPort(HttpContainerPort).ForPath("/api/v1/info")))
        .Build();

    private HttpClient? http;

    public string Host => container.Hostname;

    public int SmtpPort => container.GetMappedPublicPort(SmtpContainerPort);

    public HttpClient Http => http ?? throw new InvalidOperationException("Mailpit has not started.");

    public async Task InitializeAsync()
    {
        await container.StartAsync();
        http = new HttpClient
        {
            BaseAddress = new Uri($"http://{container.Hostname}:{container.GetMappedPublicPort(HttpContainerPort)}/")
        };
    }

    public async Task DisposeAsync()
    {
        http?.Dispose();
        await container.DisposeAsync();
    }

    public async Task<IReadOnlyList<MailpitSummary>> ListMessagesAsync()
    {
        var list = await Http.GetFromJsonAsync<MailpitList>("api/v1/messages?limit=500");
        return list?.Messages ?? [];
    }

    public Task<MailpitMessage?> GetMessageAsync(string id) =>
        Http.GetFromJsonAsync<MailpitMessage>($"api/v1/message/{id}");

    public Task<Dictionary<string, string[]>?> GetHeadersAsync(string id) =>
        Http.GetFromJsonAsync<Dictionary<string, string[]>>($"api/v1/message/{id}/headers");

    public sealed record MailpitList([property: JsonPropertyName("messages")] List<MailpitSummary> Messages);

    public sealed record MailpitSummary(
        [property: JsonPropertyName("ID")] string Id,
        [property: JsonPropertyName("Subject")] string Subject,
        [property: JsonPropertyName("To")] List<MailpitAddress> To);

    public sealed record MailpitAddress(
        [property: JsonPropertyName("Name")] string Name,
        [property: JsonPropertyName("Address")] string Address);

    public sealed record MailpitMessage(
        [property: JsonPropertyName("Subject")] string Subject,
        [property: JsonPropertyName("From")] MailpitAddress From,
        [property: JsonPropertyName("HTML")] string Html,
        [property: JsonPropertyName("Text")] string Text);
}
