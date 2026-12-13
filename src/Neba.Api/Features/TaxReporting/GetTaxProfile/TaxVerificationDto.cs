namespace Neba.Api.Features.TaxReporting.GetTaxProfile;

internal sealed record TaxVerificationDto
{
    public required DateTimeOffset AtUtc { get; init; }

    public required string ByName { get; init; }

    public string? Reason { get; init; }
}
