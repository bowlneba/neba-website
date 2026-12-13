namespace Neba.Api.Features.TaxReporting.GetTaxProfile;

internal sealed record TaxHistoryDto
{
    public required string Action { get; init; }

    public required string Reason { get; init; }

    public required string ByName { get; init; }

    public required DateTimeOffset AtUtc { get; init; }
}
