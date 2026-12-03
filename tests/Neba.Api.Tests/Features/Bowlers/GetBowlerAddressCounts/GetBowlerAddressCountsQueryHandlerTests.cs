using Microsoft.Extensions.Time.Testing;

using Neba.Api.Database;
using Neba.Api.Features.Bowlers.GetBowlerAddressCounts;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;

namespace Neba.Api.Tests.Features.Bowlers.GetBowlerAddressCounts;

[IntegrationTest]
[Component("Bowlers")]
[Collection<AppDbContextFixture>]
public sealed class GetBowlerAddressCountsQueryHandlerTests(AppDbContextFixture fixture)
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

    private GetBowlerAddressCountsQueryHandler CreateHandler() => new(_dbContext, new FakeTimeProvider(BowlerAddressSeed.Now));

    [Fact(DisplayName = "Counts should cover living bowlers, with the four main filters adding up to all")]
    public async Task HandleAsync_ShouldCountEachFilter()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await _dbContext.Bowlers.AddRangeAsync(BowlerAddressSeed.Create(), ct);
        await _dbContext.SaveChangesAsync(ct);

        // Act
        var result = await CreateHandler().HandleAsync(new GetBowlerAddressCountsQuery(), ct);

        // Assert
        result.ShouldBe(new BowlerAddressCountsDto
        {
            Unverified = 1,
            NoAddress = 2,
            CannotBeVerified = 1,
            NotSent = 4,
            Verified = 7,
            All = BowlerAddressSeed.Living.Count
        });
        (result.Unverified + result.NoAddress + result.CannotBeVerified + result.Verified).ShouldBe(result.All);
    }

    [Fact(DisplayName = "Counts should be zero when there is no bowler")]
    public async Task HandleAsync_ShouldReturnZeros_WhenThereAreNoBowlers()
    {
        // Arrange

        // Act
        var result = await CreateHandler().HandleAsync(new GetBowlerAddressCountsQuery(), TestContext.Current.CancellationToken);

        // Assert
        result.ShouldBe(new BowlerAddressCountsDto
        {
            Unverified = 0,
            NoAddress = 0,
            CannotBeVerified = 0,
            NotSent = 0,
            Verified = 0,
            All = 0
        });
    }
}
