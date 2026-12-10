using Microsoft.Extensions.Time.Testing;

using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.ListTaxYears;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;

namespace Neba.Api.Tests.Features.TaxReporting.ListTaxYears;

[IntegrationTest]
[Component("TaxReporting")]
public sealed class ListTaxYearsQueryHandlerTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    public async ValueTask InitializeAsync() => await fixture.ResetAsync();

    public async ValueTask DisposeAsync() => await fixture.ResetAsync();

    [Theory(DisplayName = "HandleAsync should mark the Eastern year as current around New Year")]
    [InlineData("2027-01-01T04:59:00Z", 2026, TestDisplayName = "Just before midnight Eastern: 2026 is current")]
    [InlineData("2027-01-01T05:00:00Z", 2027, TestDisplayName = "At midnight Eastern: 2027 is current")]
    public async Task HandleAsync_ShouldMarkEasternYearAsCurrent(string nowUtc, int expectedCurrentYear)
    {
        // Arrange
        await using var db = fixture.CreateDbContext();
        var handler = new ListTaxYearsQueryHandler(
            new YearlyEarningsReader(db, new SsnOnFile(db)),
            new FakeTimeProvider(DateTimeOffset.Parse(nowUtc, System.Globalization.CultureInfo.InvariantCulture)));

        // Act
        var years = await handler.HandleAsync(new ListTaxYearsQuery(), TestContext.Current.CancellationToken);

        // Assert
        years.Where(year => year.IsCurrent).ShouldHaveSingleItem().Year.ShouldBe(expectedCurrentYear);
        years.Select(year => year.Year).ShouldBe(years.Select(year => year.Year).OrderByDescending(year => year));
    }
}
