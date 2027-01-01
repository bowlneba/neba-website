using Neba.Api.Contracts.Tournaments.GetTournament;

namespace Neba.TestFactory.Tournaments;

public static class TournamentSidePrizeFundResponseFactory
{
    public static TournamentSidePrizeFundResponse Create(
        string? name = null,
        int? minimumAge = null,
        int? maximumAge = null,
        string? gender = null,
        IReadOnlyCollection<TournamentSidePrizeFundSourceResponse>? sources = null,
        IReadOnlyCollection<TournamentSidePrizeFundWinnerResponse>? winners = null)
        => new()
        {
            Name = name ?? "Youth Prize Fund",
            MinimumAge = minimumAge,
            MaximumAge = maximumAge ?? (minimumAge is null && gender is null ? 17 : null),
            Gender = gender,
            Total = sources?.Sum(source => source.Amount) ?? 600m,
            Sources = sources ?? [TournamentSidePrizeFundSourceResponseFactory.Create()],
            Places = [SidePrizeFundPlaceResponseFactory.Create()],
            Winners = winners ?? []
        };
}
