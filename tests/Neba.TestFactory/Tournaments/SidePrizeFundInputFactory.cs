using Neba.Api.Contracts.Tournaments.SidePrizeFunds;

namespace Neba.TestFactory.Tournaments;

public static class SidePrizeFundInputFactory
{
    public static SidePrizeFundInput Create(
        string? name = null,
        int? minimumAge = null,
        int? maximumAge = null,
        string? gender = null,
        decimal? nebaMoney = null,
        IReadOnlyCollection<SidePrizeFundContributionInput>? contributions = null,
        IReadOnlyCollection<SidePrizeFundPlaceInput>? places = null)
        => new()
        {
            Name = name ?? "Youth Prize Fund",
            MinimumAge = minimumAge,
            MaximumAge = maximumAge ?? (minimumAge is null && gender is null ? 17 : null),
            Gender = gender,
            NebaMoney = nebaMoney ?? 100m,
            Contributions = contributions ?? [SidePrizeFundContributionInputFactory.Create()],
            Places = places ?? [SidePrizeFundPlaceInputFactory.Create()]
        };
}
