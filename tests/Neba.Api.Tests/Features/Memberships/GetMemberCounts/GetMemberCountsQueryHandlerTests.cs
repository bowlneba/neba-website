using System.Globalization;

using Microsoft.Extensions.Time.Testing;

using Neba.Api.Contacts.Domain;
using Neba.Api.Contracts.Memberships;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Memberships;
using Neba.Api.Features.Memberships.GetMemberCounts;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Contact;
using Neba.TestFactory.Infrastructure;

namespace Neba.Api.Tests.Features.Memberships.GetMemberCounts;

[IntegrationTest]
[Component("Memberships")]
public sealed class GetMemberCountsQueryHandlerTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    public async ValueTask InitializeAsync() => await fixture.ResetAsync();

    public async ValueTask DisposeAsync() => await fixture.ResetAsync();

    private static Bowler Member(MembershipType type, DateOnly start, Address? address = null)
        => BowlerFactory.Create(address: address).WithMembership(type, start);

    private async Task SeedAsync(params Bowler[] bowlers)
    {
        await using var db = fixture.CreateDbContext();
        db.Bowlers.AddRange(bowlers);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    private async Task<MemberCountsDto> CountAsync(
        int year, string nowUtc = "2026-06-15T12:00:00Z", params string[] excludedTypes)
    {
        await using var db = fixture.CreateDbContext();
        var handler = new GetMemberCountsQueryHandler(
            new MembershipYearReader(db),
            db,
            new FakeTimeProvider(DateTimeOffset.Parse(nowUtc, CultureInfo.InvariantCulture)));

        return await handler.HandleAsync(
            new GetMemberCountsQuery { Year = year, ExcludedTypes = excludedTypes },
            TestContext.Current.CancellationToken);
    }

    private static int? CountAt(MemberCountsDto counts, int year, int month)
        => counts.Months.Single(m => m.MonthEnd.Year == year && m.MonthEnd.Month == month).Count;

    [Fact(DisplayName = "HandleAsync should count a bowler once, from the earliest start among the types shown")]
    public async Task HandleAsync_ShouldCountBowlerOnce_FromEarliestShownStart()
    {
        // Arrange
        await SeedAsync(BowlerFactory.Create()
            .WithMembership(MembershipType.New, new DateOnly(2026, 1, 10))
            .WithMembership(MembershipType.Renewal, new DateOnly(2026, 3, 10)));

        // Act
        var all = await CountAsync(2026);
        var withoutNew = await CountAsync(2026, excludedTypes: MembershipType.New.Value);

        // Assert
        all.Total.ShouldBe(1);
        CountAt(all, 2026, 1).ShouldBe(1);
        withoutNew.Total.ShouldBe(1);
        CountAt(withoutNew, 2026, 2).ShouldBe(0);
        CountAt(withoutNew, 2026, 3).ShouldBe(1);
    }

    [Fact(DisplayName = "HandleAsync should leave out members who hold only excluded types")]
    public async Task HandleAsync_ShouldLeaveOutExcludedTypes()
    {
        // Arrange
        await SeedAsync(
            Member(MembershipType.New, new DateOnly(2026, 1, 10)),
            Member(MembershipType.Renewal, new DateOnly(2026, 1, 10)));

        // Act
        var counts = await CountAsync(2026, excludedTypes: MembershipType.New.Value);

        // Assert
        counts.Total.ShouldBe(1);
    }

    [Fact(DisplayName = "HandleAsync should answer no data when every type is excluded")]
    public async Task HandleAsync_ShouldAnswerNoData_WhenEveryTypeExcluded()
    {
        // Arrange
        await SeedAsync(Member(MembershipType.New, new DateOnly(2026, 1, 10)));

        // Act
        var counts = await CountAsync(
            2026, excludedTypes: [.. MembershipYearReader.YearlyTypes.Select(type => type.Value)]);

        // Assert
        counts.Total.ShouldBeNull();
        counts.PriorTotalAtSameDate.ShouldBeNull();
        counts.States.ShouldBeEmpty();
        counts.Months.Count.ShouldBe(14);
        counts.Months.ShouldAllBe(month => month.Count == null && month.PriorCount == null);
    }

    [Fact(DisplayName = "HandleAsync should never count a temporary type")]
    public async Task HandleAsync_ShouldNeverCountTemporaryTypes()
    {
        // Arrange
        await SeedAsync(BowlerFactory.Create()
            .WithMembership(MembershipType.Guest, new DateOnly(2026, 1, 10), new DateOnly(2026, 1, 11)));

        // Act
        var counts = await CountAsync(2026);

        // Assert
        counts.Total.ShouldBeNull();
    }

    [Fact(DisplayName = "HandleAsync should split the total by New England state, Other and Unknown")]
    public async Task HandleAsync_ShouldSplitTotalByState()
    {
        // Arrange
        var start = new DateOnly(2026, 1, 10);
        await SeedAsync(
            Member(MembershipType.New, start, AddressFactory.CreateUsAddress(state: UsState.Massachusetts, coordinates: AddressFactory.ValidCoordinates)),
            Member(MembershipType.New, start, AddressFactory.CreateUsAddress(state: UsState.Massachusetts, coordinates: AddressFactory.ValidCoordinates)),
            Member(MembershipType.New, start, AddressFactory.CreateUsAddress(state: UsState.Connecticut, coordinates: AddressFactory.ValidCoordinates)),
            Member(MembershipType.New, start, AddressFactory.CreateUsAddress(state: UsState.NewYork, coordinates: AddressFactory.ValidCoordinates)),
            Member(MembershipType.New, start, AddressFactory.CreateCanadianAddress(coordinates: AddressFactory.ValidCoordinates)),
            Member(MembershipType.New, start));

        // Act
        var counts = await CountAsync(2026);

        // Assert
        counts.States.Select(row => (row.State, row.Count)).ShouldBe(
        [
            ("MA", 2), ("CT", 1), ("ME", 0), ("NH", 0), ("RI", 0), ("VT", 0),
            (MemberStateValues.Other, 2), (MemberStateValues.Unknown, 1)
        ]);
        counts.States.Sum(row => row.Count).ShouldBe(counts.Total!.Value);
    }

    [Fact(DisplayName = "HandleAsync should compare with the year before on the same date")]
    public async Task HandleAsync_ShouldComparePriorYearAtSameDate()
    {
        // Arrange
        await SeedAsync(
            Member(MembershipType.New, new DateOnly(2026, 6, 15)),
            Member(MembershipType.New, new DateOnly(2025, 6, 15)),
            Member(MembershipType.New, new DateOnly(2025, 6, 16)));

        // Act
        var counts = await CountAsync(2026);

        // Assert
        counts.AsOf.ShouldBe(new DateOnly(2026, 6, 15));
        counts.PriorTotalAtSameDate.ShouldBe(1);
    }

    [Fact(DisplayName = "HandleAsync should compare 29 February with 28 February of the year before")]
    public async Task HandleAsync_ShouldComparePriorYear_OnLeapDay()
    {
        // Arrange
        await SeedAsync(
            Member(MembershipType.New, new DateOnly(2028, 1, 10)),
            Member(MembershipType.New, new DateOnly(2027, 2, 28)),
            Member(MembershipType.New, new DateOnly(2027, 3, 1)));

        // Act
        var counts = await CountAsync(2028, "2028-02-29T12:00:00Z");

        // Assert
        counts.PriorTotalAtSameDate.ShouldBe(1);
    }

    [Fact(DisplayName = "HandleAsync should have no comparison when the year before has no members")]
    public async Task HandleAsync_ShouldHaveNoComparison_WhenNoPriorYear()
    {
        // Arrange
        await SeedAsync(Member(MembershipType.New, new DateOnly(2026, 1, 10)));

        // Act
        var counts = await CountAsync(2026);

        // Assert
        counts.Total.ShouldBe(1);
        counts.PriorTotalAtSameDate.ShouldBeNull();
        counts.Months.ShouldAllBe(month => month.PriorCount == null);
    }
}
