using Audit.Core;
using Audit.EntityFramework;

using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;

using Neba.Api.Auditing;
using Neba.Api.Database.Interceptors;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Tests.Features.TaxReporting;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Auditing;

// Audit.NET configuration is process-wide static state, so this runs in the same sequential
// collection as the other audit tests.
[IntegrationTest]
[Component("TaxReporting")]
[Collection("AuditConfigurationSequential")]
public sealed class TaxFilingAuditTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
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

    [Fact(DisplayName = "Audit writes for a return and its filing should never hold a personal value")]
    public async Task SaveChanges_ShouldMaskPersonalColumns_WhenReturnIsAdded()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowlers = await TaxFilingSeed.OneBowlerAsync(fixture, ct);
        var prepare = TaxFilingFactory.Create(actor: FilingActorFactory.Create(name: "quentin.zephyr@example.com"),
            totalAmount: 4_821.37m);
        var draft = TaxReturnDraftInputFactory.Create(
            name: RecipientNameFactory.Create("Ottoline", "Quillfeather"),
            email: "ottoline@example.com",
            amounts: ReturnAmountsFactory.Create(4_821.37m),
            ssnHash: BowlerTaxProfileFactory.OtherSsnHash);
        var row = TaxReturnFactory.Create(
            prepare, bowlers[0].Id, draft, DeliveryMethod.PostalOnly, addressOverrideReason: "Confirmed by phone");
        await using var dbContext = fixture.CreateDbContext(_auditInterceptor);
        dbContext.TaxFilings.Add(prepare);
        dbContext.TaxReturns.Add(row);

        // Act
        await dbContext.SaveChangesAsync(ct);

        // Assert
        string[] personal =
        [
            "Ottoline", "Quillfeather", draft.Address.Street, draft.Address.PostalCode, "quentin.zephyr",
            "4821.37", draft.SsnHash, "Confirmed by phone"
        ];
        _writes.ShouldNotBeEmpty();
        _writes.ShouldAllBe(json => !personal.Any(value => json.Contains(value, StringComparison.OrdinalIgnoreCase)));
        _writes.ShouldAllBe(json => json.Contains("recipient_first_name", StringComparison.Ordinal)
            && json.Contains("requested_by_name", StringComparison.Ordinal));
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