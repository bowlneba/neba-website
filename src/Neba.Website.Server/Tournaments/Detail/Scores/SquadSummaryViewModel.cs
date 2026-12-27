namespace Neba.Website.Server.Tournaments.Detail.Scores;

/// <summary>The parts of the summary line. The page bolds the spots and the advancing count.</summary>
/// <param name="Entries">"93 entries"</param>
/// <param name="Spots">"5 spots"; null with no ratio.</param>
/// <param name="Advancing">"7 advance"; null unless a tie at the cut adds more.</param>
public sealed record SquadSummaryViewModel(string Entries, string? Spots, string? Advancing);