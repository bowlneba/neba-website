using Neba.Api.Features.Bowlers.Domain;

namespace Neba.Api.Features.Tournaments.Domain;

/// <summary>What a side prize fund needs to know about one bowler with a result.</summary>
public sealed record SidePrizeFundBowler(Gender? Gender, DateOnly? DateOfBirth, int ResultPlace);
