using System.Diagnostics.CodeAnalysis;

using ErrorOr;

using Neba.Api.Contacts.Domain;
using Neba.Api.Database;
using Neba.Api.Features.BowlingCenters.Domain;
using Neba.Api.Features.BowlingCenters.GetBowlingCenterRecord;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.BowlingCenters;
using Neba.TestFactory.Contact;
using Neba.TestFactory.Infrastructure;

namespace Neba.Api.Tests.Features.BowlingCenters.GetBowlingCenterRecord;

[IntegrationTest]
[Component("BowlingCenters")]
[Collection<AppDbContextFixture>]
public sealed class GetBowlingCenterRecordQueryHandlerTests(AppDbContextFixture fixture)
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

    private async Task SeedAsync(params BowlingCenter[] centers)
    {
        await _dbContext.BowlingCenters.AddRangeAsync(centers, TestContext.Current.CancellationToken);
        await _dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    [Fact(DisplayName = "A closed center should come back with its address, phones, lanes and row version")]
    [SuppressMessage("Style", "IDE0028:Simplify collection initialization", Justification = "[] would make a fixed-size array that EF cannot fill; see BowlingCenter.PhoneNumbers.")]
    [SuppressMessage("Style", "IDE0305:Simplify collection initialization", Justification = "[] would make a fixed-size array that EF cannot fill; see BowlingCenter.PhoneNumbers.")]
    public async Task HandleAsync_ShouldReturnClosedCenter()
    {
        // Arrange
        var phone = PhoneNumberFactory.Create(type: PhoneNumberType.Work);
        var email = EmailAddressFactory.Create("info@example.com");
        var center = BowlingCenterFactory.Create(
            status: BowlingCenterStatus.Closed,
            phoneNumbers: new List<PhoneNumber> { phone },
            emailAddress: email,
            website: "https://example.com",
            lanes: LaneConfigurationFactory.Create(
                [LaneRangeFactory.Create(1, 12), LaneRangeFactory.Create(21, 32)]));
        await SeedAsync(center);

        // Act
        var result = await new GetBowlingCenterRecordQueryHandler(_dbContext).HandleAsync(
            GetBowlingCenterRecordQueryFactory.Create(), TestContext.Current.CancellationToken);

        // Assert
        result.IsError.ShouldBeFalse();
        var record = result.Value;
        record.CertificationNumber.ShouldBe(BowlingCenterFactory.ValidCertificationNumber);
        record.Name.ShouldBe(BowlingCenterFactory.ValidName);
        record.Status.ShouldBe(BowlingCenterStatus.Closed.Name);
        record.Address.Street.ShouldBe(center.Address.Street);
        record.Address.City.ShouldBe(center.Address.City);
        record.Address.Region.ShouldBe(center.Address.Region);
        record.Address.Country.ShouldBe(center.Address.Country.Value);
        record.Address.PostalCode.ShouldBe(center.Address.PostalCode);
        record.Address.Latitude.ShouldBe(AddressFactory.ValidCoordinates.Latitude);
        record.Address.Longitude.ShouldBe(AddressFactory.ValidCoordinates.Longitude);
        var number = record.PhoneNumbers.ShouldHaveSingleItem();
        number.PhoneNumberType.ShouldBe(PhoneNumberType.Work.Name);
        number.Number.ShouldBe(phone.ToCanonical());
        record.EmailAddress.ShouldBe("info@example.com");
        record.Website.ShouldBe("https://example.com");
        record.LaneRanges.Select(range => (range.StartLane, range.EndLane)).ShouldBe([(1, 12), (21, 32)]);
        record.Version.ShouldBe(center.Version);
        record.Version.ShouldNotBe(0u);
    }

    [Fact(DisplayName = "A center with a placeholder number should be found")]
    public async Task HandleAsync_ShouldFindPlaceholderNumber()
    {
        // Arrange
        var number = CertificationNumberFactory.CreatePlaceholder();
        await SeedAsync(BowlingCenterFactory.Create(certificationNumber: number));

        // Act
        var result = await new GetBowlingCenterRecordQueryHandler(_dbContext).HandleAsync(
            GetBowlingCenterRecordQueryFactory.Create(certificationNumber: number.Value), TestContext.Current.CancellationToken);

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.CertificationNumber.ShouldBe(number.Value);
    }

    [Fact(DisplayName = "An unknown number should be not found")]
    public async Task HandleAsync_ShouldReturnNotFound()
    {
        // Arrange
        await SeedAsync(BowlingCenterFactory.Create());

        // Act
        var result = await new GetBowlingCenterRecordQueryHandler(_dbContext).HandleAsync(
            GetBowlingCenterRecordQueryFactory.Create(certificationNumber: "99999"), TestContext.Current.CancellationToken);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Type.ShouldBe(ErrorType.NotFound);
        result.FirstError.Code.ShouldBe("BowlingCenter.NotFound");
    }
}
