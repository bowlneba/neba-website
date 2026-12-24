using Bogus;

using Neba.Api.Features.Fines.ListOutstandingFines;

namespace Neba.TestFactory.Fines;

internal static class ListOutstandingFinesRequestFactory
{
    public const string ValidTournamentId = "01JZ8K3M4N5P6Q7R8S9T0V1W2X";

    public static ListOutstandingFinesRequest Create(
        string? tournamentId = null)
        => new()
        {
            TournamentId = tournamentId ?? ValidTournamentId
        };

    public static IReadOnlyCollection<ListOutstandingFinesRequest> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);

        return [.. Enumerable.Range(1, count).Select(number => Create(
            tournamentId: faker.Random.String2(25, "0123456789ABCDEFGHJKMNPQRSTVWXYZ").Insert(0, "0")))];
    }
}
