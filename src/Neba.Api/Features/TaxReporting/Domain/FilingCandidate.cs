using Neba.Api.Contacts.Domain;
using Neba.Api.Features.Bowlers.Domain;

namespace Neba.Api.Features.TaxReporting.Domain;

/// <summary>The current facts about one bowler, read for review, Prepare and File.</summary>
internal sealed record FilingCandidate
{
    public required BowlerId BowlerId { get; init; }

    public required bool IsAtOrOverThreshold { get; init; }

    public required bool IsLeftOut { get; init; }

    public required bool HasSsnOnFile { get; init; }

    public required TinStatus TinStatus { get; init; }

    /// <summary>True when the stored pair hash no longer matches the name and SSN.</summary>
    public required bool TinPairChanged { get; init; }

    public required RecipientNameFormat Name { get; init; }

    public required Address? Address { get; init; }

    public required bool AddressCannotBeVerified { get; init; }

    public required string? Email { get; init; }

    public required YearlyEarningsTotal Earnings { get; init; }

    public required string? SsnHash { get; init; }

    /// <summary>True when another bowler with the same SSN hash has a live return or is also a candidate.</summary>
    public required bool SharesSsn { get; init; }

    public override string ToString() => BowlerId.ToString();
}
