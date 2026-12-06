using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Recordings.Jobs.DeleteRecordingFiles;
using Moq;

namespace EducationPlatform.UnitTests.Application.Recordings;

public sealed class DeleteRecordingFilesJobHandlerTests
{
    private const string Prefix = "recordings/c/s/r/";

    private readonly Mock<IFileStorage> storage = new();

    [Fact]
    public async Task DeletesEverythingUnderThePrefix()
    {
        await new DeleteRecordingFilesJobHandler(storage.Object)
            .HandleAsync(new DeleteRecordingFilesJob(Prefix), CancellationToken.None);

        storage.Verify(x => x.DeleteByPrefixAsync(Prefix, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task StorageError_IsThrownSoTheJobRetries()
    {
        storage
            .Setup(x => x.DeleteByPrefixAsync(Prefix, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new IOException("storage down"));

        await Assert.ThrowsAsync<IOException>(() => new DeleteRecordingFilesJobHandler(storage.Object)
            .HandleAsync(new DeleteRecordingFilesJob(Prefix), CancellationToken.None));
    }
}
