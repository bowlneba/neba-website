using Bogus;

using Neba.Api.Contracts.Fines;
using Neba.Api.Contracts.Fines.GiveFine;

namespace Neba.TestFactory.Fines;

public static class GiveFineRequestFactory
{
    public const string ValidId = "01JZ8K3M4N5P6Q7R8S9T0V1W2X";

    public static GiveFineRequest Create(
        string? tournamentId = null,
        string? bowlerId = null,
        BowlerFineInput? fine = null)
        => new()
        {
            TournamentId = tournamentId ?? ValidId,
            BowlerId = bowlerId ?? ValidId,
            Fine = fine ?? BowlerFineInputFactory.Create()
        };

    public static IReadOnlyCollection<GiveFineRequest> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);

        return [.. Enumerable.Range(1, count).Select(number => Create(
            tournamentId: faker.Random.String2(25, "0123456789ABCDEFGHJKMNPQRSTVWXYZ").Insert(0, "0"),
            bowlerId: faker.Random.String2(25, "0123456789ABCDEFGHJKMNPQRSTVWXYZ").Insert(0, "0"),
            fine: BowlerFineInputFactory.Create(amount: faker.Random.Int(1, 20) * 5m)))];
    }
}
