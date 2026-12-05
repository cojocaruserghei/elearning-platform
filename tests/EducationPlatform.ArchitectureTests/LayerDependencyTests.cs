
using EducationPlatform.Api.Endpoints.Courses;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Infrastructure.Identity;
using NetArchTest.Rules;

namespace EducationPlatform.ArchitectureTests;

public sealed class LayerDependencyTests
{
    [Fact]
    public void Domain_ShouldNotDependOn_Application()
    {
        var result = Types.InAssembly(typeof(Course).Assembly)
            .ShouldNot()
            .HaveDependencyOn("EducationPlatform.Application")
            .GetResult();

        AssertArchitectureRule(result);
    }

    [Fact]
    public void Domain_ShouldNotDependOn_Infrastructure()
    {
        var result = Types.InAssembly(typeof(Course).Assembly)
            .ShouldNot()
            .HaveDependencyOn("EducationPlatform.Infrastructure")
            .GetResult();

        AssertArchitectureRule(result);
    }

    [Fact]
    public void Domain_ShouldNotDependOn_Api()
    {
        var result = Types.InAssembly(typeof(Course).Assembly)
            .ShouldNot()
            .HaveDependencyOn("EducationPlatform.Api")
            .GetResult();

        AssertArchitectureRule(result);
    }

    [Fact]
    public void Application_ShouldNotDependOn_Infrastructure()
    {
        var result = Types.InAssembly(typeof(ICourseRepository).Assembly)
            .ShouldNot()
            .HaveDependencyOn("EducationPlatform.Infrastructure")
            .GetResult();

        AssertArchitectureRule(result);
    }

    [Fact]
    public void Application_ShouldNotDependOn_Api()
    {
        var result = Types.InAssembly(typeof(ICourseRepository).Assembly)
            .ShouldNot()
            .HaveDependencyOn("EducationPlatform.Api")
            .GetResult();

        AssertArchitectureRule(result);
    }

    [Fact]
    public void Infrastructure_ShouldNotDependOn_Api()
    {
        var result = Types.InAssembly(typeof(IdentityTeacherValidator).Assembly)
            .ShouldNot()
            .HaveDependencyOn("EducationPlatform.Api")
            .GetResult();

        AssertArchitectureRule(result);
    }

    private static void AssertArchitectureRule(TestResult result)
    {
        var failingTypes = result.FailingTypeNames is null
            ? "No failing type information available."
            : string.Join(Environment.NewLine, result.FailingTypeNames);

        Assert.True(
            result.IsSuccessful,
            $"Architecture rule violated. Failing types:{Environment.NewLine}{failingTypes}");
    }

    [Theory]
    [InlineData("Microsoft.EntityFrameworkCore")]
    [InlineData("Microsoft.AspNetCore")]
    [InlineData("MediatR")]
    [InlineData("FluentValidation")]
    [InlineData("Npgsql")]
    [InlineData("Hangfire")]
    public void Domain_ShouldNotDependOn_ExternalFrameworks(string namespaceName)
    {
        var result = Types.InAssembly(typeof(Course).Assembly)
            .ShouldNot()
            .HaveDependencyOn(namespaceName)
            .GetResult();

        AssertArchitectureRule(result);
    }

    [Theory]
    [InlineData("Microsoft.EntityFrameworkCore")]
    [InlineData("Microsoft.AspNetCore")]
    [InlineData("Npgsql")]
    [InlineData("Hangfire")]
    [InlineData("MailKit")]
    [InlineData("MimeKit")]
    [InlineData("Fluid")]
    public void Application_ShouldNotDependOn_InfrastructureFrameworks(
        string namespaceName)
    {
        var result = Types.InAssembly(typeof(ICourseRepository).Assembly)
            .ShouldNot()
            .HaveDependencyOn(namespaceName)
            .GetResult();

        AssertArchitectureRule(result);
    }

    [Theory]
    [InlineData("FastEndpoints")]
    [InlineData("Microsoft.AspNetCore.SignalR")]
    [InlineData("Hangfire.Dashboard")]
    public void Infrastructure_ShouldNotDependOn_ApiFrameworks(
        string namespaceName)
    {
        var result = Types.InAssembly(typeof(IdentityTeacherValidator).Assembly)
            .ShouldNot()
            .HaveDependencyOn(namespaceName)
            .GetResult();

        AssertArchitectureRule(result);
    }
}
