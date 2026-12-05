using EducationPlatform.Application.Notifications.UseCases.Queries.GetMyNotifications;

namespace EducationPlatform.UnitTests.Application.Notifications;

public sealed class GetMyNotificationsQueryValidatorTests
{
    private readonly GetMyNotificationsQueryValidator validator = new();

    [Theory]
    [InlineData(1, 1)]
    [InlineData(1, 20)]
    [InlineData(3, 50)]
    public void Valid(int pageNumber, int pageSize)
    {
        Assert.True(validator.Validate(new GetMyNotificationsQuery(pageNumber, pageSize)).IsValid);
    }

    [Theory]
    [InlineData(0, 20)]
    [InlineData(-1, 20)]
    [InlineData(1, 0)]
    [InlineData(1, 51)]
    public void Invalid(int pageNumber, int pageSize)
    {
        Assert.False(validator.Validate(new GetMyNotificationsQuery(pageNumber, pageSize)).IsValid);
    }
}
