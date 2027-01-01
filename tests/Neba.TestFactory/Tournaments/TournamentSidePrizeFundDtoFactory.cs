using Neba.Api.Features.Tournaments.GetTournament;

namespace Neba.TestFactory.Tournaments;

public static class TournamentSidePrizeFundDtoFactory
{
    public static TournamentSidePrizeFundDto Create(
        string? name = null,
        int? minimumAge = null,
        int? maximumAge = null,
        string? gender = null,
        IReadOnlyCollection<TournamentSidePrizeFundSourceDto>? sources = null,
        IReadOnlyCollection<TournamentSidePrizeFundWinnerDto>? winners = null)
        => new()
        {
            Name = name ?? "Youth Prize Fund",
            MinimumAge = minimumAge,
            MaximumAge = maximumAge ?? (minimumAge is null && gender is null ? 17 : null),
            Gender = gender,
            Total = sources?.Sum(source => source.Amount) ?? 600m,
            Sources = sources ?? [TournamentSidePrizeFundSourceDtoFactory.Create()],
            Places = [new TournamentSidePrizeFundPlaceDto { Place = 1, Amount = 600m }],
            Winners = winners ?? []
        };
}
