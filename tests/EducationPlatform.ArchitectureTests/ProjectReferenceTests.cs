
using System.Xml.Linq;

namespace EducationPlatform.ArchitectureTests;

public sealed class ProjectReferenceTests
{
    [Fact]
    public void Domain_ShouldNotReferenceAnyProject()
    {
        AssertProjectReferences(
            "src/EducationPlatform.Domain/EducationPlatform.Domain.csproj");
    }

    [Fact]
    public void Application_ShouldReferenceOnlyDomain()
    {
        AssertProjectReferences(
            "src/EducationPlatform.Application/EducationPlatform.Application.csproj",
            "src/EducationPlatform.Domain/EducationPlatform.Domain.csproj");
    }

    [Fact]
    public void Infrastructure_ShouldReferenceDomainAndApplication()
    {
        AssertProjectReferences(
            "src/EducationPlatform.Infrastructure/EducationPlatform.Infrastructure.csproj",
            "src/EducationPlatform.Domain/EducationPlatform.Domain.csproj",
            "src/EducationPlatform.Application/EducationPlatform.Application.csproj");
    }

    [Fact]
    public void Api_ShouldReferenceApplicationInfrastructureAndServiceDefaults()
    {
        AssertProjectReferences(
            "src/EducationPlatform.Api/EducationPlatform.Api.csproj",
            "src/EducationPlatform.Application/EducationPlatform.Application.csproj",
            "src/EducationPlatform.Infrastructure/EducationPlatform.Infrastructure.csproj",
            "src/EducationPlatform.ServiceDefaults/EducationPlatform.ServiceDefaults.csproj");
    }

    private static void AssertProjectReferences(
        string projectRelativePath,
        params string[] expectedReferences)
    {
        var root = FindRepositoryRoot();

        var projectPath = Path.Combine(
            root,
            projectRelativePath.Replace('/', Path.DirectorySeparatorChar));

        var projectDirectory = Path.GetDirectoryName(projectPath)!;
        var document = XDocument.Load(projectPath);

        var actualReferences = document
            .Descendants("ProjectReference")
            .Select(element => (string?)element.Attribute("Include"))
            .Where(include => !string.IsNullOrWhiteSpace(include))
            .Select(include =>
                Path.GetFullPath(
                    Path.Combine(
                        projectDirectory,
                        include!.Replace('\\', Path.DirectorySeparatorChar)
                            .Replace('/', Path.DirectorySeparatorChar))))
            .Select(path => Path.GetRelativePath(root, path).Replace('\\', '/'))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var expected = expectedReferences.ToHashSet(
            StringComparer.OrdinalIgnoreCase);

        Assert.True(
            expected.SetEquals(actualReferences),
            $"""
             Project reference rule violated for: {projectRelativePath}

             Expected:
             {string.Join(Environment.NewLine, expected.Order())}

             Actual:
             {string.Join(Environment.NewLine, actualReferences.Order())}
             """);
    }

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "EducationPlatform.slnx")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException(
            "Could not locate the repository root (EducationPlatform.slnx).");
    }
}
