namespace Neba.Api.Features.TaxReporting;

/// <summary>
/// Whether a lookup of a request found it.
/// </summary>
internal enum TinLookupOutcome
{
    Found,
    NotFound,
    Unavailable,
}
