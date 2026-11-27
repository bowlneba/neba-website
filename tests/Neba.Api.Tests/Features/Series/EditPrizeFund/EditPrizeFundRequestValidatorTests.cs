using Neba.Api.Contracts.Series.EditPrizeFund;
using Neba.Api.Features.Series.EditPrizeFund;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Series;

namespace Neba.Api.Tests.Features.Series.EditPrizeFund;

[UnitTest]
[Component("Series")]
public sealed class EditPrizeFundRequestValidatorTests
{
    private readonly EditPrizeFundRequestValidator _validator = new();

    private static EditPrizeFundRequest Request(IReadOnlyList<SeriesPrizeInput>? amounts = null, int? version = null)
        => EditPrizeFundRequestFactory.Create(prizeFund: EditPrizeFundInputFactory.Create(version, amounts));

    private async Task<IEnumerable<string>> CodesAsync(EditPrizeFundRequest request)
        => (await _validator.ValidateAsync(request, TestContext.Current.CancellationToken)).Errors.Select(e => e.ErrorCode);

    [Fact(DisplayName = "Validate should pass for rows in range, and for no rows")]
    public async Task Validate_ShouldPass_ForValidRequests()
    {
        // Arrange
        var rows = Request([SeriesPrizeInputFactory.Create(1, 0m), SeriesPrizeInputFactory.Create(200, 99_999.99m)], 0);
        var none = Request([]);

        // Act
        var codes = (await CodesAsync(rows)).Concat(await CodesAsync(none));

        // Assert
        codes.ShouldBeEmpty();
    }

    [Theory(DisplayName = "Validate should fail for a row out of range")]
    [InlineData(0, 1, "EditPrizeFundRequest.PositionInvalid", TestDisplayName = "position zero")]
    [InlineData(201, 1, "EditPrizeFundRequest.PositionInvalid", TestDisplayName = "position above the cap")]
    [InlineData(1, -1, "EditPrizeFundRequest.AmountInvalid", TestDisplayName = "negative amount")]
    [InlineData(1, 100000, "EditPrizeFundRequest.AmountInvalid", TestDisplayName = "amount above the cap")]
    public async Task Validate_ShouldFail_ForRowOutOfRange(int position, int amount, string code)
    {
        // Arrange
        var request = Request([SeriesPrizeInputFactory.Create(position, amount)]);

        // Act
        var codes = await CodesAsync(request);

        // Assert
        codes.ShouldBe([code]);
    }

    [Fact(DisplayName = "Validate should fail for a position listed twice")]
    public async Task Validate_ShouldFail_ForDuplicatePosition()
    {
        // Arrange
        var request = Request([SeriesPrizeInputFactory.Create(1), SeriesPrizeInputFactory.Create(1)]);

        // Act
        var codes = await CodesAsync(request);

        // Assert
        codes.ShouldBe(["EditPrizeFundRequest.DuplicatePosition"]);
    }

    [Fact(DisplayName = "Validate should fail for more than 200 rows")]
    public async Task Validate_ShouldFail_ForTooManyRows()
    {
        // Arrange
        var request = Request([.. Enumerable.Range(1, 201).Select(position => SeriesPrizeInputFactory.Create(Math.Min(position, 200)))]);

        // Act
        var codes = await CodesAsync(request);

        // Assert
        codes.ShouldContain("EditPrizeFundRequest.TooManyRows");
    }

    [Fact(DisplayName = "Validate should fail for a negative Version and a short id")]
    public async Task Validate_ShouldFail_ForNegativeVersionAndShortId()
    {
        // Arrange
        var request = EditPrizeFundRequestFactory.Create("short", EditPrizeFundInputFactory.Create(version: -1));

        // Act
        var codes = await CodesAsync(request);

        // Assert
        codes.ShouldBe(["EditPrizeFundRequest.IdInvalidLength", "EditPrizeFundRequest.VersionInvalid"], ignoreOrder: true);
    }

#nullable disable
    [Fact(DisplayName = "Validate should fail with PrizeFundRequired for a missing prize fund")]
    public async Task Validate_ShouldFail_ForMissingPrizeFund()
    {
        // Arrange
        var request = new EditPrizeFundRequest { Id = new string('0', 26), PrizeFund = null };

        // Act
        var codes = await CodesAsync(request);

        // Assert
        codes.ShouldBe(["EditPrizeFundRequest.PrizeFundRequired"]);
    }

    [Fact(DisplayName = "Validate should fail for missing amounts and for an empty row")]
    public async Task Validate_ShouldFail_ForMissingAmountsAndRows()
    {
        // Arrange
        var noAmounts = EditPrizeFundRequestFactory.Create(prizeFund: new EditPrizeFundInput { Version = 1, Amounts = null });
        var emptyRow = Request([null]);

        // Act
        var missing = await CodesAsync(noAmounts);
        var empty = await CodesAsync(emptyRow);

        // Assert
        missing.ShouldBe(["EditPrizeFundRequest.AmountsRequired"]);
        empty.ShouldBe(["EditPrizeFundRequest.RowRequired"]);
    }
#nullable enable
}
