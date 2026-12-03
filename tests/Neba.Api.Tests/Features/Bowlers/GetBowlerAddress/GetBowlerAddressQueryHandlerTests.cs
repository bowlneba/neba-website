using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;

using Neba.Api.Database;
using Neba.Api.Features.Bowlers;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Bowlers.GetBowlerAddress;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Contact;
using Neba.TestFactory.Infrastructure;

namespace Neba.Api.Tests.Features.Bowlers.GetBowlerAddress;

[IntegrationTest]
[Component("Bowlers")]
[Collection<AppDbContextFixture>]
public sealed class GetBowlerAddressQueryHandlerTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private readonly AppDbContext _dbContext = fixture.CreateDbContext();

    public async ValueTask InitializeAsync()
        => await fixture.ResetAsync();

    public async ValueTask DisposeAsync()
    {
        await fixture.ResetAsync();
        await _dbContext.DisposeAsync();
    }

    private GetBowlerAddressQueryHandler CreateHandler(bool writeBackEnabled = true)
    {
        var writeBack = new Mock<ISoftwareAddressWriteBack>(MockBehavior.Strict);
        writeBack.SetupGet(w => w.IsEnabled).Returns(writeBackEnabled);

        return new GetBowlerAddressQueryHandler(_dbContext, writeBack.Object, new FakeTimeProvider(BowlerAddressSeed.Now));
    }

    private async Task SeedAsync(Bowler bowler)
    {
        _dbContext.Bowlers.Add(bowler);
        await _dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    [Fact(DisplayName = "The address should come back with the name, coordinates and row version")]
    public async Task HandleAsync_ShouldReturnAddress()
    {
        // Arrange
        var bowler = BowlerFactory.Create(
            legacyId: BowlerFactory.ValidSoftwareLegacyId,
            usbcId: "4821-09317",
            address: AddressFactory.CreateUsAddress(unit: AddressFactory.ValidUnit, coordinates: AddressFactory.ValidCoordinates));
        await SeedAsync(bowler);
        var ct = TestContext.Current.CancellationToken;
        var version = (await _dbContext.Bowlers.AsNoTracking().SingleAsync(ct)).Version;

        // Act
        var result = await CreateHandler().HandleAsync(new GetBowlerAddressQuery { BowlerId = bowler.Id }, ct);

        // Assert
        var dto = result.Value;
        dto.Id.ShouldBe(bowler.Id);
        dto.Name.ShouldBe(bowler.Name);
        dto.UsbcId.ShouldBe("4821-09317");
        var address = dto.Address.ShouldNotBeNull();
        address.Street.ShouldBe(AddressFactory.ValidStreet);
        address.Unit.ShouldBe(AddressFactory.ValidUnit);
        address.City.ShouldBe(AddressFactory.ValidCity);
        address.Region.ShouldBe(AddressFactory.ValidUsState.Value);
        address.Country.ShouldBe("US");
        address.PostalCode.ShouldBe(AddressFactory.ValidZipCode);
        address.Latitude.ShouldBe(AddressFactory.ValidCoordinates.Latitude);
        address.Longitude.ShouldBe(AddressFactory.ValidCoordinates.Longitude);
        dto.CannotBeVerified.ShouldBeFalse();
        dto.IsInSoftware.ShouldBeTrue();
        dto.SoftwareSendStatus.ShouldBeNull();
        dto.IsNotSent.ShouldBeFalse();
        dto.CanRetrySend.ShouldBeFalse();
        version.ShouldNotBe(0u);
        dto.Version.ShouldBe(version);
    }

    [Theory(DisplayName = "The send flags should follow the status and whether write-back is on")]
    [InlineData("Failed", 0, true, true, true, TestDisplayName = "Failed")]
    [InlineData("Failed", 0, false, true, false, TestDisplayName = "Failed with write-back off")]
    [InlineData("TooLong", 0, true, true, false, TestDisplayName = "Too long")]
    [InlineData("ChangedInSoftware", 0, true, true, false, TestDisplayName = "Changed in the software")]
    [InlineData("Pending", 1, true, false, false, TestDisplayName = "Just queued")]
    [InlineData("Pending", 3601, true, true, true, TestDisplayName = "Stale pending")]
    public async Task HandleAsync_ShouldSetSendFlags(string status, int ageInSeconds, bool writeBackEnabled, bool notSent, bool canRetry)
    {
        // Arrange
        var bowler = BowlerFactory.Create(
            softwareAddressStatus: SoftwareAddressStatus.FromName(status),
            softwareAddressStatusAt: BowlerAddressSeed.Now.AddSeconds(-ageInSeconds));
        await SeedAsync(bowler);

        // Act
        var result = await CreateHandler(writeBackEnabled)
            .HandleAsync(new GetBowlerAddressQuery { BowlerId = bowler.Id }, TestContext.Current.CancellationToken);

        // Assert
        result.Value.SoftwareSendStatus.ShouldBe(status);
        result.Value.IsNotSent.ShouldBe(notSent);
        result.Value.CanRetrySend.ShouldBe(canRetry);
    }

    [Fact(DisplayName = "A bowler without an address or a software record should still be returned")]
    public async Task HandleAsync_ShouldReturnBowler_WhenThereIsNoAddress()
    {
        // Arrange
        var bowler = BowlerFactory.Create();
        await SeedAsync(bowler);

        // Act
        var result = await CreateHandler()
            .HandleAsync(new GetBowlerAddressQuery { BowlerId = bowler.Id }, TestContext.Current.CancellationToken);

        // Assert
        result.Value.Address.ShouldBeNull();
        result.Value.IsInSoftware.ShouldBeFalse();
    }

    [Theory(DisplayName = "A deceased or unknown bowler should be not found")]
    [InlineData(true, TestDisplayName = "Deceased")]
    [InlineData(false, TestDisplayName = "Unknown")]
    public async Task HandleAsync_ShouldReturnNotFound(bool deceased)
    {
        // Arrange
        var bowler = BowlerFactory.Create(isDeceased: deceased);

        if (deceased)
        {
            await SeedAsync(bowler);
        }

        // Act
        var result = await CreateHandler()
            .HandleAsync(new GetBowlerAddressQuery { BowlerId = bowler.Id }, TestContext.Current.CancellationToken);

        // Assert
        result.FirstError.ShouldBe(BowlerErrors.NotFound(bowler.Id));
    }
}
