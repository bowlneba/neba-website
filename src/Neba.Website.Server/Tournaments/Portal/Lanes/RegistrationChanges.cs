using Neba.Website.Server.Tournaments.Detail.Lanes;

namespace Neba.Website.Server.Tournaments.Portal.Lanes;

/// <summary>What differs between two reads of a squad.</summary>
internal sealed record RegistrationChanges
{
    public static RegistrationChanges None { get; } = new() { Text = null, MovedIds = new HashSet<string>() };

    /// <summary>"Updated: lanes 5-6 and 9-10, plus No lane yet", or null when nothing changed.</summary>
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

        var pairs = LaneChanges.DescribePairs(changed.Select(registration => registration.FirstLane).OfType<int>());
        var noLane = changed.Exists(registration => registration.FirstLane is null);

        return new RegistrationChanges
        {
            Text = (pairs, noLane) switch
            {
                (null, _) => "Updated: No lane yet",
                (_, true) => pairs + ", plus No lane yet",
                _ => pairs
            },
            MovedIds = current
                .Where(registration => oldPlaces.TryGetValue(registration.RegistrationId, out var place)
                    && place != registration.Place)
                .Select(registration => registration.RegistrationId)
                .ToHashSet()
        };
    }
}