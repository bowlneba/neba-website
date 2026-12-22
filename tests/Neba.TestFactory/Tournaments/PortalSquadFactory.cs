using Bogus;

using Neba.Website.Server.Tournaments.Portal;

namespace Neba.TestFactory.Tournaments;

public static class PortalSquadFactory
{
    public const string ValidId = "01JSQD1234567890ABCDEFGHIJ";
    public const int ValidNumber = 1;
    public static readonly DateTime ValidStartsAt = new(2027, 1, 16, 10, 0, 0, DateTimeKind.Unspecified);

    public static PortalSquad Create(string? id = null, int? number = null, DateTime? startsAt = null)
        => new()
        {
            Id = id ?? ValidId,
            Number = number ?? ValidNumber,
            StartsAt = startsAt ?? ValidStartsAt,
        };

    /// <summary>Squads in running order, four hours apart.</summary>
    public static IReadOnlyCollection<PortalSquad> Bogus(int count, int? seed = null)
    {
        var index = 0;
        var faker = new Faker<PortalSquad>()
            .CustomInstantiator(f =>
            {
                var position = index++;

                return Create(
                    id: f.Random.String2(26, "0123456789ABCDEFGHJKMNPQRSTVWXYZ"),
                    number: position + 1,
                    startsAt: ValidStartsAt.AddHours(position * 4));
            });

        if (seed.HasValue)
        {
            faker.UseSeed(seed.Value);
        }

        return faker.Generate(count);
    }
}