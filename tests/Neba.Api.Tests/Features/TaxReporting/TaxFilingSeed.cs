using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;

using Moq;

using Neba.Api.Database;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Contact;
using Neba.TestFactory.Encryption;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.TaxReporting;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.TaxReporting;

internal sealed record SeededBowler(BowlerId Id, string Ssn);

internal static class TaxFilingSeed
{
    public const int Year = 2026;
    public static readonly DateTimeOffset Now = TaxFilingFactory.ValidAt;
    public static readonly TaxFilingKey Key = new(TaxForm.Misc1099, Year);

    public static FakeTimeProvider Clock() => new(Now);

    public static FilingLock Lock() => new(TinTestLocks.Granting().Object);

    public static Mock<IInformationReturnFiler> Filer()
    {
        var filer = new Mock<IInformationReturnFiler>(MockBehavior.Strict);
        filer.SetupGet(f => f.IsPayerConfigured).Returns(true);
        filer.SetupGet(f => f.FilesRealReturns).Returns(false);
        filer.Setup(f => f.FormatRecipient(It.IsAny<Name>()))
            .Returns((Name name) => RecipientNameFormat.Formatted(
                RecipientName.Create(name.FirstName, name.LastName, name.Suffix).Value));

        return filer;
    }

    public static ITaxFormAmountSource[] Sources(AppDbContext db)

    {
        var earnings = new YearlyEarningsReader(db, new SsnOnFile(db));

        return [new PrizeAmountSource(earnings), new PayAmountSource(db, new SsnOnFile(db), earnings)];
    }

    public static FormReadinessReader Readiness(AppDbContext db)
        => new(db, new TaxYearReadinessReader(db, Sources(db)));

    public static FilingCandidateReader Reader(AppDbContext db, IInformationReturnFiler filer)
        => new(db, TinTestServices.Profiles(db), Sources(db), filer);

    /// <summary>
    /// A ready year with one completed tournament, and one fileable bowler per prize: US address, email, SSN on file
    /// and a verified tax profile. Pass <paramref name="seal"/> to store real ciphertext.
    /// </summary>
    public static async Task<IReadOnlyList<SeededBowler>> BowlersAsync(
        AppDbContextFixture fixture,
        IReadOnlyList<(string First, string Last, string Ssn, decimal Prize)> people,
        CancellationToken ct,
        Func<string, Task<string>>? seal = null)
    {
        var season = TaxReportingSeed.WideSeason();
        var address = AddressFactory.CreateUsAddress(coordinates: AddressFactory.ValidCoordinates);
        var hasher = TestBowlerPii.CreateHasher();

        var bowlers = people.Select((person, index) => BowlerFactory.Create(
            name: NameFactory.Create(person.First, person.Last),
            address: address,
            emailAddress: EmailAddressFactory.Create($"bowler{index}@example.com"))).ToList();

        var tournament = TournamentFactory.Create(
            startDate: new DateOnly(Year, 6, 6),
            endDate: new DateOnly(Year, 6, 7),
            seasonId: season.Id,
            status: TournamentStatus.Completed,
            results: [.. bowlers.Select((bowler, index) => TournamentResultFactory.Create(
                bowlerId: bowler.Id, place: index + 1, prizeMoney: people[index].Prize))],
            resultsRecordedAt: new DateTimeOffset(Year, 6, 8, 0, 0, 0, TimeSpan.Zero));

        await using var db = fixture.CreateDbContext();
        db.Seasons.Add(season);
        db.Bowlers.AddRange(bowlers);
        db.Tournaments.Add(tournament);

        for (var index = 0; index < people.Count; index++)
        {
            var ssn = people[index].Ssn;
            var ciphertext = seal is null ? null : await seal(ssn);

            db.Set<BowlerSsn>().Add(BowlerSsnFactory.Create(bowlers[index].Id, ssn, ciphertext));
            db.BowlerTaxProfiles.Add(BowlerTaxProfileFactory.CreateWebsiteOwned(
                bowlers[index].Id,
                TinPairHash.Compute(hasher, bowlers[index].Name, TestBowlerPii.Hash(ssn)),
                Guid.NewGuid()));
        }

        await db.SaveChangesAsync(ct);

        return [.. bowlers.Select((bowler, index) => new SeededBowler(bowler.Id, people[index].Ssn))];
    }

    public static Task<IReadOnlyList<SeededBowler>> OneBowlerAsync(AppDbContextFixture fixture, CancellationToken ct)
        => BowlersAsync(fixture, [("Ann", "Archer", "523456781", 2_500m)], ct);

    /// <summary>Saves a finished Prepare filing and one draft per bowler, built from the same read File uses.</summary>
    public static async Task<IReadOnlyList<TaxReturnId>> DraftsAsync(
        AppDbContextFixture fixture, IReadOnlyList<SeededBowler> bowlers, CancellationToken ct, TaxForm? form = null)
    {
        await using var db = fixture.CreateDbContext();
        var rows = await Reader(db, Filer().Object)
            .ReadAsync(form ?? TaxForm.Misc1099, Year, [.. bowlers.Select(b => b.Id)], ct);
        var prepare = TaxFilingFactory.CreateCompleted(returnCount: bowlers.Count, form: form);
        prepare.MarkAlerted(Now);

        var drafts = rows.Select(row => TaxReturnFactory.CreatePrepared(
            prepare, row.Candidate.BowlerId, FilingCandidateRules.DraftInput(row.Candidate))).ToList();

        db.TaxFilings.Add(prepare);
        db.TaxReturns.AddRange(drafts);
        await db.SaveChangesAsync(ct);

        return [.. drafts.Select(d => d.Id)];
    }

    /// <summary>Saves the bowler's pay for the year, and the mark that pay is complete unless told not to.</summary>
    public static async Task PayAsync(
        AppDbContextFixture fixture, BowlerId bowlerId, decimal amount, CancellationToken ct, bool complete = true)
    {
        await using var db = fixture.CreateDbContext();
        db.TaxPayAmounts.Add(TaxPayAmountFactory.Create(bowlerId: bowlerId, taxYear: Year, amount: amount));

        if (complete)
        {
            db.TaxPayYears.Add(TaxPayYearFactory.Create(taxYear: Year));
        }

        await db.SaveChangesAsync(ct);
    }

    public static async Task SaveAsync(
        AppDbContextFixture fixture, IEnumerable<TaxFiling> filings, IEnumerable<TaxReturn> returns, CancellationToken ct)
    {
        await using var db = fixture.CreateDbContext();
        db.TaxFilings.AddRange(filings);
        await db.SaveChangesAsync(ct);
        db.TaxReturns.AddRange(returns);
        await db.SaveChangesAsync(ct);
    }

    public static async Task<List<TaxReturn>> ReturnsAsync(AppDbContextFixture fixture, CancellationToken ct)
    {
        await using var db = fixture.CreateDbContext();

        return await db.TaxReturns.AsNoTracking().ToListAsync(ct);
    }

    public static async Task<List<TaxFiling>> FilingsAsync(AppDbContextFixture fixture, CancellationToken ct)
    {
        await using var db = fixture.CreateDbContext();

        return await db.TaxFilings.AsNoTracking().ToListAsync(ct);
    }
}