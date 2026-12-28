namespace Neba.Api.Legacy.Tournaments;

internal sealed record LegacyMatchPlayHeaderRow(DateTime End, int? SinglesTournamentType, int? FinalsFormat, int? TeamSize);

internal sealed record LegacyMatchPlayRow(int Id, int BowlerId, int Round, int Score, int Games, int HighGame, bool Winner);
