using Bogus;

using Neba.Api.Contracts.Fines;

namespace Neba.TestFactory.Fines;

public static class BowlerFineResponseFactory
{
    public const string ValidId = "01JZ8K3M4N5P6Q7R8S9T0V1W2X";
    public const uint ValidVersion = 731;

    public static BowlerFineResponse Create(
        string? id = null,
        string? bowlerId = null,
        string? bowlerName = null,
        string? fineTemplateId = null,
        string? name = null,
        decimal? amount = null,
        string? note = null,
        string? status = null,
        string? givenTournamentId = null,
        string? givenTournamentName = null,
        DateOnly? givenTournamentStartDate = null,
        string? givenSquadId = null,
        DateTimeOffset? givenSquadStartsAt = null,
        DateOnly? paidOn = null,
        string? paidTournamentId = null,
        string? paidTournamentName = null,
        string? paidSquadId = null,
        DateTimeOffset? paidSquadStartsAt = null,
        string? waiveReason = null,
        uint? version = null)
        => new()
        {
            Id = id ?? ValidId,
            BowlerId = bowlerId ?? ValidId,
            BowlerName = bowlerName ?? "Pell, Marcus",
            FineTemplateId = fineTemplateId ?? ValidId,
            Name = name ?? FineTemplateFactory.ValidName,
            Amount = amount ?? FineTemplateFactory.ValidDefaultAmount,
            Note = note,
            Status = status ?? FineStatusValues.Unpaid,
            GivenTournamentId = givenTournamentId ?? ValidId,
            GivenTournamentName = givenTournamentName ?? "January Singles",
            GivenTournamentStartDate = givenTournamentStartDate ?? new DateOnly(2027, 1, 9),
            GivenSquadId = givenSquadId,
            GivenSquadStartsAt = givenSquadStartsAt,
            PaidOn = paidOn,
            PaidTournamentId = paidTournamentId,
            PaidTournamentName = paidTournamentName,
            PaidSquadId = paidSquadId,
            PaidSquadStartsAt = paidSquadStartsAt,
            WaiveReason = waiveReason,
            Version = version ?? ValidVersion
        };

    public static IReadOnlyCollection<BowlerFineResponse> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);

        return [.. Enumerable.Range(1, count).Select(number => Create(
            id: faker.Random.String2(25, "0123456789ABCDEFGHJKMNPQRSTVWXYZ").Insert(0, "0"),
            bowlerId: faker.Random.String2(25, "0123456789ABCDEFGHJKMNPQRSTVWXYZ").Insert(0, "0"),
            name: $"Fine {number}",
            amount: faker.Random.Int(1, 20) * 5m,
            note: faker.Lorem.Sentence(),
            version: faker.Random.UInt(1, 1000)))];
    }
}
