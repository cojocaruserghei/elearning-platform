using System.Text.Json;
using EducationPlatform.Api.Services;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Http;

namespace EducationPlatform.UnitTests.Api.Services;

public sealed class ValidationExceptionHandlerTests
{
    [Fact]
    public async Task TryHandleAsync_ValidationException_ReturnsBadRequestWithErrors()
    {
        // Arrange
        var handler = new ValidationExceptionHandler();
        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();

        var exception = new ValidationException(
        [
            new ValidationFailure("Title", "'Title' must not be empty."),
            new ValidationFailure("Description", "'Description' is too long.")
        ]);

        // Act
        var handled = await handler.TryHandleAsync(
            context,
            exception,
            CancellationToken.None);

        // Assert
        Assert.True(handled);
        Assert.Equal(StatusCodes.Status400BadRequest, context.Response.StatusCode);

        context.Response.Body.Position = 0;

        using var document = await JsonDocument.ParseAsync(context.Response.Body);

        var root = document.RootElement;

        Assert.Equal(
            "One or more validation errors occurred.",
            root.GetProperty("title").GetString());

        Assert.Equal(
            StatusCodes.Status400BadRequest,
            root.GetProperty("status").GetInt32());

        Assert.Equal(
            "'Title' must not be empty.",
            root.GetProperty("errors")
                .GetProperty("Title")[0]
                .GetString());
    }

    [Fact]
    public async Task TryHandleAsync_UnrelatedException_ReturnsFalse()
    {
        // Arrange
        var handler = new ValidationExceptionHandler();
        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();

        var exception = new InvalidOperationException("Unexpected error.");

        // Act
        var handled = await handler.TryHandleAsync(
            context,
            exception,
            CancellationToken.None);

        // Assert
        Assert.False(handled);
        Assert.Equal(StatusCodes.Status200OK, context.Response.StatusCode);
        Assert.Equal(0, context.Response.Body.Length);
    }
}
