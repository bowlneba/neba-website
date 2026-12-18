using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Features.TaxReporting;

[UnitTest]
[Component("TaxReporting")]
public sealed class TaxFormAmountsTests
{
    private const int Year = 2026;

    private static ITaxFormAmountSource[] Sources(params IReadOnlyDictionary<BowlerId, YearlyEarningsTotal>[] totals)
        => [.. totals.Select(total =>
        {
            var source = new Mock<ITaxFormAmountSource>(MockBehavior.Strict);
            source.SetupGet(s => s.Form).Returns(TaxForm.Misc1099);
            source.Setup(s => s.ReadTotalsAsync(Year, It.IsAny<IReadOnlyCollection<BowlerId>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(total);

            return source.Object;
        })];

    private static ITaxFormAmountSource LeftOut(BowlerId bowlerId, decimal amount)
    {
        var source = new Mock<ITaxFormAmountSource>(MockBehavior.Strict);
        source.SetupGet(s => s.Form).Returns(TaxForm.Misc1099);
        source.Setup(s => s.ListAtOrOverAsync(Year, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AtOrOverAmounts([], [TaxFormAmountFactory.Create(bowlerId, amount: amount)]));

        return source.Object;
    }

    [Fact(DisplayName = "Totals should add every source's parts and give zero for a bowler with none")]
    public async Task ReadTotalsAsync_ShouldAddSourcesAndGiveZeroForNone()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var earner = BowlerId.New();
        var idle = BowlerId.New();
        var sources = Sources(
            new Dictionary<BowlerId, YearlyEarningsTotal> { [earner] = YearlyEarningsTotalFactory.Create(100m, 0m) },
            new Dictionary<BowlerId, YearlyEarningsTotal> { [earner] = YearlyEarningsTotalFactory.Create(0m, 25m) });

        // Act
        var totals = await sources.ReadTotalsAsync(TaxForm.Misc1099, Year, [earner, idle], ct);

        // Assert
        totals[earner].ShouldBe(YearlyEarningsTotalFactory.Create(100m, 25m));
        totals[idle].ShouldBe(YearlyEarningsTotal.None);
    }

    [Fact(DisplayName = "Asking for nobody should read nothing")]
    public async Task ReadTotalsAsync_ShouldReadNothingForNobody()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var source = new Mock<ITaxFormAmountSource>(MockBehavior.Strict);
        ITaxFormAmountSource[] sources = [source.Object];

        // Act
        var totals = await sources.ReadTotalsAsync(TaxForm.Misc1099, Year, [], ct);

        // Assert
        totals.ShouldBeEmpty();
    }

    [Fact(DisplayName = "Left-out amounts from two sources should become one row per bowler")]
    public async Task ReadAtOrOverAsync_ShouldMergeByBowler()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowlerId = BowlerId.New();
        ITaxFormAmountSource[] sources = [LeftOut(bowlerId, 100m), LeftOut(bowlerId, 50m)];

        // Act
        var (reportable, leftOut) = await sources.ReadAtOrOverAsync(TaxForm.Misc1099, Year, ct);

        // Assert
        reportable.ShouldBeEmpty();
        leftOut.ShouldHaveSingleItem().Value.Amount.ShouldBe(150m);
    }

    [Theory(DisplayName = "Totals should read only the sources of the form asked for")]
    [InlineData(false, 100, 0, TestDisplayName = "1099-MISC never adds pay")]
    [InlineData(true, 0, 700, TestDisplayName = "1099-NEC adds only pay")]
    public async Task ReadTotalsAsync_ShouldUseOnlyTheFormsSources(bool nec, int prizes, int pay)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowlerId = BowlerId.New();
        ITaxFormAmountSource[] sources =
        [
            FormSource(TaxForm.Misc1099, bowlerId, YearlyEarningsTotalFactory.Create(100m, 0m)),
            FormSource(TaxForm.Nec1099, bowlerId, YearlyEarningsTotalFactory.Create(0m, 0m, pay: 700m))
        ];

        // Act
        var totals = await sources.ReadTotalsAsync(nec ? TaxForm.Nec1099 : TaxForm.Misc1099, Year, [bowlerId], ct);

        // Assert
        totals[bowlerId].TournamentPrizeMoney.ShouldBe(prizes);
        totals[bowlerId].Pay.ShouldBe(pay);
    }

    private static ITaxFormAmountSource FormSource(TaxForm form, BowlerId bowlerId, YearlyEarningsTotal total)
    {
        var source = new Mock<ITaxFormAmountSource>(MockBehavior.Strict);
        source.SetupGet(s => s.Form).Returns(form);
        // The other form's source is never read, so its setup is unused.
        source.Setup(s => s.ReadTotalsAsync(Year, It.IsAny<IReadOnlyCollection<BowlerId>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<BowlerId, YearlyEarningsTotal> { [bowlerId] = total });

        return source.Object;
    }
}
