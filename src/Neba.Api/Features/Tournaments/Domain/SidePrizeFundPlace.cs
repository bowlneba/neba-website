using ErrorOr;

namespace Neba.Api.Features.Tournaments.Domain;

/// <summary>What one place of a side prize fund pays.</summary>
public sealed class SidePrizeFundPlace
{
    /// <summary>The row's ID.</summary>
    public required SidePrizeFundPlaceId Id { get; init; }
    /// <summary>The place, from 1.</summary>
    public required int Place { get; init; }
    /// <summary>What it pays.</summary>
    public decimal Amount { get; private set; }

    internal static ErrorOr<SidePrizeFundPlace> Create(SidePrizeFundPlaceDefinition d) => d switch
    {
        { Amount: <= 0 or > SidePrizeFund.MaximumAmount } => SidePrizeFundErrors.AmountInvalid,
        { Place: < 1 } => SidePrizeFundErrors.PlacesNotConsecutive,
        _ => new SidePrizeFundPlace { Id = SidePrizeFundPlaceId.New(), Place = d.Place, Amount = d.Amount }
    };

    internal void Set(decimal amount) => Amount = amount;
}