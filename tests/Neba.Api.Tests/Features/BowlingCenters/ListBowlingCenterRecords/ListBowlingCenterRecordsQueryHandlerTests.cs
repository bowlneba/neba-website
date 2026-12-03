using Neba.Api.Database;
using Neba.Api.Features.BowlingCenters.Domain;
using Neba.Api.Features.BowlingCenters.ListBowlingCenterRecords;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.BowlingCenters;
using Neba.TestFactory.Contact;
using Neba.TestFactory.Infrastructure;

namespace Neba.Api.Tests.Features.BowlingCenters.ListBowlingCenterRecords;

[IntegrationTest]
[Component("BowlingCenters")]
[Collection<AppDbContextFixture>]
public sealed class ListBowlingCenterRecordsQueryHandlerTests(AppDbContextFixture fixture)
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

    private async Task SeedAsync(params BowlingCenter[] centers)
    {
        await _dbContext.BowlingCenters.AddRangeAsync(centers, TestContext.Current.CancellationToken);
        await _dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    private static BowlingCenter Center(string certificationNumber, string name, BowlingCenterStatus? status = null)
        => BowlingCenterFactory.Create(
            certificationNumber: CertificationNumberFactory.Create(certificationNumber), name: name, status: status);

    [Fact(DisplayName = "The list should include closed centers, ordered by name and then certification number")]
    public async Task HandleAsync_ShouldIncludeClosedCentersInOrder()
    {
        // Arrange
        await SeedAsync(
            Center("30000", "Beta Lanes"),
            Center("20000", "Alpha Lanes", BowlingCenterStatus.Closed),
            Center("10000", "Beta Lanes", BowlingCenterStatus.Closed));

        // Act
        var result = await new ListBowlingCenterRecordsQueryHandler(_dbContext).HandleAsync(
            ListBowlingCenterRecordsQueryFactory.Create(), TestContext.Current.CancellationToken);

        // Assert
        result.Items.Select(item => item.CertificationNumber).ShouldBe(["20000", "10000", "30000"]);
        result.TotalItems.ShouldBe(3);
    }

    [Fact(DisplayName = "A row should carry the number, name, city, state and status")]
    public async Task HandleAsync_ShouldProjectRow()
    {
        // Arrange
        await SeedAsync(Center("10000", "Alpha Lanes", BowlingCenterStatus.Closed));

        // Act
        var result = await new ListBowlingCenterRecordsQueryHandler(_dbContext).HandleAsync(
            ListBowlingCenterRecordsQueryFactory.Create(), TestContext.Current.CancellationToken);

        // Assert
        result.Items.ShouldHaveSingleItem().ShouldBe(BowlingCenterRecordSummaryDtoFactory.Create(
            certificationNumber: "10000",
            name: "Alpha Lanes",
            city: AddressFactory.ValidCity,
            region: AddressFactory.ValidUsState.Value,
            status: BowlingCenterStatus.Closed));
    }

    [Fact(DisplayName = "Pages should follow the order and report the total")]
    public async Task HandleAsync_ShouldPage()
    {
        // Arrange
        await SeedAsync(Center("10000", "Alpha"), Center("20000", "Beta"), Center("30000", "Gamma"));

        // Act
        var result = await new ListBowlingCenterRecordsQueryHandler(_dbContext).HandleAsync(
            ListBowlingCenterRecordsQueryFactory.Create(page: 2, pageSize: 2), TestContext.Current.CancellationToken);

        // Assert
        result.Items.ShouldHaveSingleItem().Name.ShouldBe("Gamma");
        result.TotalItems.ShouldBe(3);
    }

    [Theory(DisplayName = "Search should match part of the name, ignoring case")]
    [InlineData("alpha", TestDisplayName = "Lower case")]
    [InlineData("PHA LAN", TestDisplayName = "Middle, upper case")]
    public async Task HandleAsync_ShouldSearchByName(string search)
    {
        // Arrange
        await SeedAsync(Center("10000", "Alpha Lanes", BowlingCenterStatus.Closed), Center("20000", "Beta Bowl"));

        // Act
        var result = await new ListBowlingCenterRecordsQueryHandler(_dbContext).HandleAsync(
            ListBowlingCenterRecordsQueryFactory.Create(search: search), TestContext.Current.CancellationToken);

        // Assert
        result.Items.ShouldHaveSingleItem().Name.ShouldBe("Alpha Lanes");
        result.TotalItems.ShouldBe(1);
    }

    [Theory(DisplayName = "Search should treat wildcard characters as themselves")]
    [InlineData("%", TestDisplayName = "Percent")]
    [InlineData("_", TestDisplayName = "Underscore")]
    [InlineData("\\", TestDisplayName = "Backslash")]
    public async Task HandleAsync_ShouldEscapeWildcards(string search)
    {
        // Arrange
        await SeedAsync(Center("10000", "Alpha Lanes"));

        // Act
        var result = await new ListBowlingCenterRecordsQueryHandler(_dbContext).HandleAsync(
            ListBowlingCenterRecordsQueryFactory.Create(search: search), TestContext.Current.CancellationToken);

        // Assert
        result.Items.ShouldBeEmpty();
        result.TotalItems.ShouldBe(0);
    }
}
