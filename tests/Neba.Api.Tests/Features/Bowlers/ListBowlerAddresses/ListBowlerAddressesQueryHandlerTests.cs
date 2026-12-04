using Microsoft.Extensions.Time.Testing;

using Neba.Api.Database;
using Neba.Api.Features.Bowlers;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Bowlers.ListBowlerAddresses;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Contact;
using Neba.TestFactory.Infrastructure;

namespace Neba.Api.Tests.Features.Bowlers.ListBowlerAddresses;

[IntegrationTest]
[Component("Bowlers")]
[Collection<AppDbContextFixture>]
public sealed class ListBowlerAddressesQueryHandlerTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private readonly AppDbContext _dbContext = fixture.CreateDbContext();

    public async ValueTask InitializeAsync()
        => await fixture.ResetAsync();

    public async ValueTask DisposeAsync()
    {
        await fixture.ResetAsync();
        await _dbContext.DisposeAsync();
    }

    private ListBowlerAddressesQueryHandler CreateHandler() => new(_dbContext, new FakeTimeProvider(BowlerAddressSeed.Now));

    private async Task SeedAsync(params Bowler[] bowlers)
    {
        await _dbContext.Bowlers.AddRangeAsync(bowlers, TestContext.Current.CancellationToken);
        await _dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    [Theory(DisplayName = "Each filter should list its living bowlers by last name")]
    [InlineData("unverified", "Unverified", TestDisplayName = "Unverified")]
    [InlineData("noAddress", "NoAddress,RegionOnly", TestDisplayName = "No address")]
    [InlineData("cannotBeVerified", "Marked", TestDisplayName = "Cannot be verified")]
    [InlineData("verified", "Canadian,Changed,Failed,FreshPending,StalePending,TooLong,Verified", TestDisplayName = "Verified")]
    [InlineData("notSent", "Changed,Failed,StalePending,TooLong", TestDisplayName = "Not sent")]
    [InlineData("all", "Canadian,Changed,Failed,FreshPending,Marked,NoAddress,RegionOnly,StalePending,TooLong,Unverified,Verified", TestDisplayName = "All")]
    public async Task HandleAsync_ShouldApplyFilter(string filter, string expected)
    {
        // Arrange
        ArgumentNullException.ThrowIfNull(expected);
        await SeedAsync(BowlerAddressSeed.Create());

        // Act
        var result = await CreateHandler().HandleAsync(
            ListBowlerAddressesQueryFactory.Create(filter: BowlerAddressFilter.FromName(filter)), TestContext.Current.CancellationToken);

        // Assert
        result.Items.Select(item => item.Name.LastName).ShouldBe(expected.Split(','));
        result.TotalItems.ShouldBe(expected.Split(',').Length);
    }

    [Fact(DisplayName = "A row should carry the name, USBC ID, city, region and send state")]
    public async Task HandleAsync_ShouldProjectRow()
    {
        // Arrange
        var bowler = BowlerFactory.Create(
            usbcId: "4821-09317", softwareAddressStatus: SoftwareAddressStatus.Failed, softwareAddressStatusAt: BowlerAddressSeed.Now);
        await SeedAsync(bowler);

        // Act
        var result = await CreateHandler().HandleAsync(
            ListBowlerAddressesQueryFactory.Create(filter: BowlerAddressFilter.All), TestContext.Current.CancellationToken);

        // Assert
        var row = result.Items.ShouldHaveSingleItem();
        row.Id.ShouldBe(bowler.Id);
        row.Name.ShouldBe(bowler.Name);
        row.UsbcId.ShouldBe("4821-09317");
        row.City.ShouldBe(AddressFactory.ValidCity);
        row.Region.ShouldBe(AddressFactory.ValidUsState.Value);
        row.SoftwareSendStatus.ShouldBe(SoftwareAddressStatus.Failed.Name);
        row.SoftwareSendStatusAt.ShouldBe(BowlerAddressSeed.Now);
        row.IsNotSent.ShouldBeTrue();
    }

    [Fact(DisplayName = "A bowler without an address should have no city, region or send state")]
    public async Task HandleAsync_ShouldLeaveAddressEmpty_WhenThereIsNone()
    {
        // Arrange
        await SeedAsync(BowlerFactory.Create());

        // Act
        var result = await CreateHandler().HandleAsync(
            ListBowlerAddressesQueryFactory.Create(filter: BowlerAddressFilter.NoAddress), TestContext.Current.CancellationToken);

        // Assert
        var row = result.Items.ShouldHaveSingleItem();
        row.City.ShouldBeNull();
        row.Region.ShouldBeNull();
        row.SoftwareSendStatus.ShouldBeNull();
        row.IsNotSent.ShouldBeFalse();
    }

    [Fact(DisplayName = "Pages should keep bowlers with equal names in a fixed order and report the total")]
    public async Task HandleAsync_ShouldPageEqualNamesInIdOrder()
    {
        // Arrange
        Bowler[] bowlers = [.. Enumerable.Range(0, 3).Select(_ => BowlerFactory.Create())];
        await SeedAsync(bowlers);
        var ids = bowlers.Select(bowler => bowler.Id).OrderBy(id => id.Value.ToString(), StringComparer.Ordinal).ToList();
        var ct = TestContext.Current.CancellationToken;

        // Act
        var first = await CreateHandler().HandleAsync(
            ListBowlerAddressesQueryFactory.Create(filter: BowlerAddressFilter.All, page: 1, pageSize: 2), ct);
        var second = await CreateHandler().HandleAsync(
            ListBowlerAddressesQueryFactory.Create(filter: BowlerAddressFilter.All, page: 2, pageSize: 2), ct);

        // Assert
        first.Items.Concat(second.Items).Select(item => item.Id).ShouldBe(ids);
        first.Items.Count.ShouldBe(2);
        first.TotalItems.ShouldBe(3);
        second.TotalItems.ShouldBe(3);
    }

    [Theory(DisplayName = "Search should find a bowler by either name order, the nickname or the suffix")]
    [InlineData("marcus pell", TestDisplayName = "First then last")]
    [InlineData("Pell, Marcus", TestDisplayName = "Last then first")]
    [InlineData("pell, marc", TestDisplayName = "Part of last then first")]
    [InlineData("Mo Pell", TestDisplayName = "Nickname then last")]
    [InlineData("Pell, Mo", TestDisplayName = "Last then nickname")]
    [InlineData("Pell, Jr", TestDisplayName = "Last and suffix")]
    [InlineData("Pell, Marcus, Jr", TestDisplayName = "As the list shows it")]
    [InlineData("Pell, Mo, Jr", TestDisplayName = "Nickname, as the list shows it")]
    public async Task HandleAsync_ShouldSearchByName(string search)
    {
        // Arrange
        await SeedAsync(
            BowlerFactory.Create(name: NameFactory.Create(firstName: "Marcus", lastName: "Pell", suffix: NameSuffix.Jr, nickname: "Mo")),
            BowlerFactory.Create(name: NameFactory.Create(firstName: "Dana", lastName: "Jones")));

        // Act
        var result = await CreateHandler().HandleAsync(
            ListBowlerAddressesQueryFactory.Create(filter: BowlerAddressFilter.All, search: search), TestContext.Current.CancellationToken);

        // Assert
        result.Items.ShouldHaveSingleItem().Name.LastName.ShouldBe("Pell");
        result.TotalItems.ShouldBe(1);
    }

    [Theory(DisplayName = "Search should treat wildcard characters as themselves")]
    [InlineData("%", TestDisplayName = "Percent")]
    [InlineData("_", TestDisplayName = "Underscore")]
    [InlineData("\\", TestDisplayName = "Backslash")]
    public async Task HandleAsync_ShouldEscapeWildcards(string search)
    {
        // Arrange
        await SeedAsync(BowlerFactory.Create());

        // Act
        var result = await CreateHandler().HandleAsync(
            ListBowlerAddressesQueryFactory.Create(filter: BowlerAddressFilter.All, search: search), TestContext.Current.CancellationToken);

        // Assert
        result.Items.ShouldBeEmpty();
        result.TotalItems.ShouldBe(0);
    }
}