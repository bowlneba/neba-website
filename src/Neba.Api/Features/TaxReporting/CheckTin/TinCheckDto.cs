namespace Neba.Api.Features.TaxReporting.CheckTin;

internal sealed record TinCheckDto
{
    public required string Status { get; init; }

    public required int TriesLeft { get; init; }

    public DateTimeOffset? CanTryAgainAtUtc { get; init; }
}
