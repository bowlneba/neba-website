using System.Text.RegularExpressions;

using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Architecture;

[UnitTest]
[Component("Stats")]
public sealed partial class StatsSoftwareReadTests
{
    [GeneratedRegex(@"\b(?:FROM|JOIN)\s+(?<table>[A-Z]\w+)")]
    private static partial Regex TableInSql();

    [GeneratedRegex(@"`(?<table>[A-Z]\w+)`")]
    private static partial Regex TableInDocument();

    [Fact(DisplayName = "Stats read only the Software tables listed in stats-sources.md")]
    public void SoftwareTables_ShouldMatchTheList()
    {
        // Arrange
        var root = RepositoryRoot();

        // Every file in the stats folder, so a new reader is caught. Other /legacy syncs read Software
        // tables to copy them, not to work out stats.
        string[] sources =
        [
            .. Directory.GetFiles(Path.Combine(root, "src/Neba.Api/Legacy/Tournaments/Stats"), "*.cs"),
            Path.Combine(root, "src/Neba.Api/Legacy/Tournaments/LegacyPlacementPlaySource.cs"),
        ];
        var section = File.ReadAllText(Path.Combine(root, "docs/architecture/stats-sources.md"))
            .Split("## Software tables still read")[1].Split("\n## ")[0];
        var listed = section.Split('\n').Where(line => line.StartsWith('|', StringComparison.Ordinal))
            .SelectMany(line => TableInDocument().Matches(line.Split('|')[1]))
            .Select(m => m.Groups["table"].Value)
            .ToHashSet();

        // Act
        var read = sources
            .SelectMany(file => TableInSql().Matches(File.ReadAllText(file)))
            .Select(m => m.Groups["table"].Value)
            .ToHashSet();

        // Assert
        read.ShouldBe(listed, ignoreOrder: true);
    }

    private static string RepositoryRoot()
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(root!.FullName, "global.json")))
        {
            root = root.Parent;
        }

        return root.FullName;
    }
}