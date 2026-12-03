using ErrorOr;

using FastEndpoints;

using Neba.Api.Contacts.Domain;
using Neba.Api.Features.BowlingCenters.Domain;
using Neba.Api.Features.BowlingCenters.GetBowlingCenterRecord;
using Neba.Api.Messaging;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.BowlingCenters;
using Neba.TestFactory.Contact;

namespace Neba.Api.Tests.Features.BowlingCenters.GetBowlingCenterRecord;

[UnitTest]
[Component("BowlingCenters")]
public sealed class GetBowlingCenterRecordEndpointTests
{
    private static Mock<IQueryHandler<GetBowlingCenterRecordQuery, ErrorOr<BowlingCenterRecordDto>>> Handler()
        => new(MockBehavior.Strict);

    [Fact(DisplayName = "Configure should register a GET route that needs the BowlingCenters.ViewCenters permission")]
    public void Configure_ShouldRegisterPermissionProtectedGetRoute()
    {
        // Arrange & Act
        var endpoint = Factory.Create<GetBowlingCenterRecordEndpoint>(Handler().Object);

        // Assert
        endpoint.Definition.Verbs.ShouldContain("GET");
        endpoint.Definition.Routes.ShouldContain("/bowling-centers/records/{certificationNumber}");
        endpoint.Definition.PreBuiltUserPolicies.ShouldBe(["Permission:BowlingCenters.ViewCenters"]);
        endpoint.Definition.AnonymousVerbs.ShouldBeNull();
    }

    [Fact(DisplayName = "HandleAsync should ask for the center and map the record to the response")]
    public async Task HandleAsync_ShouldMapResponse()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var dto = BowlingCenterRecordDtoFactory.Create(
            status: BowlingCenterStatus.Closed,
            address: AddressDtoFactory.Create(
                unit: "2B",
                latitude: AddressFactory.ValidCoordinates.Latitude,
                longitude: AddressFactory.ValidCoordinates.Longitude),
            phoneNumbers:
            [
                PhoneNumberDtoFactory.Create(type: PhoneNumberType.Work),
                PhoneNumberDtoFactory.Create(type: PhoneNumberType.Fax)
            ],
            emailAddress: "info@example.com",
            website: "https://example.com",
            laneRanges:
            [
                BowlingCenterRecordLaneRangeDtoFactory.Create(1, 12),
                BowlingCenterRecordLaneRangeDtoFactory.Create(21, 32)
            ]);
        var handler = Handler();
        handler.Setup(h => h.HandleAsync(
                GetBowlingCenterRecordQueryFactory.Create(certificationNumber: dto.CertificationNumber), ct))
            .ReturnsAsync(dto);
        var endpoint = Factory.Create<GetBowlingCenterRecordEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(
            GetBowlingCenterRecordRequestFactory.Create(certificationNumber: dto.CertificationNumber), ct);

        // Assert
        await Verify(endpoint.Response);
    }

    [Fact(DisplayName = "HandleAsync should answer 404 when the center is not found")]
    public async Task HandleAsync_ShouldReturn404_WhenNotFound()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var handler = Handler();
        handler.Setup(h => h.HandleAsync(GetBowlingCenterRecordQueryFactory.Create(), ct))
            .ReturnsAsync(BowlingCenterErrors.NotFound(BowlingCenterFactory.ValidCertificationNumber));
        var endpoint = Factory.Create<GetBowlingCenterRecordEndpoint>(handler.Object);

        // Act
        await endpoint.HandleAsync(GetBowlingCenterRecordRequestFactory.Create(), ct);

        // Assert
        endpoint.HttpContext.Response.StatusCode.ShouldBe(404);
    }
}
