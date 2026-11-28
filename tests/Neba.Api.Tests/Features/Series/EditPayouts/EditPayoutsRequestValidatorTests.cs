using Neba.Api.Contracts.Series;
using Neba.Api.Features.Series.EditPayouts;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Series;

namespace Neba.Api.Tests.Features.Series.EditPayouts;

[UnitTest]
[Component("Series")]
public sealed class EditPayoutsRequestValidatorTests
{
    private readonly EditPayoutsRequestValidator _validator = new();

    private async Task<IEnumerable<string>> CodesAsync(IReadOnlyList<SeriesPayoutAmountInput> amounts, int version = 1)
        => (await _validator.ValidateAsync(
                EditPayoutsRequestFactory.Create(payouts: EditPayoutsInputFactory.Create(version, amounts)),
                TestContext.Current.CancellationToken))
            .Errors.Select(e => e.ErrorCode);

    [Fact(DisplayName = "Validate should pass for rows in range")]
    public async Task Validate_ShouldPass_ForRowsInRange()
    {
        // Arrange
        IReadOnlyList<SeriesPayoutAmountInput> amounts = [SeriesPayoutAmountInputFactory.Create(1, 0m)];

        // Act
        var codes = await CodesAsync(amounts, 0);

        // Assert
        codes.ShouldBeEmpty();
    }

    [Theory(DisplayName = "Validate should fail for a row out of range")]
    [InlineData(0, 1, "EditPayoutsRequest.PositionInvalid", TestDisplayName = "position zero")]
    [InlineData(1, -1, "EditPayoutsRequest.AmountInvalid", TestDisplayName = "negative amount")]
    public async Task Validate_ShouldFail_ForRowOutOfRange(int position, int amount, string code)
    {
        // Arrange
        IReadOnlyList<SeriesPayoutAmountInput> amounts = [SeriesPayoutAmountInputFactory.Create(position, amount)];

        // Act
        var codes = await CodesAsync(amounts);

        // Assert
        codes.ShouldBe([code]);
    }

    [Fact(DisplayName = "Validate should fail for no rows, a position listed twice and a negative Version")]
    public async Task Validate_ShouldFail_ForEmptyDuplicateAndNegativeVersion()
    {
        // Arrange
        IReadOnlyList<SeriesPayoutAmountInput> twice = [SeriesPayoutAmountInputFactory.Create(1), SeriesPayoutAmountInputFactory.Create(1)];

        // Act
        var empty = await CodesAsync([]);
        var duplicate = await CodesAsync(twice, -1);

        // Assert
        empty.ShouldBe(["EditPayoutsRequest.AmountsRequired"]);
        duplicate.ShouldBe(["EditPayoutsRequest.VersionInvalid", "EditPayoutsRequest.DuplicatePosition"], ignoreOrder: true);
    }
}
