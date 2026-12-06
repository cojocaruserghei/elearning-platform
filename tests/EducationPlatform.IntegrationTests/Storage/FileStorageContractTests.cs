using System.Net;
using System.Text;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Infrastructure.Storage;
using Microsoft.Extensions.Options;
using Testcontainers.Azurite;

namespace EducationPlatform.IntegrationTests.Storage;

/// <summary>
/// The same <see cref="IFileStorage"/> contract on RustFS (S3) and Azurite (Azure Blob): spec 012 FR-001,
/// SC-003, research R9.
/// </summary>
public abstract class FileStorageContractTests
{
    protected abstract IFileStorage Storage { get; }

    [Fact]
    public async Task Put_ThenOpen_ReturnsTheBytes()
    {
        var key = NewKey();
        var bytes = Encoding.UTF8.GetBytes("hello course");

        await Storage.PutAsync(key, new MemoryStream(bytes), "application/pdf", CancellationToken.None);

        await using var stream = await Storage.OpenReadAsync(key, CancellationToken.None);
        using var copy = new MemoryStream();
        await stream.CopyToAsync(copy);
        Assert.Equal(bytes, copy.ToArray());
    }

    [Fact]
    public async Task Open_MissingObject_ThrowsFileNotFound() =>
        await Assert.ThrowsAsync<FileNotFoundException>(() => Storage.OpenReadAsync(NewKey(), CancellationToken.None));

    [Fact]
    public async Task Delete_RemovesTheObject_AndASecondDeleteSucceeds()
    {
        var key = NewKey();
        await Storage.PutAsync(key, new MemoryStream([1, 2, 3]), "image/png", CancellationToken.None);

        await Storage.DeleteAsync(key, CancellationToken.None);
        await Storage.DeleteAsync(key, CancellationToken.None);

        await Assert.ThrowsAsync<FileNotFoundException>(() => Storage.OpenReadAsync(key, CancellationToken.None));
    }

    [Fact]
    public async Task SignedUrl_DownloadsAsAttachmentWithTheFileNameAndType()
    {
        var key = NewKey();
        var bytes = Encoding.UTF8.GetBytes("slides");
        await Storage.PutAsync(key, new MemoryStream(bytes), "application/octet-stream", CancellationToken.None);

        var signed = Storage.GetReadUrl(key, "Отчёт \"final\".pdf", "application/pdf", TimeSpan.FromMinutes(5));

        using var http = new HttpClient();
        using var response = await http.GetAsync(signed.Url);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(bytes, await response.Content.ReadAsByteArrayAsync());
        Assert.Equal("application/pdf", response.Content.Headers.ContentType?.MediaType);

        var disposition = response.Content.Headers.ContentDisposition;
        Assert.NotNull(disposition);
        Assert.Equal("attachment", disposition.DispositionType);
        Assert.Equal("Отчёт \"final\".pdf", disposition.FileNameStar);
    }

    [Fact]
    public async Task SignedUrl_AfterItExpires_IsRefused()
    {
        var key = NewKey();
        await Storage.PutAsync(key, new MemoryStream([1]), "application/pdf", CancellationToken.None);

        var signed = Storage.GetReadUrl(key, "a.pdf", "application/pdf", TimeSpan.FromSeconds(2));
        await Task.Delay(TimeSpan.FromSeconds(4));

        using var http = new HttpClient();
        using var response = await http.GetAsync(signed.Url);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task StreamUrl_ServesInlineWithTheContentType()
    {
        var key = NewKey();
        var bytes = Encoding.UTF8.GetBytes("segment bytes");
        await Storage.PutAsync(key, new MemoryStream(bytes), "application/octet-stream", CancellationToken.None);

        var signed = Storage.GetStreamUrl(key, "video/mp2t", TimeSpan.FromMinutes(5));

        using var http = new HttpClient();
        using var response = await http.GetAsync(signed.Url);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(bytes, await response.Content.ReadAsByteArrayAsync());
        Assert.Equal("video/mp2t", response.Content.Headers.ContentType?.MediaType);
        Assert.NotEqual("attachment", response.Content.Headers.ContentDisposition?.DispositionType);
    }

    [Fact]
    public async Task StreamUrl_AfterItExpires_IsRefused()
    {
        var key = NewKey();
        await Storage.PutAsync(key, new MemoryStream([1]), "video/mp2t", CancellationToken.None);

        var signed = Storage.GetStreamUrl(key, "video/mp2t", TimeSpan.FromSeconds(2));
        await Task.Delay(TimeSpan.FromSeconds(4));

        using var http = new HttpClient();
        using var response = await http.GetAsync(signed.Url);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task DeleteByPrefix_RemovesEverythingUnderItAndNothingElse()
    {
        var root = $"recordings/{Guid.NewGuid()}/";
        var inside = new[] { root + "playlist.m3u8", root + "seg_0.ts", root + "nested/seg_1.ts" };
        var sibling = $"recordings/{Guid.NewGuid()}/playlist.m3u8";
        var lookalike = root.TrimEnd('/') + "-other/playlist.m3u8";

        foreach (var key in inside.Append(sibling).Append(lookalike))
        {
            await Storage.PutAsync(key, new MemoryStream([1]), "video/mp2t", CancellationToken.None);
        }

        await Storage.DeleteByPrefixAsync(root, CancellationToken.None);

        foreach (var key in inside)
        {
            await Assert.ThrowsAsync<FileNotFoundException>(() => Storage.OpenReadAsync(key, CancellationToken.None));
        }

        await using (await Storage.OpenReadAsync(sibling, CancellationToken.None))
        {
        }

        await using (await Storage.OpenReadAsync(lookalike, CancellationToken.None))
        {
        }
    }

    [Fact]
    public async Task DeleteByPrefix_EmptyFolder_Succeeds() =>
        await Storage.DeleteByPrefixAsync($"recordings/{Guid.NewGuid()}/", CancellationToken.None);

    [Theory]
    [InlineData("")]
    [InlineData("/")]
    [InlineData("recordings")]
    public async Task DeleteByPrefix_NotAFolder_IsRefused(string prefix) =>
        await Assert.ThrowsAnyAsync<ArgumentException>(() => Storage.DeleteByPrefixAsync(prefix, CancellationToken.None));

    private static string NewKey() => $"courses/{Guid.NewGuid()}/materials/{Guid.NewGuid()}";
}

public sealed class RustFsFixture : IAsyncLifetime
{
    private const string AccessKey = "rustfs-test";
    private const string SecretKey = "rustfs-test-secret";

    // The same image as compose.yaml; Testcontainers has no RustFS module.
    private readonly IContainer container = new ContainerBuilder("rustfs/rustfs:1.0.7")
        .WithEnvironment("RUSTFS_ACCESS_KEY", AccessKey)
        .WithEnvironment("RUSTFS_SECRET_KEY", SecretKey)
        .WithEnvironment("RUSTFS_OBS_LOG_DIRECTORY", string.Empty)
        .WithPortBinding(9000, true)
        .WithWaitStrategy(Wait.ForUnixContainer().UntilHttpRequestIsSucceeded(r => r.ForPath("/health/ready").ForPort(9000)))
        .Build();

    public S3FileStorage Storage { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        await container.StartAsync();

        Storage = new S3FileStorage(
            Options.Create(new StorageOptions
            {
                Provider = StorageOptions.S3Provider,
                S3 = new S3StorageOptions
                {
                    ServiceUrl = $"http://{container.Hostname}:{container.GetMappedPublicPort(9000)}",
                    Bucket = "course-files",
                    AccessKey = AccessKey,
                    SecretKey = SecretKey,
                    ForcePathStyle = true
                }
            }),
            TimeProvider.System);

        await Storage.EnsureBucketAsync(CancellationToken.None);
        await Storage.EnsureBucketAsync(CancellationToken.None);
    }

    public async Task DisposeAsync()
    {
        Storage.Dispose();
        await container.DisposeAsync();
    }
}

public sealed class AzuriteFixture : IAsyncLifetime
{
    private readonly AzuriteContainer container =
        new AzuriteBuilder("mcr.microsoft.com/azure-storage/azurite:latest").Build();

    public AzureBlobFileStorage Storage { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        await container.StartAsync();

        Storage = new AzureBlobFileStorage(
            Options.Create(new StorageOptions
            {
                Provider = StorageOptions.AzureBlobProvider,
                AzureBlob = new AzureBlobStorageOptions
                {
                    ConnectionString = container.GetConnectionString(),
                    Container = "course-files"
                }
            }),
            TimeProvider.System);

        await Storage.EnsureContainerAsync(CancellationToken.None);
    }

    public Task DisposeAsync() => container.DisposeAsync().AsTask();
}

public sealed class RustFsFileStorageTests(RustFsFixture fixture)
    : FileStorageContractTests, IClassFixture<RustFsFixture>
{
    protected override IFileStorage Storage => fixture.Storage;
}

public sealed class AzureBlobFileStorageTests(AzuriteFixture fixture)
    : FileStorageContractTests, IClassFixture<AzuriteFixture>
{
    protected override IFileStorage Storage => fixture.Storage;
}
