using System.Text.RegularExpressions;

using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Architecture;

// Reads source text: examples live in XML comments and summary constructors, which reflection cannot reach together.
[UnitTest]
[Component("Architecture")]
public sealed partial class ExampleIdTests
{
    // Anything that looks like an ID written out: starts like a ULID and is about as long as one.
    [GeneratedRegex("(?<![0-9A-Za-z])0[0-7][0-9A-Z]{18,30}(?![0-9A-Za-z])")]
    private static partial Regex LooksLikeAnId();

    private static readonly string[] ApiProjects = ["Neba.Api", "Neba.Api.Contracts"];

    private static List<string> FindBadIds(string source)
        => [.. LooksLikeAnId().Matches(source)
            .Select(match => match.Value)
            .Where(value => !Ulid.TryParse(value, out _))
            .Distinct()];

    private static DirectoryInfo RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Directory.Packages.props")))
        {
            directory = directory.Parent;
        }

        return directory ?? throw new InvalidOperationException("The repository root was not found.");
    }

    [Fact(DisplayName = "Every example ID in the API and its contracts should be a valid ULID")]
    public void ExampleIds_ShouldBeValidUlids()
    {
        // Arrange
        var source = Path.Combine(RepositoryRoot().FullName, "src");
        string[] files = [.. ApiProjects
            .SelectMany(project => Directory.EnumerateFiles(Path.Combine(source, project), "*.cs", SearchOption.AllDirectories))
            .Where(file => !Path.GetRelativePath(source, file)
                .Split(Path.DirectorySeparatorChar)
                .Any(part => part is "bin" or "obj" or "Migrations"))];

        // Act
        string[] offenders = [.. files.SelectMany(file => FindBadIds(File.ReadAllText(file))
            .Select(id => $"{Path.GetRelativePath(source, file)}: {id}"))];

        // Assert
        files.ShouldNotBeEmpty();
        offenders.ShouldBeEmpty("an example ID must be one the API accepts: 26 characters, no I, L, O or U");
    }

    [Theory(DisplayName = "The check should catch an ID the API would reject")]
    [InlineData("<example>01JSTX1234567890ABCDEFGHIJ</example>", TestDisplayName = "Letter I")]
    [InlineData("Id = \"01JXXXXXXXXXXXXXXXXXXXXXXXXX\"", TestDisplayName = "Too long")]
    public void FindBadIds_ShouldCatchARejectedId(string source)
    {
        // Arrange & Act
        var bad = FindBadIds(source);

        // Assert
        bad.Count.ShouldBe(1);
    }
}
