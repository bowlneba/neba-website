using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.Extensions.Logging.Abstractions;

using Neba.Api.Contacts.Domain;
using Neba.Api.Database;
using Neba.Api.Database.Interceptors;
using Neba.Api.Database.Options;
using Neba.Api.Features.Bowlers.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Infrastructure;

using Npgsql;

namespace Neba.Api.Tests.Database.Configurations;

[UnitTest]
[Component("Bowlers")]
public sealed class BowlerConfigurationTests
{
    private readonly IEntityType _bowlerType;
    private readonly IEntityType _nameType;

    public BowlerConfigurationTests()
    {
        var interceptor = new SlowQueryInterceptor(NullLogger<SlowQueryInterceptor>.Instance, new SlowQueryOptions());
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite("Data Source=:memory:")
            .AddInterceptors(interceptor)
            .Options;

        using var context = new AppDbContext(options);
        _bowlerType = context.Model.FindEntityType(typeof(Bowler))!;
        _nameType = _bowlerType.FindNavigation(nameof(Bowler.Name))!.TargetEntityType;
    }

    [Fact(DisplayName = "maps to bowlers table in app schema")]
    public void Configure_ShouldMapToBowlersTable()
    {
        // Act & Assert
        _bowlerType.GetTableName().ShouldBe("bowlers");
        _bowlerType.GetSchema().ShouldBe(AppDbContext.DefaultSchema);
    }

    [Fact(DisplayName = "domain_id is character(26), not nullable, value generated never")]
    public void Configure_ShouldConfigureDomainIdColumn()
    {
        // Act
        var property = _bowlerType.FindProperty(nameof(Bowler.Id))!;

        // Assert
        property.FindAnnotation(RelationalAnnotationNames.ColumnName)!.Value.ShouldBe("domain_id");
        property.GetMaxLength().ShouldBe(26);
        property.IsFixedLength().ShouldBe(true);
        property.ValueGenerated.ShouldBe(ValueGenerated.Never);
        property.IsNullable.ShouldBeFalse();
    }

    [Fact(DisplayName = "domain_id is an alternate key")]
    public void Configure_ShouldConfigureDomainIdAsAlternateKey()
    {
        // Act
        var alternateKey = _bowlerType.GetKeys()
            .Where(k => !k.IsPrimaryKey())
            .FirstOrDefault(k => k.Properties.Any(p => p.Name == nameof(Bowler.Id)));

        // Assert
        alternateKey.ShouldNotBeNull();
    }

    [Fact(DisplayName = "first_name is varchar(31), not nullable")]
    public void Configure_ShouldConfigureFirstNameColumn()
    {
        // Act
        var property = _nameType.FindProperty(nameof(Name.FirstName))!;

        // Assert
        property.FindAnnotation(RelationalAnnotationNames.ColumnName)!.Value.ShouldBe("first_name");
        property.GetMaxLength().ShouldBe(31);
        property.IsNullable.ShouldBeFalse();
    }

    [Fact(DisplayName = "middle_name is varchar(31), nullable")]
    public void Configure_ShouldConfigureMiddleNameColumn()
    {
        // Act
        var property = _nameType.FindProperty(nameof(Name.MiddleName))!;

        // Assert
        property.FindAnnotation(RelationalAnnotationNames.ColumnName)!.Value.ShouldBe("middle_name");
        property.GetMaxLength().ShouldBe(31);
        property.IsNullable.ShouldBeTrue();
    }

    [Fact(DisplayName = "last_name is varchar(63), not nullable")]
    public void Configure_ShouldConfigureLastNameColumn()
    {
        // Act
        var property = _nameType.FindProperty(nameof(Name.LastName))!;

        // Assert
        property.FindAnnotation(RelationalAnnotationNames.ColumnName)!.Value.ShouldBe("last_name");
        property.GetMaxLength().ShouldBe(63);
        property.IsNullable.ShouldBeFalse();
    }

    [Fact(DisplayName = "suffix is varchar(7), nullable")]
    public void Configure_ShouldConfigureSuffixColumn()
    {
        // Act
        var property = _nameType.FindProperty(nameof(Name.Suffix))!;

        // Assert
        property.FindAnnotation(RelationalAnnotationNames.ColumnName)!.Value.ShouldBe("suffix");
        property.GetMaxLength().ShouldBe(7);
        property.IsNullable.ShouldBeTrue();
    }

    [Fact(DisplayName = "nickname is varchar(31), nullable")]
    public void Configure_ShouldConfigureNicknameColumn()
    {
        // Act
        var property = _nameType.FindProperty(nameof(Name.Nickname))!;

        // Assert
        property.FindAnnotation(RelationalAnnotationNames.ColumnName)!.Value.ShouldBe("nickname");
        property.GetMaxLength().ShouldBe(31);
        property.IsNullable.ShouldBeTrue();
    }

    [Fact(DisplayName = "Name has composite index on last_name, first_name")]
    public void Configure_ShouldConfigureNameCompositeIndex()
    {
        // Act
        var index = _nameType.GetIndexes()
            .FirstOrDefault(i =>
                i.Properties.Any(p => p.Name == nameof(Name.LastName)) &&
                i.Properties.Any(p => p.Name == nameof(Name.FirstName)));

        // Assert
        index.ShouldNotBeNull();
    }

    [Fact(DisplayName = "website_id is never generated")]
    public void Configure_ShouldConfigureWebsiteIdValueGeneratedNever()
    {
        // Act
        var property = _bowlerType.FindProperty(nameof(Bowler.WebsiteId))!;

        // Assert
        property.ValueGenerated.ShouldBe(ValueGenerated.Never);
    }

    [Fact(DisplayName = "website_id has a unique index with nulls distinct")]
    public void Configure_ShouldConfigureWebsiteIdUniqueIndex()
    {
        // Act
        var index = _bowlerType.GetIndexes()
            .FirstOrDefault(i => i.Properties.Any(p => p.Name == nameof(Bowler.WebsiteId)));

        // Assert
        index.ShouldNotBeNull();
        index.IsUnique.ShouldBeTrue();
        index.FindAnnotation("Npgsql:NullsDistinct")?.Value.ShouldBe(true);
    }

    [Fact(DisplayName = "legacy_id is never generated")]
    public void Configure_ShouldConfigureLegacyIdValueGeneratedNever()
    {
        // Act
        var property = _bowlerType.FindProperty(nameof(Bowler.LegacyId))!;

        // Assert
        property.ValueGenerated.ShouldBe(ValueGenerated.Never);
    }

    [Fact(DisplayName = "legacy_id has a unique index with nulls distinct")]
    public void Configure_ShouldConfigureLegacyIdUniqueIndex()
    {
        // Act
        var index = _bowlerType.GetIndexes()
            .FirstOrDefault(i => i.Properties.Any(p => p.Name == nameof(Bowler.LegacyId)));

        // Assert
        index.ShouldNotBeNull();
        index.IsUnique.ShouldBeTrue();
        index.FindAnnotation("Npgsql:NullsDistinct")?.Value.ShouldBe(true);
    }

    [Fact(DisplayName = "usbc_id has a unique index that ignores null and blank values")]
    public void Configure_ShouldConfigureUsbcIdUniqueFilteredIndex()
    {
        // Act
        var index = _bowlerType.GetIndexes()
            .FirstOrDefault(i => i.Properties.Any(p => p.Name == nameof(Bowler.UsbcId)));

        // Assert
        index.ShouldNotBeNull();
        index.IsUnique.ShouldBeTrue();
        index.GetFilter().ShouldBe("usbc_id IS NOT NULL AND usbc_id <> ''");
    }

    [Fact(DisplayName = "Address is an optional complex property with the eight address columns")]
    public void Configure_ShouldConfigureAddressAsOptionalComplexProperty()
    {
        // Arrange

        // Act
        var address = _bowlerType.FindComplexProperty(nameof(Bowler.Address))!;
        var columns = address.ComplexType.GetProperties()
            .Select(p => p.GetColumnName())
            .Concat(address.ComplexType.FindComplexProperty(nameof(Address.Coordinates))!.ComplexType.GetProperties()
                .Select(p => p.GetColumnName()))
            .Order()
            .ToList();

        // Assert
        address.IsNullable.ShouldBeTrue();
        columns.ShouldBe(["city", "country", "latitude", "longitude", "postal_code", "region", "street", "unit"]);
    }

    [Fact(DisplayName = "email_address is optional")]
    public void Configure_ShouldConfigureEmailAddressAsOptional()
    {
        // Arrange

        // Act
        var email = _bowlerType.FindComplexProperty(nameof(Bowler.EmailAddress))!;

        // Assert
        email.IsNullable.ShouldBeTrue();
        email.ComplexType.FindProperty(nameof(EmailAddress.Value))!.GetColumnName().ShouldBe("email_address");
    }

    [Fact(DisplayName = "is_deceased is a required boolean that defaults to false")]
    public void Configure_ShouldConfigureIsDeceasedColumn()
    {
        // Arrange

        // Act
        var property = _bowlerType.FindProperty(nameof(Bowler.IsDeceased))!;

        // Assert
        property.ClrType.ShouldBe(typeof(bool));
        property.IsNullable.ShouldBeFalse();
        property.GetDefaultValue().ShouldBe(false);
    }

    [Fact(DisplayName = "legacy_address_text is varchar(150), nullable")]
    public void Configure_ShouldConfigureLegacyAddressTextColumn()
    {
        // Arrange

        // Act
        var property = _bowlerType.FindProperty(nameof(Bowler.LegacyAddressText))!;

        // Assert
        property.GetMaxLength().ShouldBe(150);
        property.IsNullable.ShouldBeTrue();
    }
}

[IntegrationTest]
[Component("Bowlers")]
[Collection<AppDbContextFixture>]
public sealed class BowlerAddressStatePersistenceTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    public async ValueTask InitializeAsync()
        => await fixture.ResetAsync();

    public ValueTask DisposeAsync()
        => ValueTask.CompletedTask;

    private async Task<Bowler> SaveAndReloadAsync(Bowler bowler)
    {
        await using (var setup = fixture.CreateDbContext())
        {
            setup.Bowlers.Add(bowler);
            await setup.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        await using var context = fixture.CreateDbContext();
        return await context.Bowlers.AsNoTracking().SingleAsync(b => b.Id == bowler.Id, TestContext.Current.CancellationToken);
    }

    [Theory(DisplayName = "A bowler with a send status should read back the status, time and replaced text")]
    [InlineData("Pending", TestDisplayName = "Pending")]
    [InlineData("Failed", TestDisplayName = "Failed")]
    [InlineData("TooLong", TestDisplayName = "TooLong")]
    [InlineData("ChangedInSoftware", TestDisplayName = "ChangedInSoftware")]
    public async Task Bowler_ShouldRoundTripSendState(string statusName)
    {
        // Arrange
        var status = SoftwareAddressStatus.FromName(statusName);
        var bowler = BowlerFactory.Create(softwareAddressStatus: status, softwarePreviousAddressText: "OLD TEXT");

        // Act
        var loaded = await SaveAndReloadAsync(bowler);

        // Assert
        loaded.SoftwareAddressStatus.ShouldBe(status);
        loaded.SoftwareAddressStatusAt.ShouldBe(BowlerFactory.ValidSoftwareAddressStatusAt);
        loaded.SoftwarePreviousAddressText.ShouldBe("OLD TEXT");
        loaded.AddressCannotBeVerified.ShouldBeFalse();
        loaded.Version.ShouldNotBe(0u);
    }

    [Fact(DisplayName = "A bowler with nothing outstanding should read back null send state")]
    public async Task Bowler_ShouldRoundTripNoSendState()
    {
        // Arrange
        var bowler = BowlerFactory.Create();

        // Act
        var loaded = await SaveAndReloadAsync(bowler);

        // Assert
        loaded.SoftwareAddressStatus.ShouldBeNull();
        loaded.SoftwareAddressStatusAt.ShouldBeNull();
        loaded.SoftwarePreviousAddressText.ShouldBeNull();
    }

    [Fact(DisplayName = "A bowler marked as one that cannot be verified should read back the mark")]
    public async Task Bowler_ShouldRoundTripCannotBeVerifiedMark()
    {
        // Arrange
        var bowler = BowlerFactory.Create(addressCannotBeVerified: true);

        // Act
        var loaded = await SaveAndReloadAsync(bowler);

        // Assert
        loaded.AddressCannotBeVerified.ShouldBeTrue();
    }

    [Theory(DisplayName = "The database should refuse a send status and time that are not set together")]
    [InlineData("software_address_status = 1", TestDisplayName = "Status without a time")]
    [InlineData("software_address_status_at_utc = now()", TestDisplayName = "Time without a status")]
    public async Task Bowler_ShouldBeRefused_WhenSendStatusPairIsHalfSet(string assignment)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowler = BowlerFactory.Create();
        await SaveAndReloadAsync(bowler);
        await using var context = fixture.CreateDbContext();
        var sql = $"UPDATE app.bowlers SET {assignment}";

        // Act
        var exception = await Should.ThrowAsync<PostgresException>(() => context.Database.ExecuteSqlRawAsync(sql, ct));

        // Assert
        exception.ConstraintName.ShouldBe("ck_bowlers_software_address_status_time");
    }

    [Fact(DisplayName = "A change to the name alone should save with the table shared with the bowler")]
    public async Task Bowler_ShouldSave_WhenOnlyNameChanges()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowler = BowlerFactory.Create();
        await SaveAndReloadAsync(bowler);
        await using var context = fixture.CreateDbContext();
        var loaded = await context.Bowlers.SingleAsync(b => b.Id == bowler.Id, ct);
        var before = loaded.Version;
        loaded.Name = NameFactory.Create(lastName: "Changed");

        // Act
        await context.SaveChangesAsync(ct);

        // Assert
        await using var reader = fixture.CreateDbContext();
        var saved = await reader.Bowlers.AsNoTracking().SingleAsync(b => b.Id == bowler.Id, ct);
        saved.Name.LastName.ShouldBe("Changed");
        saved.Version.ShouldNotBe(before);
    }
}
