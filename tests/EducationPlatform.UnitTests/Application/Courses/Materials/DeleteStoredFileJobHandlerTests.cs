using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Courses.Materials.Jobs;
using Moq;

namespace EducationPlatform.UnitTests.Application.Courses.Materials;

public sealed class DeleteStoredFileJobHandlerTests
{
    private readonly Mock<IFileStorage> storage = new();

    [Fact]
    public async Task DeletesTheObject()
    {
        await new DeleteStoredFileJobHandler(storage.Object)
            .HandleAsync(new DeleteStoredFileJob("courses/c/materials/m"), CancellationToken.None);

        storage.Verify(x => x.DeleteAsync("courses/c/materials/m", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task StorageFailure_Rethrows_SoTheJobRetries()
    {
        storage
            .Setup(x => x.DeleteAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new IOException("storage down"));

        await Assert.ThrowsAsync<IOException>(() => new DeleteStoredFileJobHandler(storage.Object)
            .HandleAsync(new DeleteStoredFileJob("k"), CancellationToken.None));
    }
}
