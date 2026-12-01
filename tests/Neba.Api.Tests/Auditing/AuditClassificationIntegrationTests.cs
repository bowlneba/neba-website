using Audit.Core;
using Audit.EntityFramework;

using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

using Neba.Api.Auditing;
using Neba.Api.Database;
using Neba.Api.Database.Interceptors;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Sponsors.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Contact;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Sponsors;

using Shouldly;

namespace Neba.Api.Tests.Auditing;

// Audit.NET configuration is process-wide static state, so this runs in the same sequential
// collection as the other audit tests. The opt-in list and the enrichment action are the
// production ones.
[IntegrationTest]
[Component("Auditing")]
[Collection("AuditConfigurationSequential")]
public sealed class AuditClassificationIntegrationTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private const string ContactName = "Quentin Zephyr";
    private const string ContactNumber = "8605550199";
    private const string ContactEmail = "quentin.zephyr@example.com";
    private const string BusinessEmail = "office@example.com";

    private readonly PooledAuditSaveChangesInterceptor _auditInterceptor = new();

    private IAuditDataProvider _previousDataProvider = null!;
    private EventCreationPolicy _previousCreationPolicy;

    private List<string> _writes = null!;

    public async ValueTask InitializeAsync()
    {
        _previousDataProvider = Audit.Core.Configuration.DataProvider;
        _previousCreationPolicy = Audit.Core.Configuration.CreationPolicy;

        await fixture.ResetAsync();

        _writes = RecordWrites();
        Audit.Core.Configuration.ResetCustomActions();

        var enrichmentAction = new AuditEnrichmentAction(new HttpContextAccessor(), NullLogger<AuditEnrichmentAction>.Instance);
        Audit.Core.Configuration.AddCustomAction(ActionType.OnEventSaving, enrichmentAction.OnEventSaving);

        AuditingConfiguration.ConfigureAppDbContextAuditing();
    }

    public ValueTask DisposeAsync()
    {
        Audit.Core.Configuration.ResetCustomActions();
        Audit.Core.Configuration.DataProvider = _previousDataProvider;
        Audit.Core.Configuration.CreationPolicy = _previousCreationPolicy;

        return ValueTask.CompletedTask;
    }

    [Theory(DisplayName = "Bowler audit writes should never hold a raw date of birth")]
    [InlineData("Insert", TestDisplayName = "Insert")]
    [InlineData("Update", TestDisplayName = "Update")]
    [InlineData("Delete", TestDisplayName = "Delete")]
    public async Task SaveChanges_ShouldMaskDateOfBirth_WhenBowlerChanges(string action)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowler = BowlerFactory.Create(
            name: NameFactory.Create(firstName: "Ottoline"),
            dateOfBirth: new DateOnly(1971, 3, 14));
        await using var dbContext = fixture.CreateDbContext(_auditInterceptor);

        if (action == "Insert")
        {
            dbContext.Bowlers.Add(bowler);
        }
        else
        {
            await SeedAsync(bowler);
            var stored = await dbContext.Bowlers.SingleAsync(b => b.Id == bowler.Id, ct);

            if (action == "Update")
            {
                stored.DateOfBirth = new DateOnly(1982, 9, 27);
                stored.Name = NameFactory.Create(firstName: "Mabel");
            }
            else
            {
                dbContext.Bowlers.Remove(stored);
            }
        }

        // Act
        await dbContext.SaveChangesAsync(ct);

        // Assert
        _writes.ShouldNotBeEmpty();
        _writes.ShouldAllBe(json => !json.Contains("1971-03-14", StringComparison.Ordinal)
            && !json.Contains("1982-09-27", StringComparison.Ordinal));
        _writes.ShouldAllBe(json => json.Contains("date_of_birth", StringComparison.Ordinal));
        _writes.ShouldAllBe(json => json.Contains(action == "Update" ? "Mabel" : "Ottoline", StringComparison.Ordinal));
    }

    [Theory(DisplayName = "Sponsor audit writes should never hold a raw contact value")]
    [InlineData("Insert", TestDisplayName = "Insert")]
    [InlineData("Update", TestDisplayName = "Update")]
    [InlineData("Delete", TestDisplayName = "Delete")]
    public async Task SaveChanges_ShouldMaskSponsorContact_WhenSponsorChanges(string action)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var sponsor = CreateSponsor();
        await using var dbContext = fixture.CreateDbContext(_auditInterceptor);

        if (action == "Insert")
        {
            dbContext.Sponsors.Add(sponsor);
        }
        else
        {
            await SeedAsync(sponsor);
            var stored = await dbContext.Sponsors.SingleAsync(s => s.Id == sponsor.Id, ct);

            if (action == "Update")
            {
                dbContext.Entry(stored).Property(s => s.Priority).CurrentValue = 2;
                var contact = dbContext.Entry(stored).Reference(s => s.SponsorContact).TargetEntry!;
                contact.Property(c => c.Name).CurrentValue = "Rowena Quill";
            }
            else
            {
                dbContext.Sponsors.Remove(stored);
            }
        }

        // Act
        await dbContext.SaveChangesAsync(ct);

        // Assert
        _writes.ShouldNotBeEmpty();
        _writes.ShouldAllBe(json => HoldsNoRawContactValue(json));
        _writes.ShouldAllBe(json => json.Contains("contact_name", StringComparison.Ordinal));
        _writes.ShouldAllBe(json => json.Contains(BusinessEmail, StringComparison.Ordinal)
            && json.Contains(AddressFactory.ValidStreet, StringComparison.Ordinal));
    }

    [Fact(DisplayName = "A change to the sponsor contact alone should write one record")]
    public async Task SaveChanges_ShouldWriteOneRecord_WhenOnlyContactChanges()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var sponsor = CreateSponsor();
        await SeedAsync(sponsor);
        await using var dbContext = fixture.CreateDbContext(_auditInterceptor);
        var stored = await dbContext.Sponsors.SingleAsync(s => s.Id == sponsor.Id, ct);
        dbContext.Entry(stored).Reference(s => s.SponsorContact).TargetEntry!
            .Property(c => c.Name).CurrentValue = "Rowena Quill";

        // Act
        await dbContext.SaveChangesAsync(ct);

        // Assert
        // One event is written twice: on start and on end.
        _writes.Count.ShouldBe(2);
        _writes.ShouldAllBe(json => json.Contains("contact_name", StringComparison.Ordinal)
            && !json.Contains(ContactName, StringComparison.Ordinal)
            && !json.Contains("Rowena Quill", StringComparison.Ordinal));
    }

    [Fact(DisplayName = "A change to a complex property alone should list the changed column")]
    public async Task SaveChanges_ShouldListColumn_WhenOnlyComplexPropertyChanges()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var sponsor = CreateSponsor();
        await SeedAsync(sponsor);
        await using var dbContext = fixture.CreateDbContext(_auditInterceptor);
        var stored = await dbContext.Sponsors.SingleAsync(s => s.Id == sponsor.Id, ct);
        dbContext.Entry(stored).ComplexProperty(s => s.BusinessAddress).Property(a => a.Street).CurrentValue = "9 Elm St";

        // Act
        await dbContext.SaveChangesAsync(ct);

        // Assert
        _writes.ShouldNotBeEmpty();
        var change = AuditEvent.FromJson<AuditEventEntityFramework>(_writes[^1])
            .EntityFrameworkEvent.Entries.ShouldHaveSingleItem()
            .Changes.Single(c => c.ColumnName == "business_street");
        change.OriginalValue.ToString().ShouldBe(AddressFactory.ValidStreet);
        change.NewValue.ToString().ShouldBe("9 Elm St");
    }

    [Fact(DisplayName = "A failed save should record the error code and constraint without message text")]
    public async Task SaveChanges_ShouldSummarizeFailure_WhenSaveFails()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedAsync(CreateSponsor());
        await using var dbContext = fixture.CreateDbContext(_auditInterceptor);
        dbContext.Sponsors.Add(CreateSponsor());

        // Act
        var act = () => dbContext.SaveChangesAsync(ct);

        // Assert
        await act.ShouldThrowAsync<DbUpdateException>();
        _writes.ShouldNotBeEmpty();
        _writes[^1].ShouldContain("SqlState=23505");
        _writes[^1].ShouldContain("Constraint=");
        _writes.ShouldAllBe(json => !json.Contains("duplicate key", StringComparison.OrdinalIgnoreCase)
            && HoldsNoRawContactValue(json));
    }

    private static Sponsor CreateSponsor()
        => SponsorFactory.Create(
            businessAddress: AddressFactory.CreateUsAddress(coordinates: AddressFactory.ValidCoordinates),
            businessEmail: EmailAddressFactory.Create(BusinessEmail),
            sponsorContact: ContactInfoFactory.Create(
                name: ContactName,
                phone: PhoneNumberFactory.Create(number: ContactNumber),
                email: EmailAddressFactory.Create(ContactEmail)));

    private static bool HoldsNoRawContactValue(string json)
        => !json.Contains(ContactName, StringComparison.Ordinal)
            && !json.Contains("Rowena Quill", StringComparison.Ordinal)
            && !json.Contains(ContactNumber, StringComparison.Ordinal)
            && !json.Contains(ContactEmail, StringComparison.OrdinalIgnoreCase);

    // A context without the audit interceptor, so seeding writes no records.
    private async Task SeedAsync<T>(T entity)
        where T : class
    {
        await using var context = fixture.CreateDbContext();
        context.Add(entity);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    private static List<string> RecordWrites()
    {
        var writes = new List<string>();

        Audit.Core.Configuration.Setup()
            .UseDynamicProvider(provider => provider
                .OnInsert(auditEvent =>
                {
                    writes.Add(auditEvent.ToJson());

                    return Ulid.NewUlid();
                })
                .OnReplace((_, auditEvent) => writes.Add(auditEvent.ToJson())))
            .WithCreationPolicy(EventCreationPolicy.InsertOnStartReplaceOnEnd);

        return writes;
    }
}