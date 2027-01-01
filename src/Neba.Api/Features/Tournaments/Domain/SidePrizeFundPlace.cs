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

    internal static SidePrizeFundPlace Create(SidePrizeFundPlaceDefinition d)
    {
        var place = new SidePrizeFundPlace { Id = SidePrizeFundPlaceId.New(), Place = d.Place };
        place.Set(d.Amount);
        return place;
    }

    internal void Set(decimal amount) => Amount = amount;
}
