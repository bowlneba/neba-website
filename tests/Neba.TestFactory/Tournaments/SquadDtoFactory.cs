using Bogus;

using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.ListSquads;

namespace Neba.TestFactory.Tournaments;

internal static class SquadDtoFactory
{
    public const string ValidId = "01JZ8K3M4N5P6Q7R8S9T0V1W2Y";
    public static readonly DateTimeOffset ValidStartsAt = new(2027, 1, 9, 9, 0, 0, TimeSpan.FromHours(-5));

    public static SquadDto Create(SquadId? id = null, DateTimeOffset? startsAt = null)
        => new()
        {
            Id = id ?? new SquadId(ValidId),
            StartsAt = startsAt ?? ValidStartsAt
        };

    /// <summary>Squads in running order, four hours apart.</summary>
    public static IReadOnlyCollection<SquadDto> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);

        return [.. Enumerable.Range(0, count).Select(index => Create(
            id: new SquadId(faker.Random.String2(26, "0123456789ABCDEFGHJKMNPQRSTVWXYZ").Remove(0, 1).Insert(0, "0")),
            startsAt: ValidStartsAt.AddHours(index * 4)))];
    }
}
