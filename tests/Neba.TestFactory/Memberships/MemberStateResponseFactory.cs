using Neba.Api.Contracts.Memberships;
using Neba.Api.Contracts.Memberships.GetMemberCounts;

namespace Neba.TestFactory.Memberships;

public static class MemberStateResponseFactory
{
    public const string ValidState = "CT";
    public const int ValidCount = 312;

    public static MemberStateResponse Create(string? state = null, int? count = null)
        => new()
        {
            State = state ?? ValidState,
            Count = count ?? ValidCount
        };

    // Correlation: distinct rows, in the order New England, Other, Unknown.
    internal static IReadOnlyCollection<MemberStateResponse> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. MemberStateValues.NewEngland
            .Append(MemberStateValues.Other)
            .Append(MemberStateValues.Unknown)
            .Take(count)
            .Select(state => Create(state: state, count: faker.Random.Int(0, 400)))];
    }

    public static IReadOnlyCollection<MemberStateResponse> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
