using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.Api.TaxBandits;

/// <summary>
/// Reads TaxBandits' status strings, which differ between their pages. Anything unknown is not an answer.
/// </summary>
internal static class TaxBanditsStatus
{
    public static TinAnswer Map(string? status)
        => new string([.. (status ?? string.Empty).Where(c => c is not (' ' or '_'))]).ToUpperInvariant() switch
        {
            "SUCCESS" => TinAnswer.Matched,
            "FAILED" => TinAnswer.NotMatched,
            "CANCELED" or "CANCELLED" => TinAnswer.Canceled,
            "ORDERCREATED" or "UNDERPROCESS" or "SENTTOAGENCY" => TinAnswer.Pending,
            _ => TinAnswer.Unrecognized,
        };
}
