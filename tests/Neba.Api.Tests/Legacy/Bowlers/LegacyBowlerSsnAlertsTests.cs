using Neba.Api.Discord;
using Neba.Api.Legacy.Bowlers;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Legacy.Bowlers;

[UnitTest]
[Component("Legacy")]
public sealed class LegacyBowlerSsnAlertsTests
{
    private static LegacyBowlerSsnImportResult Result(
        bool dryRun = false,
        Dictionary<LegacyBowlerSsnProblem, IReadOnlyList<int>>? problems = null,
        IReadOnlyList<LegacyBowlerSsnDuplicate>? duplicates = null)
        => new(dryRun, Read: 4, Blank: 0, Unchanged: 0, Added: 0, Replaced: 0, problems ?? [], duplicates ?? []);

    private static LegacyBowlerSsnImportResult OneProblem(bool dryRun = false)
        => Result(dryRun, new() { [LegacyBowlerSsnProblem.NotNineDigits] = [5] });

    [Fact(DisplayName = "Create should return no alert when the import has no problems")]
    public void Create_ShouldReturnNull_WhenClean()
    {
        // Arrange
        var result = Result();

        // Act
        var alert = LegacyBowlerSsnAlerts.Create(result);

        // Assert
        alert.ShouldBeNull();
    }

    [Fact(DisplayName = "Create should give one field per reason, listing legacy ids, with the holder named for duplicates")]
    public void Create_ShouldGroupByReason()
    {
        // Arrange
        var result = Result(
            problems: new()
            {
                [LegacyBowlerSsnProblem.Undecryptable] = [1, 2],
                [LegacyBowlerSsnProblem.DuplicateOfAnotherBowler] = [3, 4],
                [LegacyBowlerSsnProblem.NoWebsiteBowler] = [8]
            },
            duplicates: [new(3, 7), new(4, null)]);

        // Act
        var alert = LegacyBowlerSsnAlerts.Create(result);

        // Assert
        alert.ShouldNotBeNull();
        alert.Severity.ShouldBe(DiscordAlertSeverity.Warning);
        var fields = alert.Metadata.ShouldNotBeNull();
        fields.Keys.ShouldBe(["Undecryptable", "DuplicateOfAnotherBowler", "NoWebsiteBowler"], ignoreOrder: true);
        fields["DuplicateOfAnotherBowler"].ShouldContain("3 (matches 7)");
        fields["DuplicateOfAnotherBowler"].ShouldContain("4 (matches a website-only bowler)");
        fields["Undecryptable"].ShouldContain("1");
        fields["Undecryptable"].ShouldContain("2");
    }

    [Fact(DisplayName = "Create should say the website kept what it had and ask staff to fix the Software")]
    public void Create_ShouldTellStaffWhatToDo()
    {
        // Arrange
        var result = OneProblem();

        // Act
        var alert = LegacyBowlerSsnAlerts.Create(result);

        // Assert
        alert.ShouldNotBeNull();
        alert.Body.ShouldContain("it kept what it had");
        alert.Body.ShouldContain("Fix the SSN in the Software");
    }

    [Theory(DisplayName = "Create should say so in the title for a dry run")]
    [InlineData(true, "SSN backfill dry run found problems", TestDisplayName = "Dry run")]
    [InlineData(false, "Bowler SSNs need a person", TestDisplayName = "Real run")]
    public void Create_ShouldMarkDryRun(bool dryRun, string title)
    {
        // Arrange
        var result = OneProblem(dryRun);

        // Act
        var alert = LegacyBowlerSsnAlerts.Create(result);

        // Assert
        alert.ShouldNotBeNull().Title.ShouldBe(title);
    }
}
