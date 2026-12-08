using EducationPlatform.Api.Endpoints.Identity;

namespace EducationPlatform.UnitTests.Api.Endpoints.Identity;

// 023 contracts/google-sign-in-api.md, research R7.
public sealed class GoogleSignInRedirectsTests
{
    [Theory]
    [InlineData("/courses?page=2", "/courses?page=2")]
    [InlineData("/catalog/abc#top", "/catalog/abc#top")]
    [InlineData(null, "/")]
    [InlineData("", "/")]
    [InlineData("https://evil.example", "/")]
    [InlineData("//evil.example", "/")]
    [InlineData("/\\evil.example", "/")]
    [InlineData("relative/path", "/")]
    [InlineData("/line\nbreak", "/")]
    public void SafeReturnTo_KeepsOnlyLocalPaths(string? value, string expected) =>
        Assert.Equal(expected, GoogleSignInRedirects.SafeReturnTo(value));

    [Fact]
    public void SafeReturnTo_TooLong_IsRoot() =>
        Assert.Equal("/", GoogleSignInRedirects.SafeReturnTo("/" + new string('a', 2048)));

    [Theory]
    [InlineData("register", "register")]
    [InlineData("login", "login")]
    [InlineData("REGISTER", "login")]
    [InlineData("admin", "login")]
    [InlineData(null, "login")]
    public void From_IsRegisterOrLogin(string? value, string expected) =>
        Assert.Equal(expected, GoogleSignInRedirects.From(value));

    [Fact]
    public void Failure_BuildsThePageWithTheCode()
    {
        Assert.Equal("/login?google=cancelled", GoogleSignInRedirects.Failure(null, GoogleSignInRedirects.Codes.Cancelled));
        Assert.Equal("/register?google=conflict", GoogleSignInRedirects.Failure("register", GoogleSignInRedirects.Codes.Conflict));
    }

    [Fact]
    public void Complete_EncodesTheSafeReturnPath()
    {
        Assert.Equal("/auth/google/complete?returnTo=%2Fcourses%3Fpage%3D2", GoogleSignInRedirects.Complete("/courses?page=2"));
        Assert.Equal("/auth/google/complete?returnTo=%2F", GoogleSignInRedirects.Complete("//evil.example"));
    }

    [Theory]
    [InlineData("ro", "ro")]
    [InlineData("de", null)]
    [InlineData(null, null)]
    public void Language_OnlyEnRoRu(string? value, string? expected) =>
        Assert.Equal(expected, GoogleSignInRedirects.Language(value));
}
