using Bogus;

using Neba.Api.Security.GetUserCounts;

namespace Neba.TestFactory.Security;

public static class UserCountsDtoFactory
{
    public const int ValidInvitationsPending = 2;

    internal static UserCountsDto Create(int? invitationsPending = null)
        => new() { InvitationsPending = invitationsPending ?? ValidInvitationsPending };

    internal static IReadOnlyCollection<UserCountsDto> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return [.. Enumerable.Range(0, count).Select(_ => new UserCountsDto { InvitationsPending = faker.Random.Int(0, 50) })];
    }
}
