using Neba.Api.Contracts.TaxReporting.GetTaxPay;

namespace Neba.TestFactory.TaxReporting;

public static class TaxPayResponseFactory
{
    public const int ValidYear = 2026;
    public const decimal ValidThreshold = 2_000m;      // the seeded 2026 row
    public const bool ValidIsComplete = false;
    public const string ValidCompletedByName = "Dana Reyes";
    public static readonly DateTimeOffset ValidCompletedAtUtc = new(2027, 1, 10, 14, 41, 0, TimeSpan.Zero);

    /// <summary>Pass <paramref name="noThreshold"/> for a year with no threshold row. HasMarkedAmounts follows the rows.</summary>
    public static TaxPayResponse Create(
        int? year = null,
        decimal? thresholdAmount = null,
        bool? noThreshold = null,
        bool? isComplete = null,
        string? completedByName = null,
        DateTimeOffset? completedAtUtc = null,
        IReadOnlyCollection<TaxPayAmountResponse>? amounts = null)
    {
        var complete = isComplete ?? ValidIsComplete;
        var rows = amounts ?? [];

        return new()
        {
            Year = year ?? ValidYear,
            Threshold = noThreshold == true ? null : thresholdAmount ?? ValidThreshold,
            IsComplete = complete,
            CompletedByName = complete ? completedByName ?? ValidCompletedByName : null,
            CompletedAtUtc = complete ? completedAtUtc ?? ValidCompletedAtUtc : null,
            HasMarkedAmounts = rows.Any(row => row.IsCountChanged),
            Amounts = rows,
        };
    }

    public static IReadOnlyCollection<TaxPayResponse> Bogus(int count, int? seed = null)
        => [.. Enumerable.Range(0, count).Select(i => Create(
            year: ValidYear - i,
            amounts: TaxPayAmountResponseFactory.Bogus(2, SeededFaker.Create(seed.HasValue ? seed + i : null))))];
}
