using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Features.TaxReporting;

[IntegrationTest]
[Component("TaxReporting")]
public sealed class TaxReturnQueriesTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private static readonly DateTimeOffset At = TaxFilingSeed.Now;
    private static readonly TaxFilingKey Key = TaxFilingSeed.Key;

    public async ValueTask InitializeAsync() => await fixture.ResetAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    private sealed record Seeded(
        TaxFiling Prepare, TaxFiling File, TaxFiling Discard, TaxFiling Again, IReadOnlyDictionary<string, TaxReturnId> Ids);

    // One row per state a query has to tell apart, each for its own bowler.
    private async Task<Seeded> SeedEveryStateAsync(CancellationToken ct)
    {
        string[] names =
        [
            "preparing", "prepared", "stamped", "filing", "filed", "email", "consented", "unclearMail", "accepted",
            "acceptedUnclear", "rejected", "replaced", "error", "discarded"
        ];
        var bowlers = await TaxFilingSeed.BowlersAsync(
            fixture,
            [.. names.Select((name, index) => ("Ann", $"Archer{index}", $"5234567{index:00}", 2_500m))],
            ct);
        var prepare = TaxFilingFactory.CreateCompleted(returnCount: names.Length);
        var file = TaxFilingFactory.Create(kind: TaxFilingKind.File);
        var discard = TaxFilingFactory.Create(kind: TaxFilingKind.Discard);
        var rows = new Dictionary<string, TaxReturn>();

        for (var index = 0; index < names.Length; index++)
        {
            var name = names[index];
            var delivery = name is "email" or "consented" or "unclearMail" or "acceptedUnclear"
                ? DeliveryMethod.OnlineAccess
                : DeliveryMethod.PostalOnly;
            var row = TaxReturnFactory.Create(
                prepare,
                bowlers[index].Id,
                TaxReturnDraftInputFactory.Create(ssnHash: $"{index:00}" + BowlerTaxProfileFactory.ValidSsnHash[2..]),
                delivery);

            if (name != "preparing")
            {
                Advance(row, name, file, discard);
            }

            rows[name] = row;
        }

        await TaxFilingSeed.SaveAsync(fixture, [prepare, file, discard], rows.Values, ct);

        var again = TaxFilingFactory.CreateCompleted();
        await TaxFilingSeed.SaveAsync(
            fixture,
            [again],
            [TaxReturnFactory.CreatePrepared(
                again,
                rows["replaced"].BowlerId,
                TaxReturnDraftInputFactory.Create(ssnHash: "99" + BowlerTaxProfileFactory.ValidSsnHash[2..]),
                recordId: "record-again")],
            ct);

        return new Seeded(prepare, file, discard, again, rows.ToDictionary(row => row.Key, row => row.Value.Id));
    }

    private static void Advance(TaxReturn row, string name, TaxFiling file, TaxFiling discard)
    {
        if (name == "error")
        {
            row.RefuseCreate("F00-000001", "TIN", At);

            return;
        }

        row.RecordCreated("submission-1", $"record-{name}", At);

        if (name == "prepared")
        {
            return;
        }

        if (name == "discarded")
        {
            row.Discard(discard, At);

            return;
        }

        row.StampForFiling(file);

        if (name == "stamped")
        {
            return;
        }

        row.MarkFiling(file.Id, At);

        if (name == "filing")
        {
            return;
        }

        row.MarkFiled(At);

        if (name == "consented")
        {
            row.RecordOnlineAccess(null, ConsentStatus.Consented, At);
        }

        if (name is "unclearMail" or "acceptedUnclear")
        {
            row.RequestMail(null, At);
        }

        if (name is "accepted" or "acceptedUnclear")
        {
            row.Accept(At);
            row.CheckEarnings(1m, At);
        }

        if (name is "rejected" or "replaced")
        {
            row.Reject("R00-000001", "TIN", At);
        }
    }

    private static string[] Named(Seeded seeded, IEnumerable<TaxReturn> rows)
    {
        var ids = rows.Select(row => row.Id).ToHashSet();

        return [.. seeded.Ids.Where(pair => ids.Contains(pair.Value)).Select(pair => pair.Key).Order()];
    }

    [Fact(DisplayName = "Each load should return only its statuses")]
    public async Task Loads_ShouldReturnOnlyTheirStatuses()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var seeded = await SeedEveryStateAsync(ct);
        await using var db = fixture.CreateDbContext();

        // Act
        var discardable = await db.ListDiscardableAsync(Key, ct);
        var drafts = await db.ListDraftsAsync(Key, ct);
        var toCreate = await db.ListToCreateAsync(seeded.Prepare.Id, ct);
        var toTransmit = await db.ListToTransmitAsync(seeded.File.Id, ct);
        var status = await db.ListNeedingStatusAsync(Key, ct);
        var awaitingConsent = await db.ListAwaitingConsentAsync(Key, ct);
        var needingMail = await db.ListNeedingMailAsync(Key, Key.TaxYear, ct);
        var sent = await db.ListSentAsync(Key, ct);
        var owed = await db.ListOwedAlertsAsync(ct);
        var consentKeys = await db.ListAwaitingConsentKeysAsync(ct);
        var mailKeys = await db.ListNeedingMailKeysAsync(Key.TaxYear, ct);
        var sentKeys = await db.ListSentKeysAsync(ct);
        var hasOwed = await db.HasOwedAlertsAsync(ct);

        // Assert
        Named(seeded, discardable).ShouldBe(["error", "prepared", "stamped"]);
        Named(seeded, drafts).ShouldBe(["prepared", "stamped"]);
        Named(seeded, toCreate).ShouldBe(["preparing"]);
        Named(seeded, toTransmit).ShouldBe(["stamped"]);
        Named(seeded, status).ShouldBe(["acceptedUnclear", "consented", "email", "filed", "filing", "preparing", "unclearMail"]);
        Named(seeded, awaitingConsent).ShouldBe(["acceptedUnclear", "email", "unclearMail"]);
        Named(seeded, needingMail).ShouldBe(["email"]);
        Named(seeded, sent).ShouldBe(["accepted", "acceptedUnclear", "consented", "email", "filed", "unclearMail"]);
        Named(seeded, owed).ShouldBe(["rejected", "replaced"]);
        consentKeys.ShouldBe([Key]);
        mailKeys.ShouldBe([Key]);
        sentKeys.ShouldBe([Key]);
        hasOwed.ShouldBeTrue();
    }

    [Fact(DisplayName = "A rejection should stop counting once the bowler has a newer return")]
    public async Task CountNeedingAttentionAsync_ShouldDropReplacedRejection()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedEveryStateAsync(ct);
        await using var db = fixture.CreateDbContext();

        // Act
        var counts = await db.CountNeedingAttentionAsync(Key, ct);

        // Assert
        counts.ShouldBe(new TaxReturnCounts(Rejected: 1, Error: 1, Changed: 2));
    }

    [Fact(DisplayName = "Lookups by id, filing and key should find what was saved")]
    public async Task Lookups_ShouldFindWhatWasSaved()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var seeded = await SeedEveryStateAsync(ct);
        await using var db = fixture.CreateDbContext();

        // Act
        var found = await db.FindTaxReturnAsync(seeded.Ids["filed"], ct);
        var byDiscard = await db.ListByFilingAsync(seeded.Discard.Id, ct);
        var keys = await db.ListStatusKeysAsync(ct);
        var hasWork = await db.HasStatusWorkAsync(ct);
        var recordIds = await db.ReadKnownRecordIdsAsync(Key, ct);
        var filing = await db.FindTaxFilingAsync(seeded.File.Id, ct);
        var unfinished = await db.FindUnfinishedFilingAsync(Key, ct);
        var latest = await db.FindLatestFilingAsync(Key, ct);
        var toSettle = await db.ListFilingsToSettleAsync(ct);
        var unsettled = await db.HasUnsettledFilingAsync(ct);
        var unfinishedIds = await db.ListUnfinishedFilingIdsAsync(Key, ct);

        // Assert
        found.ShouldNotBeNull().Status.ShouldBe(TaxReturnStatus.Filed);
        Named(seeded, byDiscard).ShouldBe(["discarded"]);
        keys.ShouldBe([Key]);
        hasWork.ShouldBeTrue();
        recordIds.ShouldContain("record-discarded");
        recordIds.ShouldContain("record-again");
        filing.ShouldNotBeNull().Kind.ShouldBe(TaxFilingKind.File);
        unfinished.ShouldNotBeNull().Id.ShouldBe(seeded.File.Id);
        latest.ShouldNotBeNull().Kind.ShouldBe(TaxFilingKind.Prepare);
        toSettle.Select(row => row.Id).ShouldBe(
            [seeded.Prepare.Id, seeded.File.Id, seeded.Discard.Id, seeded.Again.Id], ignoreOrder: true);
        unsettled.ShouldBeTrue();
        unfinishedIds.ShouldBe([seeded.File.Id, seeded.Discard.Id], ignoreOrder: true);
    }
}