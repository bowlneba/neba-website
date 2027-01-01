using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;
using Neba.Website.Server.Tournaments.Portal.SidePrizeFunds;

namespace Neba.Website.Tests.Tournaments.Portal.SidePrizeFunds;

[UnitTest]
[Component("Website.Tournaments.Portal.FundForm")]
public sealed class FundFormTests
{
    private static FundForm Valid() => FundForm.From(SidePrizeFundResponseFactory.Create());

    [Fact(DisplayName = "A saved fund should make a form with nothing wrong with it")]
    public void From_ShouldCopyTheFund()
    {
        // Arrange
        var fund = SidePrizeFundResponseFactory.Create(gender: "Female");

        // Act
        var input = FundForm.From(fund).ToInput();

        // Assert
        input.Name.ShouldBe(fund.Name);
        input.MaximumAge.ShouldBe(fund.MaximumAge);
        input.Gender.ShouldBe("F");
        input.NebaMoney.ShouldBe(100m);
        input.Contributions.ShouldHaveSingleItem().Amount.ShouldBe(500m);
        input.Places.ShouldHaveSingleItem().Amount.ShouldBe(600m);
    }

    public static TheoryData<string, Action<FundForm>, string> Problems() => new()
    {
        { "Name", form => form.Name = " ", "Enter a name." },
        { "Rule", form => form.MaximumAge = null, "Set an age or gender rule." },
        { "Range", form => form.MinimumAge = 30, "The ages are not a valid range." },
        { "Zero age", form => form.MaximumAge = 0, "The ages are not a valid range." },
        { "Oldest too high", form => form.MaximumAge = 121, "The ages are not a valid range." },
        { "Youngest too high", form => { form.MinimumAge = 121; form.MaximumAge = null; }, "The ages are not a valid range." },
        { "No sponsor", form => form.Sponsors[0].SponsorId = null, "Pick a sponsor on each line, or remove it." },
        { "No sponsor amount", form => form.Sponsors[0].Amount = null, "Enter an amount for each money line." },
        { "Negative NEBA", form => form.NebaMoney = -1m, "Enter an amount for each money line." },
        { "Second place blank", form => { form.Places[0].Amount = 300m; form.Places.Add(new()); }, "Enter what each place pays." },
        { "Places under", form => form.Places[0].Amount = 500m, "The places must add up to the money before you can save." },
        { "Places over", form => form.Places[0].Amount = 700m, "The places must add up to the money before you can save." }
    };

    [Fact(DisplayName = "Problem should allow saving money with no places entered")]
    public void Problem_ShouldBeNull_WhenNoPlaceHasAnAmount()
    {
        // Arrange
        var form = Valid();
        form.Places[0].Amount = null;

        // Act
        var problem = form.Problem();
        var input = form.ToInput();

        // Assert
        problem.ShouldBeNull();
        input.Places.ShouldBeEmpty();
        input.Contributions.ShouldHaveSingleItem();
    }

    [Theory(DisplayName = "Problem should name the first thing stopping a save")]
    [MemberData(nameof(Problems), DisableDiscoveryEnumeration = true)]
    public void Problem_ShouldNameIt(string label, Action<FundForm> spoil, string expected)
    {
        // Arrange
        var form = Valid();
        ArgumentNullException.ThrowIfNull(spoil);
        spoil(form);

        // Act
        var problem = form.Problem();

        // Assert
        problem.ShouldBe(expected, label);
    }
}