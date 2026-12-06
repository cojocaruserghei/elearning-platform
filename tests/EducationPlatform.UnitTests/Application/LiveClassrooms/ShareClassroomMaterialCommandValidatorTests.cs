using EducationPlatform.Application.LiveClassrooms.UseCases.Commands.ShareClassroomMaterial;

namespace EducationPlatform.UnitTests.Application.LiveClassrooms;

public sealed class ShareClassroomMaterialCommandValidatorTests
{
    private readonly ShareClassroomMaterialCommandValidator validator = new();

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Read this before Friday")]
    public void Validate_IdsAndOptionalText_Passes(string? content)
    {
        var result = validator.Validate(new ShareClassroomMaterialCommand(Guid.NewGuid(), Guid.NewGuid(), content));

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Validate_EmptyIds_Fails()
    {
        var result = validator.Validate(new ShareClassroomMaterialCommand(Guid.Empty, Guid.Empty, null));

        Assert.Contains(result.Errors, error => error.PropertyName == nameof(ShareClassroomMaterialCommand.ClassroomId));
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(ShareClassroomMaterialCommand.MaterialId));
    }

    [Fact]
    public void Validate_TextOver2000Characters_Fails()
    {
        var result = validator.Validate(new ShareClassroomMaterialCommand(Guid.NewGuid(), Guid.NewGuid(), new string('a', 2001)));

        Assert.Contains(result.Errors, error => error.PropertyName == nameof(ShareClassroomMaterialCommand.Content));
    }

    [Fact]
    public void Validate_2000CharactersAfterTrimming_Passes()
    {
        var result = validator.Validate(new ShareClassroomMaterialCommand(Guid.NewGuid(), Guid.NewGuid(), $"  {new string('a', 2000)}  "));

        Assert.True(result.IsValid);
    }
}
