using EducationPlatform.Application.Common.Email;
using EducationPlatform.Application.Common.Email.Messages;
using EducationPlatform.Application.Common.Email.UseCases.Commands.QueueTestEmail;
using EducationPlatform.Application.Common.Interfaces;
using Moq;

namespace EducationPlatform.UnitTests.Application.Common;

public sealed class QueueTestEmailCommandHandlerTests
{
    private readonly Mock<ICurrentUser> currentUser = new();
    private readonly Mock<IEmailOutbox> outbox = new(MockBehavior.Strict);
    private readonly Mock<IUnitOfWork> unitOfWork = new(MockBehavior.Strict);

    [Fact]
    public async Task Handle_Admin_QueuesBeforeSavingAndReturnsTheId()
    {
        AsAdmin();
        var emailId = Guid.NewGuid();
        var order = new List<string>();

        outbox
            .Setup(o => o.Enqueue(
                It.Is<TestEmail>(m => m.RecipientName == "ana@example.com"),
                It.Is<EmailRecipient>(r => r.Address == "ana@example.com"),
                It.Is<EmailOptions?>(opt => opt!.Language == "ro")))
            .Callback(() => order.Add("enqueue"))
            .Returns(emailId);

        unitOfWork
            .Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .Callback(() => order.Add("save"))
            .ReturnsAsync(1);

        var result = await Handler().Handle(new QueueTestEmailCommand(" ana@example.com ", "ro"), CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.Equal(emailId, result.EmailId);
        Assert.Equal(["enqueue", "save"], order);
    }

    [Theory]
    [InlineData(false, "Admin")]
    [InlineData(true, "Teacher")]
    [InlineData(true, "Student")]
    public async Task Handle_NotAdmin_IsForbiddenAndQueuesNothing(bool authenticated, string role)
    {
        currentUser.SetupGet(u => u.IsAuthenticated).Returns(authenticated);
        currentUser.Setup(u => u.IsInRole(role)).Returns(true);

        var result = await Handler().Handle(new QueueTestEmailCommand("ana@example.com", null), CancellationToken.None);

        Assert.False(result.Succeeded);
        Assert.Equal(QueueTestEmailError.Forbidden, result.Error);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-an-address")]
    public void Validator_InvalidAddress_Fails(string to)
    {
        var result = new QueueTestEmailCommandValidator().Validate(new QueueTestEmailCommand(to, null));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(QueueTestEmailCommand.To));
    }

    [Fact]
    public void Validator_TooLongAddress_Fails()
    {
        var to = new string('a', 251) + "@x.com";

        var result = new QueueTestEmailCommandValidator().Validate(new QueueTestEmailCommand(to, null));

        Assert.False(result.IsValid);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("ru")]
    [InlineData("de")]
    public void Validator_ValidCommand_Passes(string? language)
    {
        var result = new QueueTestEmailCommandValidator().Validate(new QueueTestEmailCommand("ana@example.com", language));

        Assert.True(result.IsValid);
    }

    private void AsAdmin()
    {
        currentUser.SetupGet(u => u.IsAuthenticated).Returns(true);
        currentUser.Setup(u => u.IsInRole("Admin")).Returns(true);
    }

    private QueueTestEmailCommandHandler Handler() => new(currentUser.Object, outbox.Object, unitOfWork.Object);
}
