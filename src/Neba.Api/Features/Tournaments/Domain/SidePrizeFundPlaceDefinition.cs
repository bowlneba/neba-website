namespace Neba.Api.Features.Tournaments.Domain;

/// <summary>What one place of a side prize fund pays.</summary>
public sealed record SidePrizeFundPlaceDefinition(int Place, decimal Amount);
