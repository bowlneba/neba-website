using Bogus;

using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Fines;
using Neba.Api.Features.Fines.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Bowlers;

namespace Neba.TestFactory.Fines;

internal static class BowlerFineDtoFactory
{
    public const string ValidId = "01JZ8K3M4N5P6Q7R8S9T0V1W2X";
    public const uint ValidVersion = 731;

    public static BowlerFineDto Create(
        BowlerFineId? id = null,
        BowlerId? bowlerId = null,
        Name? bowlerName = null,
        FineTemplateId? fineTemplateId = null,
        string? name = null,
        decimal? amount = null,
        string? note = null,
        FineStatus? status = null,
        TournamentId? givenTournamentId = null,
        string? givenTournamentName = null,
        DateOnly? givenTournamentStartDate = null,
        SquadId? givenSquadId = null,
        DateTimeOffset? givenSquadStartsAt = null,
        DateOnly? paidOn = null,
        TournamentId? paidTournamentId = null,
        string? paidTournamentName = null,
        SquadId? paidSquadId = null,
        DateTimeOffset? paidSquadStartsAt = null,
        string? waiveReason = null,
        uint? version = null)
        => new()
        {
            Id = id ?? new BowlerFineId(ValidId),
            BowlerId = bowlerId ?? new BowlerId(ValidId),
            BowlerName = bowlerName ?? NameFactory.Create(firstName: "Marcus", lastName: "Pell"),
            FineTemplateId = fineTemplateId ?? new FineTemplateId(ValidId),
            Name = name ?? FineTemplateFactory.ValidName,
            Amount = amount ?? FineTemplateFactory.ValidDefaultAmount,
            Note = note,
            Status = status ?? FineStatus.Unpaid,
            GivenTournamentId = givenTournamentId ?? new TournamentId(ValidId),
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

    public static IReadOnlyCollection<BowlerFineDto> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);

        return [.. Enumerable.Range(1, count).Select(number => Create(
            id: new BowlerFineId(faker.Random.String2(25, "0123456789ABCDEFGHJKMNPQRSTVWXYZ").Insert(0, "0")),
            bowlerId: new BowlerId(faker.Random.String2(25, "0123456789ABCDEFGHJKMNPQRSTVWXYZ").Insert(0, "0")),
            name: $"Fine {number}",
            amount: faker.Random.Int(1, 20) * 5m,
            note: faker.Lorem.Sentence(),
            version: faker.Random.UInt(1, 1000)))];
    }
}
