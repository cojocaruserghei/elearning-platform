using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.LiveClassrooms.Access;
using EducationPlatform.Application.LiveClassrooms.Interfaces;
using EducationPlatform.Application.LiveClassrooms.UseCases.Commands.SendClassroomMessage;
using EducationPlatform.Domain.Entities;
using Moq;

namespace EducationPlatform.UnitTests.Application.LiveClassrooms;

public sealed class SendClassroomMessageCommandHandlerTests
{
    private readonly ClassroomAccessFixture fixture = new();
    private readonly Mock<IClassroomBlockStore> blocks = new();
    private readonly Mock<IUserProfileRepository> userProfiles = new();
    private readonly Mock<IClassroomMessageRepository> messages = new();
    private readonly Mock<IUnitOfWork> unitOfWork = new();
    private readonly Mock<TimeProvider> timeProvider = new();

    public SendClassroomMessageCommandHandlerTests()
    {
        timeProvider.Setup(p => p.GetUtcNow()).Returns(ClassroomAccessFixture.Now);
        userProfiles
            .Setup(r => r.GetDisplayNameAsync(fixture.StudentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync("Sam Student");
    }

    [Fact]
    public async Task Handle_Participant_SavesAndReturnsTheTrimmedMessage()
    {
        ClassroomMessage? saved = null;
        messages
            .Setup(r => r.AddAsync(It.IsAny<ClassroomMessage>(), It.IsAny<CancellationToken>()))
            .Callback<ClassroomMessage, CancellationToken>((message, _) => saved = message);

        var result = await SendAsync("  Hello  ");

        Assert.True(result.Succeeded);
        Assert.NotNull(saved);
        Assert.Equal(saved.Id, result.Message!.Id);
        Assert.Equal(fixture.StudentId, result.Message.SenderId);
        Assert.Equal("Sam Student", result.Message.SenderDisplayName);
        Assert.Equal("Hello", result.Message.Content);
        Assert.Equal(ClassroomAccessFixture.Now, result.Message.SentAt);
        unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_NoDisplayName_SendsUnderTheGenericName()
    {
        userProfiles
            .Setup(r => r.GetDisplayNameAsync(fixture.StudentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync("   ");

        var result = await SendAsync("Hi");

        Assert.Equal($"Participant {fixture.StudentId.ToString("N")[..4]}", result.Message!.SenderDisplayName);
    }

    [Fact]
    public async Task Handle_RemovedStudent_IsForbidden()
    {
        blocks
            .Setup(s => s.IsBlockedAsync(fixture.Classroom.Id, fixture.StudentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        await AssertFailsWith(SendClassroomMessageError.Forbidden);
    }

    [Fact]
    public async Task Handle_ClosedClassroom_IsRefused()
    {
        fixture.Classroom.Close(ClassroomAccessFixture.Now);

        await AssertFailsWith(SendClassroomMessageError.ClassroomClosed);
    }

    [Theory]
    [InlineData(ClassroomAccessError.Forbidden, SendClassroomMessageError.Forbidden)]
    [InlineData(ClassroomAccessError.NotFound, SendClassroomMessageError.NotFound)]
    public async Task Handle_AccessRefused_MapsTheError(ClassroomAccessError accessError, SendClassroomMessageError error)
    {
        fixture.Refuse(accessError);

        await AssertFailsWith(error);
    }

    private Task<SendClassroomMessageResult> SendAsync(string content) =>
        CreateHandler().Handle(new SendClassroomMessageCommand(fixture.Classroom.Id, content), CancellationToken.None);

    private async Task AssertFailsWith(SendClassroomMessageError error)
    {
        var result = await SendAsync("Hi");

        Assert.False(result.Succeeded);
        Assert.Equal(error, result.Error);
        messages.Verify(r => r.AddAsync(It.IsAny<ClassroomMessage>(), It.IsAny<CancellationToken>()), Times.Never);
        unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    private SendClassroomMessageCommandHandler CreateHandler() =>
        new(fixture.Service.Object, blocks.Object, userProfiles.Object, messages.Object, unitOfWork.Object, timeProvider.Object);
}
