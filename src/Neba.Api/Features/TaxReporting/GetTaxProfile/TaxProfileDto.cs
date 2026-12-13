using Neba.Api.Features.Bowlers.Domain;

namespace Neba.Api.Features.TaxReporting.GetTaxProfile;

internal sealed record TaxProfileDto
{
    public required BowlerId BowlerId { get; init; }

    public required Name Name { get; init; }

    public required bool HasSoftwareRecord { get; init; }

    public required string Status { get; init; }

    public required string Owner { get; init; }

    public required int TriesLeft { get; init; }

    public DateTimeOffset? CanTryAgainAtUtc { get; init; }

    public string? LastErrorCode { get; init; }

    public required IReadOnlyCollection<string> Differences { get; init; }

    public TaxVerificationDto? Verification { get; init; }

    public required IReadOnlyCollection<TaxHistoryDto> History { get; init; }

    public required uint Version { get; init; }
}
