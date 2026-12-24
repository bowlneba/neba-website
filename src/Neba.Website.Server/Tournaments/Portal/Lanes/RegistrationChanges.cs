using Neba.Website.Server.Tournaments.Detail.Lanes;

namespace Neba.Website.Server.Tournaments.Portal.Lanes;

/// <summary>What differs between two reads of a squad.</summary>
internal sealed record RegistrationChanges
{
    public static RegistrationChanges None { get; } = new() { Text = null, MovedIds = new HashSet<string>() };

    /// <summary>"Updated: lanes 5-6 and 9-10", or null when nothing changed.</summary>
    public required string? Text { get; init; }

    /// <summary>The registrations now on another pair or spot.</summary>
    public required IReadOnlySet<string> MovedIds { get; init; }

    public static RegistrationChanges Between(SquadLanesViewModel before, SquadLanesViewModel after)
    {
        var old = before.Registrations.ToHashSet();
        var current = after.Registrations.ToHashSet();
        List<RegistrationViewModel> changed = [.. old.Except(current), .. current.Except(old)];

        if (changed.Count == 0)
        {
            return None;
        }

        var oldPlaces = old.ToDictionary(registration => registration.RegistrationId, registration => registration.Place);

        return new RegistrationChanges
        {
            Text = LaneChanges.DescribePairs(changed.Select(registration => registration.FirstLane).OfType<int>())
                ?? "Updated: No lane yet",
            MovedIds = current
                .Where(registration => oldPlaces.TryGetValue(registration.RegistrationId, out var place)
                    && place != registration.Place)
                .Select(registration => registration.RegistrationId)
                .ToHashSet()
        };
    }
}
