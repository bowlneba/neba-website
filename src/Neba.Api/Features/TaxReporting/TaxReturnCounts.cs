namespace Neba.Api.Features.TaxReporting;

/// <summary>Returns that need attention.</summary>
internal sealed record TaxReturnCounts(int Rejected, int Error, int Changed);
