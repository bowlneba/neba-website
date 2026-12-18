using EntityFramework.Exceptions.Common;

using Microsoft.EntityFrameworkCore;

using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Tests.Features.TaxReporting;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.TaxReporting;

using Npgsql;

namespace Neba.Api.Tests.Database.Configurations;

[IntegrationTest]
[Component("TaxReporting")]
public sealed class TaxReturnConfigurationTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    public async ValueTask InitializeAsync() => await fixture.ResetAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact(DisplayName = "Every column of a return should read back")]
    public async Task Save_ShouldRoundTrip()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowlers = await TaxFilingSeed.OneBowlerAsync(fixture, ct);
        var prepare = TaxFilingFactory.CreateCompleted();
        var file = TaxFilingFactory.Create(kind: TaxFilingKind.File);
        var mail = TaxFilingFactory.Create(kind: TaxFilingKind.Mail);
        var row = TaxReturnFactory.CreateFiled(
            file, prepare, bowlers[0].Id,
            TaxReturnDraftInputFactory.Create(amounts: ReturnAmountsFactory.Create(2_000.25m, 500.50m)),
            DeliveryMethod.OnlineAccess);
        row.RecordOnlineAccess(OnlineAccessStatus.EmailSent, ConsentStatus.NotYetConsented, TaxFilingSeed.Now);
        row.RequestMail(mail, TaxFilingSeed.Now);
        row.ConfirmMailOrdered(TaxFilingSeed.Now);
        row.RecordMailingStatus(MailingStatus.Initiated, TaxFilingSeed.Now);
        row.CheckEarnings(3_000m, TaxFilingSeed.Now);
        row.MarkCorrected(3_000m, FilingActorFactory.ValidId, TaxFilingSeed.Now);
        row.MarkAlerted(TaxReturnAlert.MailFailed, TaxFilingSeed.Now);
        row.RecordStatusCheck(TaxFilingSeed.Now);

        // Act
        await TaxFilingSeed.SaveAsync(fixture, [prepare, file, mail], [row], ct);
        var saved = (await TaxFilingSeed.ReturnsAsync(fixture, ct)).ShouldHaveSingleItem();

        // Assert
        saved.ShouldSatisfyAllConditions(
            () => saved.Id.ShouldBe(row.Id),
            () => saved.Form.ShouldBe(row.Form),
            () => saved.TaxYear.ShouldBe(row.TaxYear),
            () => saved.BowlerId.ShouldBe(row.BowlerId),
            () => saved.Status.ShouldBe(TaxReturnStatus.Filed),
            () => saved.RecipientName.ShouldBe(row.RecipientName),
            () => saved.RecipientAddress.ShouldBe(row.RecipientAddress),
            () => saved.RecipientEmail.ShouldBe(row.RecipientEmail),
            () => saved.Amounts.ShouldBe(row.Amounts),
            () => saved.SsnHash.ShouldBe(row.SsnHash),
            () => saved.PreparedFilingId.ShouldBe(prepare.Id),
            () => saved.FiledFilingId.ShouldBe(file.Id),
            () => saved.MailFilingId.ShouldBe(mail.Id),
            () => saved.SubmissionId.ShouldBe(row.SubmissionId),
            () => saved.RecordId.ShouldBe(row.RecordId),
            () => saved.DeliveryMethod.ShouldBe(DeliveryMethod.OnlineAccess),
            () => saved.OnlineAccessStatus.ShouldBe(OnlineAccessStatus.EmailSent),
            () => saved.ConsentStatus.ShouldBe(ConsentStatus.NotYetConsented),
            () => saved.MailingStatus.ShouldBe(MailingStatus.Initiated),
            () => saved.MailOrderedAtUtc.ShouldBe(TaxFilingSeed.Now),
            () => saved.CorrectedTotal.ShouldBe(3_000m),
            () => saved.CorrectedBy.ShouldBe(FilingActorFactory.ValidId),
            () => saved.MailFailedAlertedAtUtc.ShouldBe(TaxFilingSeed.Now),
            () => saved.StatusCheckedAtUtc.ShouldBe(TaxFilingSeed.Now),
            () => saved.Version.ShouldBeGreaterThan(0u));
    }

    [Fact(DisplayName = "A 1099-NEC return's form and pay should read back")]
    public async Task Save_ShouldRoundTripNecPay()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowlers = await TaxFilingSeed.OneBowlerAsync(fixture, ct);
        var prepare = TaxFilingFactory.Create(form: TaxForm.Nec1099);
        var row = TaxReturnFactory.CreatePrepared(
            prepare, bowlers[0].Id,
            TaxReturnDraftInputFactory.Create(amounts: ReturnAmountsFactory.Create(0m, pay: 2_500.50m)));

        // Act
        await TaxFilingSeed.SaveAsync(fixture, [prepare], [row], ct);
        var saved = (await TaxFilingSeed.ReturnsAsync(fixture, ct)).ShouldHaveSingleItem();

        // Assert
        saved.Form.ShouldBe(TaxForm.Nec1099);
        saved.Amounts.Pay.ShouldBe(2_500.50m);
        saved.Amounts.Total.ShouldBe(2_500.50m);
    }

    [Theory(DisplayName = "The database should refuse a row that cannot be true")]
    [InlineData("UPDATE financial.tax_returns SET total_amount = total_amount + 1", "ck_tax_returns_amounts", TestDisplayName = "Total is not the sum")]
    [InlineData("UPDATE financial.tax_returns SET record_id = NULL", "ck_tax_returns_vendor_ids", TestDisplayName = "Draft with no record id")]
    [InlineData("UPDATE financial.tax_returns SET status = 4", "ck_tax_returns_filed_by", TestDisplayName = "Sent with no filing")]
    public async Task CheckConstraints_ShouldRefuse(string sql, string constraint)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowlers = await TaxFilingSeed.OneBowlerAsync(fixture, ct);
        await TaxFilingSeed.DraftsAsync(fixture, bowlers, ct);
        await using var db = fixture.CreateDbContext();

        // Act
        var update = () => db.Database.ExecuteSqlRawAsync(sql, ct);

        // Assert
        (await update.ShouldThrowAsync<PostgresException>()).ConstraintName.ShouldBe(constraint);
    }

    [Theory(DisplayName = "A rejected or discarded return should free the bowler")]
    [InlineData(true, TestDisplayName = "Rejected")]
    [InlineData(false, TestDisplayName = "Discarded")]
    public async Task UniqueIndex_ShouldAllowAfterRejection(bool rejected)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowlers = await TaxFilingSeed.OneBowlerAsync(fixture, ct);
        var prepare = TaxFilingFactory.CreateCompleted();
        var draft = TaxReturnDraftInputFactory.Create();
        var file = TaxFilingFactory.Create(kind: TaxFilingKind.File);
        var discard = TaxFilingFactory.Create(kind: TaxFilingKind.Discard);
        TaxReturn first;

        if (rejected)
        {
            first = TaxReturnFactory.CreateFiled(file, prepare, bowlers[0].Id, draft);
            first.Reject("R00-000001", "TIN", TaxFilingSeed.Now);
        }
        else
        {
            first = TaxReturnFactory.CreatePrepared(prepare, bowlers[0].Id, draft, recordId: "record-first");
            first.Discard(discard, TaxFilingSeed.Now);
        }

        await TaxFilingSeed.SaveAsync(fixture, [prepare, file, discard], [first], ct);
        var again = TaxFilingFactory.CreateCompleted();

        // Act
        var save = () => TaxFilingSeed.SaveAsync(
            fixture, [again], [TaxReturnFactory.CreatePrepared(again, bowlers[0].Id, draft)], ct);

        // Assert
        await save.ShouldNotThrowAsync();
    }

    [Theory(DisplayName = "A bowler or filing with a return should not be deleted")]
    [InlineData("DELETE FROM app.bowlers", TestDisplayName = "Bowler")]
    [InlineData("DELETE FROM financial.tax_filings", TestDisplayName = "Filing")]
    public async Task Delete_ShouldRestrict(string sql)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowlers = await TaxFilingSeed.OneBowlerAsync(fixture, ct);
        await TaxFilingSeed.DraftsAsync(fixture, bowlers, ct);
        await using var db = fixture.CreateDbContext();

        // Act
        var delete = () => db.Database.ExecuteSqlRawAsync(sql, ct);

        // Assert
        await delete.ShouldThrowAsync<ReferenceConstraintException>();
    }
}