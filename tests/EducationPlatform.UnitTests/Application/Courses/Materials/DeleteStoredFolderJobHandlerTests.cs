using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Courses.Materials.Jobs;
using Moq;

namespace EducationPlatform.UnitTests.Application.Courses.Materials;

public sealed class DeleteStoredFolderJobHandlerTests
{
    private readonly Mock<IFileStorage> storage = new();

    [Fact]
    public async Task DeletesTheFolder()
    {
        await new DeleteStoredFolderJobHandler(storage.Object)
            .HandleAsync(new DeleteStoredFolderJob("courses/c/covers/x/"), CancellationToken.None);

        storage.Verify(x => x.DeleteByPrefixAsync("courses/c/covers/x/", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task StorageFailure_Rethrows_SoTheJobRetries()
    {
        storage
            .Setup(x => x.DeleteByPrefixAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new IOException("storage down"));

        await Assert.ThrowsAsync<IOException>(() => new DeleteStoredFolderJobHandler(storage.Object)
            .HandleAsync(new DeleteStoredFolderJob("p/"), CancellationToken.None));
    }
}
