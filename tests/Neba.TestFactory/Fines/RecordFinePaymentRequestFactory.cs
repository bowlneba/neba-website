using Bogus;

using Neba.Api.Contracts.Fines;
using Neba.Api.Contracts.Fines.RecordFinePayment;

namespace Neba.TestFactory.Fines;

public static class RecordFinePaymentRequestFactory
{
    public const string ValidId = "01JZ8K3M4N5P6Q7R8S9T0V1W2X";
    public const uint ValidVersion = 731;

    public static RecordFinePaymentRequest Create(
        string? fineId = null,
        uint? version = null,
        DateOnly? paidOn = null,
        string? tournamentId = null,
        string? squadId = null)
        => new()
        {
            FineId = fineId ?? ValidId,
            Version = version ?? ValidVersion,
            Payment = new FinePaymentInput
            {
                PaidOn = paidOn ?? new DateOnly(2027, 1, 9),
                TournamentId = tournamentId,
                SquadId = squadId
            }
        };

    public static IReadOnlyCollection<RecordFinePaymentRequest> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);

        return [.. Enumerable.Range(1, count).Select(number => Create(
            fineId: faker.Random.String2(25, "0123456789ABCDEFGHJKMNPQRSTVWXYZ").Insert(0, "0"),
            version: faker.Random.UInt(1, 1000),
            paidOn: new DateOnly(2027, 1, 1).AddDays(faker.Random.Int(0, 300)),
            tournamentId: faker.Random.String2(25, "0123456789ABCDEFGHJKMNPQRSTVWXYZ").Insert(0, "0")))];
    }
}