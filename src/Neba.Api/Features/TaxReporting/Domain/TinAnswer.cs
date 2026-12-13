namespace Neba.Api.Features.TaxReporting.Domain;

/// <summary>
/// What TaxBandits said about one request.
/// </summary>
internal enum TinAnswer
{
    Pending,
    Matched,
    NotMatched,
    Canceled,
    Unrecognized,
}
