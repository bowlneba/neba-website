using Neba.Api.Contracts.OilPatterns.ListOilPatterns;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.OilPatterns;
using Neba.Website.Server.Management.Seasons.OilPatterns;

namespace Neba.Website.Tests.Management.OilPatterns;

[UnitTest]
[Component("Website.Management.OilPatterns")]
public sealed class OilPatternListQueryTests
{
    private static OilPatternListQuery Parse(
        string? search = null, string? minLength = null, string? maxLength = null, string? minRatio = null,
        string? maxRatio = null, string? minVolume = null, string? maxVolume = null, string? sort = null,
        string? desc = null, string? page = null)
        => OilPatternListQuery.Parse(new()
        {
            Search = search,
            MinLength = minLength,
            MaxLength = maxLength,
            MinRatio = minRatio,
            MaxRatio = maxRatio,
            MinVolume = minVolume,
            MaxVolume = maxVolume,
            Sort = sort,
            Desc = desc,
            Page = page
        });

    private static readonly OilPatternSummaryResponse[] Patterns =
    [
        OilPatternSummaryResponseFactory.Create(oilPatternId: "1", name: "Typhoon", length: 40, volume: 24, leftRatio: 5, rightRatio: 3,
            lengthCategory: "Medium", ratioCategory: "Challenge"),
        OilPatternSummaryResponseFactory.Create(oilPatternId: "2", name: "badger", length: 52, volume: 30, leftRatio: 2, rightRatio: 8,
            lengthCategory: "Long", ratioCategory: "Recreation"),
        OilPatternSummaryResponseFactory.Create(oilPatternId: "3", name: "Cheetah", length: 33, volume: 22.5m, leftRatio: 2.5m, rightRatio: 2.5m,
            lengthCategory: "Short", ratioCategory: "Sport")
    ];

    private static IEnumerable<string> Names(OilPatternListQuery query) => query.Apply(Patterns).Select(pattern => pattern.Name);

    [Fact(DisplayName = "A bad value should be dropped")]
    public void Parse_ShouldDropBadValues()
    {
        // Arrange
        // Act
        var query = Parse(search: "  ", minLength: "long", maxRatio: "-1", sort: "kegel", desc: "yes", page: "0");

        // Assert
        query.ShouldBe(new OilPatternListQuery());
        query.HasFilters.ShouldBeFalse();
    }

    [Fact(DisplayName = "A value outside a slider should be clamped, and an end should mean no limit")]
    public void Parse_ShouldClampValues()
    {
        // Arrange
        // Act
        var query = Parse(minLength: "10", maxLength: "90", minRatio: "0", maxRatio: "10", minVolume: "12.5", maxVolume: "70");

        // Assert
        query.ShouldBe(new OilPatternListQuery { MinVolume = 12.5m });
    }

    [Fact(DisplayName = "A minimum above its maximum should drop both")]
    public void Parse_ShouldDropBoth_WhenMinimumIsAboveMaximum()
    {
        // Arrange
        // Act
        var query = Parse(minLength: "45", maxLength: "35");

        // Assert
        query.ShouldBe(new OilPatternListQuery());
    }

    [Fact(DisplayName = "An address should round-trip")]
    public void ToHref_ShouldRoundTrip()
    {
        // Arrange
        var query = new OilPatternListQuery
        {
            Search = "a&b c",
            MinLength = 35,
            MaxLength = 45,
            MinRatio = 2.5m,
            MaxRatio = 8,
            MinVolume = 20,
            MaxVolume = 30.5m,
            Sort = "ratio",
            Descending = true,
            Page = 3
        };

        // Act
        var href = query.ToHref();

        // Assert
        href.ShouldBe("/management/oil-patterns?search=a%26b%20c&minLength=35&maxLength=45&minRatio=2.5&maxRatio=8&minVolume=20&maxVolume=30.5&sort=ratio&desc=true&page=3");
        Parse(search: "a&b c", minLength: "35", maxLength: "45", minRatio: "2.5", maxRatio: "8", minVolume: "20",
            maxVolume: "30.5", sort: "ratio", desc: "true", page: "3").ShouldBe(query);
    }

    [Fact(DisplayName = "A new sort column should start ascending, and a second click should reverse it")]
    public void SortedBy_ShouldToggle()
    {
        // Arrange
        var query = new OilPatternListQuery { Page = 3 };

        // Act
        var first = query.SortedBy("length");
        var second = first.SortedBy("length");
        var name = query.SortedBy("name");

        // Assert
        (first.Sort, first.Descending, first.Page).ShouldBe(("length", false, 1));
        second.Descending.ShouldBeTrue();
        (name.Sort, name.Descending).ShouldBe((null, true));
    }

    [Theory(DisplayName = "Each filter should include its edges, and ratio should use the higher side")]
    [InlineData("search", "HOO", "HOO", "Typhoon", TestDisplayName = "search ignores case")]
    [InlineData("length", "40", "40", "Typhoon", TestDisplayName = "length")]
    [InlineData("volume", "22.5", "22.5", "Cheetah", TestDisplayName = "volume")]
    [InlineData("ratio", "8", "8", "badger", TestDisplayName = "right side is higher")]
    [InlineData("ratio", "5", "5", "Typhoon", TestDisplayName = "left side is higher")]
    public void Apply_ShouldFilter(string filter, string low, string high, string expected)
    {
        // Arrange
        var query = filter switch
        {
            "search" => Parse(search: low),
            "length" => Parse(minLength: low, maxLength: high),
            "volume" => Parse(minVolume: low, maxVolume: high),
            _ => Parse(minRatio: low, maxRatio: high)
        };

        // Act
        var names = Names(query);

        // Assert
        names.ShouldBe([expected]);
    }

    [Theory(DisplayName = "Each sort key should order both ways, ties by name")]
    [InlineData(null, "badger,Cheetah,Typhoon", "Typhoon,Cheetah,badger", TestDisplayName = "name")]
    [InlineData("length", "Cheetah,Typhoon,badger", "badger,Typhoon,Cheetah", TestDisplayName = "length")]
    [InlineData("volume", "Cheetah,Typhoon,badger", "badger,Typhoon,Cheetah", TestDisplayName = "volume")]
    [InlineData("ratio", "Cheetah,Typhoon,badger", "badger,Typhoon,Cheetah", TestDisplayName = "ratio")]
    [InlineData("category", "Cheetah,Typhoon,badger", "badger,Typhoon,Cheetah", TestDisplayName = "category")]
    public void Apply_ShouldSort(string? sort, string ascending, string descending)
    {
        // Arrange
        var query = new OilPatternListQuery { Sort = sort };

        // Act
        var up = Names(query);
        var down = Names(query with { Descending = true });

        // Assert
        string.Join(',', up).ShouldBe(ascending);
        string.Join(',', down).ShouldBe(descending);
    }
}