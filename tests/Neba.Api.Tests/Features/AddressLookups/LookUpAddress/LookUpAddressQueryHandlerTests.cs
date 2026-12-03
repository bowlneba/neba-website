using ErrorOr;

using Neba.Api.Contacts.Domain;
using Neba.Api.Features.AddressLookups.LookUpAddress;
using Neba.Api.Geography;
using Neba.TestFactory.AddressLookups;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Contact;
using Neba.TestFactory.Geography;

namespace Neba.Api.Tests.Features.AddressLookups.LookUpAddress;

[UnitTest]
[Component("AddressLookups")]
public sealed class LookUpAddressQueryHandlerTests
{
    private readonly Mock<IAddressGeocoder> _geocoder = new(MockBehavior.Strict);
    private readonly Mock<IAddressMatchProtector> _protector = new(MockBehavior.Strict);

    private LookUpAddressQueryHandler CreateHandler() => new(_geocoder.Object, _protector.Object);

    private void SearchReturns(ErrorOr<IReadOnlyList<AddressMatch>> result)
        => _geocoder.Setup(g => g.SearchAsync(AddressSearchFactory.Create(), TestContext.Current.CancellationToken))
            .ReturnsAsync(result);

    [Fact(DisplayName = "A pickable match should be mapped and given a token for its address")]
    public async Task HandleAsync_ShouldProtectPickableMatch()
    {
        // Arrange
        var match = AddressMatchFactory.Create();
        SearchReturns(new List<AddressMatch> { match });
        Address? protectedAddress = null;
        _protector.Setup(p => p.Protect(It.IsAny<Address>()))
            .Callback<Address>(address => protectedAddress = address)
            .Returns(AddressLookupMatchDtoFactory.ValidMatchToken);

        // Act
        var result = await CreateHandler().HandleAsync(LookUpAddressQueryFactory.Create(), TestContext.Current.CancellationToken);

        // Assert
        result.Value.Matches.ShouldHaveSingleItem().ShouldBe(AddressLookupMatchDtoFactory.Create());
        protectedAddress.ShouldBe(match.ToAddress().Value);
    }

    [Theory(DisplayName = "A match that cannot be picked should get no token")]
    [InlineData("UpHierarchy", AddressMatchFactory.ValidType, true, TestDisplayName = "Partial")]
    [InlineData(AddressMatchFactory.ValidMatchCode, "Geography", false, TestDisplayName = "Not a street address")]
    public async Task HandleAsync_ShouldNotProtectOtherMatches(string matchCode, string type, bool isPartial)
    {
        // Arrange
        SearchReturns(new List<AddressMatch> { AddressMatchFactory.Create(matchCodes: [matchCode], type: type) });

        // Act
        var result = await CreateHandler().HandleAsync(LookUpAddressQueryFactory.Create(), TestContext.Current.CancellationToken);

        // Assert
        var dto = result.Value.Matches.ShouldHaveSingleItem();
        dto.CanBeSelected.ShouldBeFalse();
        dto.IsPartial.ShouldBe(isPartial);
        dto.MatchToken.ShouldBeNull();
    }

    [Fact(DisplayName = "No matches should be a success with an empty list")]
    public async Task HandleAsync_ShouldReturnEmpty_WhenNothingMatches()
    {
        // Arrange
        SearchReturns(new List<AddressMatch>());

        // Act
        var result = await CreateHandler().HandleAsync(LookUpAddressQueryFactory.Create(), TestContext.Current.CancellationToken);

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.Matches.ShouldBeEmpty();
    }

    [Fact(DisplayName = "An unavailable map service should come back as that error")]
    public async Task HandleAsync_ShouldReturnError_WhenUnavailable()
    {
        // Arrange
        SearchReturns(GeocodingErrors.NotAvailable);

        // Act
        var result = await CreateHandler().HandleAsync(LookUpAddressQueryFactory.Create(), TestContext.Current.CancellationToken);

        // Assert
        result.FirstError.ShouldBe(GeocodingErrors.NotAvailable);
    }
}
