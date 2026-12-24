using Bogus;

using Neba.Api.Contracts.Tournaments.ListSquads;

namespace Neba.TestFactory.Tournaments;

public static class SquadResponseFactory
{
    public const string ValidSquadId = "01JZ8K3M4N5P6Q7R8S9T0V1W2Y";
    public static readonly DateTimeOffset ValidStartsAt = new(2027, 1, 9, 9, 0, 0, TimeSpan.FromHours(-5));

    public static SquadResponse Create(string? squadId = null, DateTimeOffset? startsAt = null)
        => new()
        {
            SquadId = squadId ?? ValidSquadId,
            StartsAt = startsAt ?? ValidStartsAt
        };

    /// <summary>Squads in running order, four hours apart.</summary>
    public static IReadOnlyCollection<SquadResponse> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);

        return [.. Enumerable.Range(0, count).Select(index => Create(
            squadId: faker.Random.String2(26, "0123456789ABCDEFGHJKMNPQRSTVWXYZ"),
            startsAt: ValidStartsAt.AddHours(index * 4)))];
    }
}
