using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Features.TaxReporting.GetTaxFiling;

namespace Neba.TestFactory.TaxReporting;

internal static class TaxFilingDtoFactory
{
    public const string ValidFilingId = "01000000000000000000000004";

    public static TaxFilingDto Create(
        TaxFilingId? id = null,
        string kind = "prepare",
        string state = "completed",
        string? failureCode = null,
        int returnCount = 1,
        IReadOnlyCollection<TaxFilingResultDto>? returns = null)
        => new(
            id ?? new TaxFilingId(ValidFilingId),
            kind, state, failureCode, returnCount,
            returns ?? [TaxFilingResultDtoFactory.Create()]);

    public static IReadOnlyCollection<TaxFilingDto> Bogus(int count, int? seed = null)
        => [.. Enumerable.Range(0, count).Select(i => Create(
            TaxFilingId.New(), returns: TaxFilingResultDtoFactory.Bogus(2, seed + i)))];
}
