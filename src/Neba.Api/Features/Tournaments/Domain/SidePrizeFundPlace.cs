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

    internal static ErrorOr<SidePrizeFundPlace> Create(SidePrizeFundPlaceDefinition d)
    {
        if (d.Amount is <= 0 or > SidePrizeFund.MaximumAmount)
        {
            return SidePrizeFundErrors.AmountInvalid;
        }

        if (d.Place < 1)
        {
            return SidePrizeFundErrors.PlacesNotConsecutive;
        }

        return new SidePrizeFundPlace { Id = SidePrizeFundPlaceId.New(), Place = d.Place, Amount = d.Amount };
    }

    internal void Set(decimal amount) => Amount = amount;
}