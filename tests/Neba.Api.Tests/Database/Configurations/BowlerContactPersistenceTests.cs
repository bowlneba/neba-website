using Microsoft.EntityFrameworkCore;

using Neba.Api.Contacts.Domain;
using Neba.Api.Features.Bowlers.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Contact;
using Neba.TestFactory.Infrastructure;

namespace Neba.Api.Tests.Database.Configurations;

[IntegrationTest]
[Component("Bowlers")]
[Collection<AppDbContextFixture>]
public sealed class BowlerContactPersistenceTests(AppDbContextFixture fixture)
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

    [Fact(DisplayName = "A bowler with address, email and saved text should read back the same")]
    public async Task Bowler_ShouldRoundTripAddressEmailAndText()
    {
        // Arrange
        var address = AddressFactory.CreateUsAddress(coordinates: AddressFactory.ValidCoordinates);
        var bowler = BowlerFactory.Create(
            address: address, emailAddress: EmailAddressFactory.Create(), legacyAddressText: "SAVED TEXT");

        // Act
        var loaded = await SaveAndReloadAsync(bowler);

        // Assert
        loaded.Address.ShouldBe(address);
        loaded.EmailAddress.ShouldBe(EmailAddressFactory.Create());
        loaded.LegacyAddressText.ShouldBe("SAVED TEXT");
        loaded.IsDeceased.ShouldBeFalse();
    }

    [Fact(DisplayName = "A region-only address should read back with empty street, city and postal code")]
    public async Task Bowler_ShouldRoundTripRegionOnlyAddress()
    {
        // Arrange
        var address = Address.CreateRegionOnly(UsState.Connecticut);
        var bowler = BowlerFactory.Create(address: address);

        // Act
        var loaded = await SaveAndReloadAsync(bowler);

        // Assert
        loaded.Address.ShouldNotBeNull();
        loaded.Address.Region.ShouldBe(UsState.Connecticut.Value);
        loaded.Address.Street.ShouldBeEmpty();
        loaded.Address.City.ShouldBeEmpty();
        loaded.Address.PostalCode.ShouldBeEmpty();
        loaded.Address.Coordinates.ShouldBeNull();
    }

    [Fact(DisplayName = "A bowler with no address or email should read back null for both")]
    public async Task Bowler_ShouldRoundTripMissingAddressAndEmail()
    {
        // Arrange
        var bowler = BowlerFactory.Create();

        // Act
        var loaded = await SaveAndReloadAsync(bowler);

        // Assert
        loaded.Address.ShouldBeNull();
        loaded.EmailAddress.ShouldBeNull();
    }

    [Fact(DisplayName = "A deceased bowler should read back IsDeceased")]
    public async Task Bowler_ShouldRoundTripIsDeceased()
    {
        // Arrange
        var bowler = BowlerFactory.Create(isDeceased: true);

        // Act
        var loaded = await SaveAndReloadAsync(bowler);

        // Assert
        loaded.IsDeceased.ShouldBeTrue();
    }
}
