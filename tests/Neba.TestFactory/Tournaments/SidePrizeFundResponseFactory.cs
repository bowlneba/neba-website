using Neba.Api.Contracts.Tournaments.SidePrizeFunds;

namespace Neba.TestFactory.Tournaments;

public static class SidePrizeFundResponseFactory
{
    public static SidePrizeFundResponse Create(
        string? id = null,
        string? name = null,
        int? minimumAge = null,
        int? maximumAge = null,
        string? gender = null,
        decimal? nebaMoney = null,
        decimal? total = null,
        IReadOnlyCollection<SidePrizeFundContributionResponse>? contributions = null,
        IReadOnlyCollection<SidePrizeFundPlaceResponse>? places = null,
        IReadOnlyCollection<SidePrizeFundWinnerResponse>? winners = null,
        IReadOnlyCollection<SidePrizeFundWinnerResponse>? suggestions = null,
        IReadOnlyCollection<SidePrizeFundBowlerResponse>? eligible = null,
        IReadOnlyCollection<SidePrizeFundBowlerResponse>? undecided = null)
        => new()
        {
            Id = id ?? SidePrizeFundIds.ValidFundId,
            Name = name ?? "Youth Prize Fund",
            MinimumAge = minimumAge,
            MaximumAge = maximumAge ?? (minimumAge is null && gender is null ? 17 : null),
            Gender = gender,
            NebaMoney = nebaMoney ?? 100m,
            Total = total ?? 600m,
            Contributions = contributions ?? [SidePrizeFundContributionResponseFactory.Create()],
            Places = places ?? [SidePrizeFundPlaceResponseFactory.Create()],
            Winners = winners ?? [],
            Suggestions = suggestions ?? [],
            Eligible = eligible ?? [SidePrizeFundBowlerResponseFactory.Create()],
            Undecided = undecided ?? []
        };
}
