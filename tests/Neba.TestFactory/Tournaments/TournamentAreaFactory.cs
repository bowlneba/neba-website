using Bogus;

using Neba.Api.Contracts.Security;
using Neba.Website.Server.Tournaments.Portal;

namespace Neba.TestFactory.Tournaments;

internal static class TournamentAreaFactory
{
    public const string ValidName = "Lane Pattern";
    public const string ValidGroup = TournamentAreaGroups.Setup;
    public const string ValidPath = "lane-pattern";
    public const string ValidIcon = "water_drop";
    public static readonly Permissions ValidPermission = Permissions.ManageTournamentStatus;

    public static TournamentArea Create(
        string? name = null,
        string? group = null,
        string? path = null,
        bool? isPerSquad = null,
        string? icon = null,
        Permissions? permission = null,
        bool? isPlaceholder = null,
        bool? hiddenForTeams = null)
        => new()
        {
            Name = name ?? ValidName,
            Group = group ?? ValidGroup,
            Path = path ?? ValidPath,
            IsPerSquad = isPerSquad ?? false,
            Icon = icon ?? ValidIcon,
            Permission = permission ?? ValidPermission,
            IsPlaceholder = isPlaceholder ?? false,
            HiddenForTeams = hiddenForTeams ?? false,
        };

    public static IReadOnlyCollection<TournamentArea> Bogus(int count, int? seed = null)
    {
        // Counted per call, not with Faker.UniqueIndex, which is shared by the process and would change a seed's output.
        var index = 0;
        var faker = new Faker<TournamentArea>()
            .CustomInstantiator(f => Create(
                name: f.Commerce.Department(1),
                path: $"{f.Lorem.Slug()}-{index++}",
                isPerSquad: f.Random.Bool(),
                permission: f.PickRandom<Permissions>(Permissions.List)));

        if (seed.HasValue)
        {
            faker.UseSeed(seed.Value);
        }

        return faker.Generate(count);
    }
}