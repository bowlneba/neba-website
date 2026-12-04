using Bogus;

using Neba.Api.Contracts.Security.GetUserCounts;

namespace Neba.TestFactory.Security;

public static class UserCountsResponseFactory
{
    public const int ValidInvitationsPending = 2;

    public static UserCountsResponse Create(int? invitationsPending = null)
        => new() { InvitationsPending = invitationsPending ?? ValidInvitationsPending };

    public static IReadOnlyCollection<UserCountsResponse> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return [.. Enumerable.Range(0, count).Select(_ => new UserCountsResponse { InvitationsPending = faker.Random.Int(0, 50) })];
    }
}
