namespace Neba.Website.Server.Tournaments.Schedule;

/// <summary>A side prize fund as a tournament card names it.</summary>
public sealed record SeasonTournamentSidePrizeFundViewModel(string Name, decimal Total, IReadOnlyList<string> SponsorNames);
