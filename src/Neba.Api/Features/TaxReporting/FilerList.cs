namespace Neba.Api.Features.TaxReporting;

/// <summary>Anything but Completed says nothing about what the vendor holds.</summary>
internal sealed record FilerList(FilerCallOutcome Outcome, IReadOnlyList<FoundReturn> Returns);
