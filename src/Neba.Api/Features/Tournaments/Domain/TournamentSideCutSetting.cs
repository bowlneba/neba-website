namespace Neba.Api.Features.Tournaments.Domain;

/// <summary>One side cut as staff set it on a tournament.</summary>
public sealed record TournamentSideCutSetting(SideCutId SideCutId, int Priority, int Ratio);
