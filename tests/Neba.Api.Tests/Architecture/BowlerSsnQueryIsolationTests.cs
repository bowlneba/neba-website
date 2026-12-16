using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

using Neba.Api.Features.Bowlers;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Bowlers.GetBowlerAddress;
using Neba.Api.Features.Bowlers.GetBowlerAddressCounts;
using Neba.Api.Features.Bowlers.GetBowlerTitles;
using Neba.Api.Features.Bowlers.ListBowlerAddresses;
using Neba.Api.Features.Bowlers.ResendBowlerAddress;
using Neba.Api.Features.Bowlers.SaveBowlerAddress;
using Neba.Api.Features.Bowlers.SearchBowlers;
using Neba.Api.Features.TaxReporting;
using Neba.Api.Geography;
using Neba.Api.Tests.Features.Bowlers;
using Neba.Api.Tests.Features.TaxReporting;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Contact;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Architecture;

[IntegrationTest]
[Component("Architecture")]
public sealed class BowlerSsnQueryIsolationTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private List<Bowler> _bowlers = [];

    public async ValueTask InitializeAsync()
    {
        await fixture.ResetAsync();
        await using var db = fixture.CreateDbContext();
        // A sent address that failed, so the resend path has something to do.
        var bowlers = Enumerable.Range(1, 3)
            .Select(i => BowlerFactory.Create(
                legacyId: 100_000 + i,
                address: AddressFactory.CreateUsAddress(coordinates: AddressFactory.ValidCoordinates),
                softwareAddressStatus: SoftwareAddressStatus.Failed,
                softwareAddressStatusAt: BowlerAddressSeed.Now - TimeSpan.FromHours(1)))
            .ToList();
        db.Set<Bowler>().AddRange(bowlers);
        db.Set<BowlerSsn>().AddRange(bowlers.Select((b, i) => BowlerSsnFactory.Create(b.Id, $"92345678{i}")));
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        _bowlers = bowlers;
    }

    public async ValueTask DisposeAsync() => await fixture.ResetAsync();

    [Fact(DisplayName = "No entity should navigate to BowlerSsn, and its foreign key should have no navigation at either end")]
    public void Model_ShouldHaveNoNavigationToBowlerSsn()
    {
        // Arrange
        using var db = fixture.CreateDbContext();
        var ssn = db.Model.FindEntityType(typeof(BowlerSsn)).ShouldNotBeNull();

        // Act
        var navigations = db.Model.GetEntityTypes()
            .SelectMany(e => e.GetNavigations().Cast<Microsoft.EntityFrameworkCore.Metadata.INavigationBase>().Concat(e.GetSkipNavigations()))
            .Where(n => n.TargetEntityType.ClrType == typeof(BowlerSsn))
            .Select(n => $"{n.DeclaringEntityType.ShortName()}.{n.Name}")
            .ToList();
        var foreignKey = ssn.GetForeignKeys().Single(f => f.PrincipalEntityType.ClrType == typeof(Bowler));

        // Assert
        navigations.ShouldBeEmpty();
        foreignKey.DependentToPrincipal.ShouldBeNull();
        foreignKey.PrincipalToDependent.ShouldBeNull();
        ssn.GetDeclaredQueryFilters().ShouldBeEmpty();
    }

    [Fact(DisplayName = "Searching bowlers should never name bowler_ssns in its SQL")]
    public async Task SearchBowlers_ShouldNotNameSsnTable()
    {
        // Arrange
        var capture = new SqlCaptureInterceptor();
        await using var db = fixture.CreateDbContext(capture);
        var handler = new SearchBowlersQueryHandler(db);

        // Act
        var results = await handler.HandleAsync(new SearchBowlersQuery { Name = NameFactory.ValidLastName }, TestContext.Current.CancellationToken);

        // Assert
        results.ShouldNotBeEmpty();
        ShouldNotNameSsnTable(capture);
    }

    [Fact(DisplayName = "Listing bowler addresses should never name bowler_ssns in its SQL")]
    public async Task ListBowlerAddresses_ShouldNotNameSsnTable()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var capture = new SqlCaptureInterceptor();
        await using var db = fixture.CreateDbContext(capture);
        var handler = new ListBowlerAddressesQueryHandler(db, Clock());

        // Act
        var result = await handler.HandleAsync(
            new ListBowlerAddressesQuery { Filter = BowlerAddressFilter.All, Page = 1, PageSize = 10 }, ct);

        // Assert
        result.Items.ShouldNotBeEmpty();
        ShouldNotNameSsnTable(capture);
    }

    [Fact(DisplayName = "Getting a bowler's address should never name bowler_ssns in its SQL")]
    public async Task GetBowlerAddress_ShouldNotNameSsnTable()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var capture = new SqlCaptureInterceptor();
        await using var db = fixture.CreateDbContext(capture);
        var writeBack = new Mock<ISoftwareAddressWriteBack>(MockBehavior.Strict);
        writeBack.Setup(w => w.IsEnabled).Returns(true);
        var handler = new GetBowlerAddressQueryHandler(db, writeBack.Object, Clock());

        // Act
        var result = await handler.HandleAsync(new GetBowlerAddressQuery { BowlerId = _bowlers[0].Id }, ct);

        // Assert
        result.IsError.ShouldBeFalse();
        ShouldNotNameSsnTable(capture);
    }

    [Fact(DisplayName = "Counting bowler addresses should never name bowler_ssns in its SQL")]
    public async Task GetBowlerAddressCounts_ShouldNotNameSsnTable()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var capture = new SqlCaptureInterceptor();
        await using var db = fixture.CreateDbContext(capture);
        var handler = new GetBowlerAddressCountsQueryHandler(db, Clock());

        // Act
        var result = await handler.HandleAsync(new GetBowlerAddressCountsQuery(), ct);

        // Assert
        result.All.ShouldBe(_bowlers.Count);
        ShouldNotNameSsnTable(capture);
    }

    [Fact(DisplayName = "Getting a bowler's titles should never name bowler_ssns in its SQL")]
    public async Task GetBowlerTitles_ShouldNotNameSsnTable()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var capture = new SqlCaptureInterceptor();
        await using var db = fixture.CreateDbContext(capture);
        var handler = new GetBowlerTitlesQueryHandler(db);

        // Act
        var result = await handler.HandleAsync(new GetBowlerTitlesQuery { BowlerId = _bowlers[0].Id }, ct);

        // Assert
        result.IsError.ShouldBeFalse();
        ShouldNotNameSsnTable(capture);
    }

    [Fact(DisplayName = "Saving a bowler's address should never name bowler_ssns in its SQL")]
    public async Task SaveBowlerAddress_ShouldNotNameSsnTable()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var capture = new SqlCaptureInterceptor();
        await using var db = fixture.CreateDbContext(capture);
        var writeBack = new Mock<ISoftwareAddressWriteBack>(MockBehavior.Strict);
        writeBack.Setup(w => w.IsEnabled).Returns(false);
        var protector = new AddressMatchProtector(
            new EphemeralDataProtectionProvider(), Clock(), NullLogger<AddressMatchProtector>.Instance);
        var token = protector.Protect(AddressFactory.CreateUsAddress(coordinates: AddressFactory.ValidCoordinates));
        var handler = new SaveBowlerAddressCommandHandler(
            db, protector, writeBack.Object, Clock(), NullLogger<SaveBowlerAddressCommandHandler>.Instance);

        // Act
        var result = await handler.HandleAsync(
            SaveBowlerAddressCommandFactory.Create(bowlerId: _bowlers[0].Id, version: _bowlers[0].Version, matchToken: token), ct);

        // Assert
        result.IsError.ShouldBeFalse();
        ShouldNotNameSsnTable(capture);
    }

    [Fact(DisplayName = "Resending a bowler's address should never name bowler_ssns in its SQL")]
    public async Task ResendBowlerAddress_ShouldNotNameSsnTable()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var capture = new SqlCaptureInterceptor();
        await using var db = fixture.CreateDbContext(capture);
        var writeBack = new Mock<ISoftwareAddressWriteBack>(MockBehavior.Strict);
        writeBack.Setup(w => w.IsEnabled).Returns(true);
        var handler = new ResendBowlerAddressCommandHandler(
            db, writeBack.Object, Clock(), NullLogger<ResendBowlerAddressCommandHandler>.Instance);

        // Act
        var result = await handler.HandleAsync(new ResendBowlerAddressCommand { BowlerId = _bowlers[0].Id }, ct);

        // Assert
        result.IsError.ShouldBeFalse();
        ShouldNotNameSsnTable(capture);
    }

    [Fact(DisplayName = "No TaxReporting reader query should name ssn_encrypted or ssn_hash in its SQL")]
    public async Task TaxReportingReader_ShouldNotNameSsnColumns()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var capture = new SqlCaptureInterceptor();
        await using var db = fixture.CreateDbContext(capture);
        var reader = new YearlyEarningsReader(db, new SsnOnFile(db));
        var threshold = TaxReportingThresholdFactory.Create(taxYear: 2026, amount: 2_000m);

        // Act
        await reader.ListAsync(2026, threshold, YearlyEarningsFilter.AtOrOverNoSsn, null, new PageQuery { Page = 1, PageSize = 10 }, ct);
        await reader.SummarizeAsync(2026, threshold, ct);

        // Assert
        capture.Commands.ShouldNotBeEmpty();
        capture.Commands.ShouldAllBe(sql => !sql.Contains("ssn_encrypted", StringComparison.OrdinalIgnoreCase)
            && !sql.Contains("ssn_hash", StringComparison.OrdinalIgnoreCase));
    }

    private static FakeTimeProvider Clock() => new(BowlerAddressSeed.Now);

    private static void ShouldNotNameSsnTable(SqlCaptureInterceptor capture)
    {
        capture.Commands.ShouldNotBeEmpty();
        capture.Commands.ShouldAllBe(sql => !sql.Contains("bowler_ssns", StringComparison.OrdinalIgnoreCase));
    }
}