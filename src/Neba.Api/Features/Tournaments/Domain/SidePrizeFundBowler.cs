using Neba.Api.Features.Bowlers.Domain;

namespace Neba.Api.Features.Tournaments.Domain;

/// <summary>What a side prize fund needs to know about one bowler with a result.</summary>
public sealed record SidePrizeFundBowler(Gender? Gender, DateOnly? DateOfBirth, int ResultPlace)
{
    /// <summary>Whether the bowler is known to be under 18 on that day.</summary>
    public bool IsMinorOn(DateOnly date) => DateOfBirth is { } born && born.AddYears(18) > date;
}