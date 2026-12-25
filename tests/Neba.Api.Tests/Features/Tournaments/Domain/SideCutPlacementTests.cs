using Neba.Api.Domain;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.Tournaments.Domain;

[UnitTest]
[Component("Tournaments")]
public sealed class SideCutPlacementTests
{
    private static readonly DateOnly OnDate = new(2026, 6, 1);
    private static readonly SideCut Women = SideCutFactory.Women();
    private static readonly SideCut SuperSenior = SideCutFactory.SuperSenior();
    private static readonly SideCut Senior = SideCutFactory.Senior();

    private static DateOnly Aged(int age) => OnDate.AddYears(-age);

    private static Gender GenderFrom(string value) => Gender.FromValue(value);

    private static List<TournamentSideCut> SideCuts(params (SideCut SideCut, int Priority)[] settings)
        => [.. settings.Select(s => TournamentSideCutFactory.Create(sideCut: s.SideCut, priority: s.Priority))];

    [Theory(DisplayName = "Matches should count the age on the birthday")]
    [InlineData(0, true, TestDisplayName = "Turns 50 that day")]
    [InlineData(1, false, TestDisplayName = "Turns 50 the next day")]
    public void Matches_ShouldUseAgeOnTheDate(int daysYounger, bool expected)
    {
        // Arrange
        // Act
        var matches = Senior.Matches(Gender.Male, Aged(50).AddDays(daysYounger), OnDate);

        // Assert
        matches.ShouldBe(expected);
    }

    [Theory(DisplayName = "Matches should include the whole last year of a maximum age")]
    [InlineData(0, true, TestDisplayName = "Last day at 17")]
    [InlineData(-1, false, TestDisplayName = "Turns 18")]
    public void Matches_ShouldHonorMaximumAge(int daysFromLastDay, bool expected)
    {
        // Arrange
        var youth = SideCutFactory.Create(name: "Youth");
        var group = youth.AddCriteriaGroup(LogicalOperator.And, sortOrder: 1).Value;
        _ = youth.AddCriteria(group, minimumAge: null, maximumAge: 17);

        // Act
        var matches = youth.Matches(null, Aged(18).AddDays(1 + daysFromLastDay), OnDate);

        // Assert
        matches.ShouldBe(expected);
    }

    [Fact(DisplayName = "A side cut with no criteria should fit no one")]
    public void Matches_ShouldBeFalse_WhenThereAreNoCriteria()
    {
        // Arrange
        var sideCut = SideCutFactory.Create();

        // Act
        var matches = sideCut.Matches(Gender.Female, Aged(60), OnDate);

        // Assert
        matches.ShouldBe(false);
    }

    [Fact(DisplayName = "Matches should be unknown without the gender or birth date a criterion needs")]
    public void Matches_ShouldBeUnknown_WhenDataIsMissing()
    {
        // Arrange
        // Act
        var women = Women.Matches(null, Aged(30), OnDate);
        var senior = Senior.Matches(Gender.Female, null, OnDate);

        // Assert
        women.ShouldBeNull();
        senior.ShouldBeNull();
    }

    [Fact(DisplayName = "Matches should settle an Or by one true and an And by one false despite an unknown")]
    public void Matches_ShouldSettle_WhenOneResultDecides()
    {
        // Arrange
        var either = SideCutFactory.Create(logicalOperator: LogicalOperator.Or);
        var both = SideCutFactory.Create(logicalOperator: LogicalOperator.And);
        foreach (var sideCut in new[] { either, both })
        {
            _ = sideCut.AddCriteria(sideCut.AddCriteriaGroup(LogicalOperator.And, 1).Value, Gender.Female);
            _ = sideCut.AddCriteria(sideCut.AddCriteriaGroup(LogicalOperator.And, 2).Value, 50, null);
        }

        // Act
        var eitherResult = either.Matches(Gender.Female, null, OnDate);
        var bothResult = both.Matches(Gender.Male, null, OnDate);

        // Assert
        eitherResult.ShouldBe(true);
        bothResult.ShouldBe(false);
    }

    [Theory(DisplayName = "Place should follow the singles starting priorities")]
    [InlineData("F", 62, "Women", TestDisplayName = "Woman of 62")]
    [InlineData("M", 62, "Super Senior", TestDisplayName = "Man of 62")]
    [InlineData("M", 55, "Senior", TestDisplayName = "Man of 55")]
    [InlineData("M", 30, null, TestDisplayName = "Man of 30")]
    public void Place_ShouldFollowPriority(string gender, int age, string? expected)
    {
        // Arrange
        var sideCuts = SideCuts((Senior, 3), (Women, 1), (SuperSenior, 2));

        // Act
        var placement = SideCutPlacement.Place(sideCuts, GenderFrom(gender), Aged(age), OnDate);

        // Assert
        placement.Unknown.ShouldBeFalse();
        sideCuts.SingleOrDefault(s => s.SideCutId == placement.SideCutId)?.SideCut.Name.ShouldBe(expected);
        placement.SideCutId.HasValue.ShouldBe(expected is not null);
    }

    [Fact(DisplayName = "Place should leave a man of 55 out of a senior tournament's side cuts")]
    public void Place_ShouldBeNone_WhenNothingFits()
    {
        // Arrange
        var sideCuts = SideCuts((Women, 1), (SuperSenior, 2));

        // Act
        var placement = SideCutPlacement.Place(sideCuts, Gender.Male, Aged(55), OnDate);

        // Assert
        placement.ShouldBe(new SideCutPlacement(null, false));
    }

    [Theory(DisplayName = "Place should put a woman of 65 in whichever side cut has the lower number")]
    [InlineData(1, 2, true, TestDisplayName = "Women first")]
    [InlineData(2, 1, false, TestDisplayName = "Super Senior first")]
    public void Place_ShouldUseLowerNumber(int women, int superSenior, bool inWomen)
    {
        // Arrange
        var sideCuts = SideCuts((Women, women), (SuperSenior, superSenior));

        // Act
        var placement = SideCutPlacement.Place(sideCuts, Gender.Female, Aged(65), OnDate);

        // Assert
        placement.SideCutId.ShouldBe(inWomen ? Women.Id : SuperSenior.Id);
    }

    [Fact(DisplayName = "Place should show a bowler who fits a whole pool under the first in display order")]
    public void Place_ShouldUseDisplayOrder_WithinAPool()
    {
        // Arrange
        var sideCuts = SideCuts((Senior, 1), (SuperSenior, 1), (Women, 1));

        // Act
        var placement = SideCutPlacement.Place(sideCuts, Gender.Female, Aged(65), OnDate);

        // Assert
        placement.SideCutId.ShouldBe(Women.Id);
    }

    [Theory(DisplayName = "Place should be unknown when an earlier side cut cannot be ruled out")]
    [InlineData(null, 62, TestDisplayName = "No gender")]
    [InlineData("M", null, TestDisplayName = "No birth date")]
    public void Place_ShouldBeUnknown_WhenDataIsMissing(string? gender, int? age)
    {
        // Arrange
        var sideCuts = SideCuts((Women, 1), (SuperSenior, 2), (Senior, 3));

        // Act
        var placement = SideCutPlacement.Place(
            sideCuts, gender is null ? null : GenderFrom(gender), age is null ? null : Aged(age.Value), OnDate);

        // Assert
        placement.ShouldBe(new SideCutPlacement(null, true));
    }

    [Fact(DisplayName = "Place should not need a birth date when the first side cut already fits")]
    public void Place_ShouldBeKnown_WhenFirstSideCutFits()
    {
        // Arrange
        var sideCuts = SideCuts((Women, 1), (Senior, 2));

        // Act
        var placement = SideCutPlacement.Place(sideCuts, Gender.Female, null, OnDate);

        // Assert
        placement.ShouldBe(new SideCutPlacement(Women.Id, false));
    }

    [Fact(DisplayName = "Profiles should list today's six kinds, women first")]
    public void For_ShouldListSixKinds()
    {
        // Arrange
        // Act
        var profiles = SideCutProfile.For([Senior, SuperSenior, Women]);

        // Assert
        profiles.Select(p => (p.Gender?.Value, p.MinimumAge, p.MaximumAge, p.Fits.Count))
            .ShouldBe(
            [
                ("F", null, 49, 1),
                ("F", 50, 59, 2),
                ("F", 60, null, 3),
                ("M", null, 49, 0),
                ("M", 50, 59, 1),
                ("M", 60, null, 2)
            ]);
        profiles[2].Fits.ShouldBe([Women.Id, SuperSenior.Id, Senior.Id]);
    }

    [Fact(DisplayName = "Profiles should add the bands of a new side cut")]
    public void For_ShouldAddBands_ForAYouthSideCut()
    {
        // Arrange
        var youth = SideCutFactory.Create(name: "Youth", displayOrder: 4);
        var group = youth.AddCriteriaGroup(LogicalOperator.And, sortOrder: 1).Value;
        _ = youth.AddCriteria(group, minimumAge: null, maximumAge: 17);

        // Act
        var profiles = SideCutProfile.For([Senior, youth]);

        // Assert
        profiles.Select(p => (p.Gender?.Value, p.MinimumAge, p.MaximumAge, p.Fits.Count))
            .ShouldBe([(null, null, 17, 1), (null, 18, 49, 0), (null, 50, null, 1)]);
    }
}