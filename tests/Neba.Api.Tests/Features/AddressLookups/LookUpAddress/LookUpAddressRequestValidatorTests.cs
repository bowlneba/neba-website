using FluentValidation.TestHelper;

using Neba.Api.Contacts.Domain;
using Neba.Api.Contracts.AddressLookups.LookUpAddress;
using Neba.Api.Features.AddressLookups.LookUpAddress;
using Neba.TestFactory.AddressLookups;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.AddressLookups.LookUpAddress;

[UnitTest]
[Component("AddressLookups")]
public sealed class LookUpAddressRequestValidatorTests
{
    private readonly LookUpAddressRequestValidator _validator = new();

    private async Task<TestValidationResult<LookUpAddressRequest>> ValidateAsync(LookUpAddressRequest request)
        => await _validator.TestValidateAsync(request, cancellationToken: TestContext.Current.CancellationToken);

    public static TheoryData<string, LookUpAddressRequest> ValidRequests => new()
    {
        { "US", LookUpAddressRequestFactory.Create() },
        { "Canada", LookUpAddressRequestFactory.Create(region: "ON", postalCode: "M5V 3L9", country: Country.Canada) },
        { "No city", LookUpAddressRequestFactory.Create() with { City = null } },
        { "No postal code", LookUpAddressRequestFactory.Create() with { PostalCode = null } },
        {
            "Longest values",
            LookUpAddressRequestFactory.Create(
                street: new string('a', 100), unit: new string('b', 50), city: new string('c', 50), postalCode: new string('1', 10))
        }
    };

    [Theory(DisplayName = "A well formed request should pass")]
    [MemberData(nameof(ValidRequests), DisableDiscoveryEnumeration = true)]
    public async Task Validate_ShouldPass(string scenario, LookUpAddressRequest request)
    {
        // Arrange
        scenario.ShouldNotBeNull();

        // Act
        var result = await ValidateAsync(request);

        // Assert
        result.ShouldNotHaveAnyValidationErrors();
    }

    public static TheoryData<string, LookUpAddressRequest> InvalidRequests => new()
    {
        { "StreetRequired", LookUpAddressRequestFactory.Create(street: "") },
        { "StreetTooLong", LookUpAddressRequestFactory.Create(street: new string('a', 101)) },
        { "UnitTooLong", LookUpAddressRequestFactory.Create(unit: new string('b', 51)) },
        { "CityTooLong", LookUpAddressRequestFactory.Create(city: new string('c', 51)) },
        { "CityOrPostalCodeRequired", LookUpAddressRequestFactory.Create() with { City = null, PostalCode = " " } },
        { "PostalCodeTooLong", LookUpAddressRequestFactory.Create(postalCode: new string('1', 11)) },
        { "RegionInvalid", LookUpAddressRequestFactory.Create(region: "ZZ") },
        { "RegionInvalid", LookUpAddressRequestFactory.Create(region: "ON") },
        { "RegionInvalid", LookUpAddressRequestFactory.Create(region: "CT", country: Country.Canada) }
    };

    [Theory(DisplayName = "A badly formed request should fail with its own error code")]
    [MemberData(nameof(InvalidRequests), DisableDiscoveryEnumeration = true)]
    public async Task Validate_ShouldFail(string errorCode, LookUpAddressRequest request)
    {
        // Arrange

        // Act
        var result = await ValidateAsync(request);

        // Assert
        result.Errors.ShouldHaveSingleItem().ErrorCode.ShouldBe($"LookUpAddressRequest.{errorCode}");
    }

    [Fact(DisplayName = "An unknown country should fail")]
    public async Task Validate_ShouldFail_ForUnknownCountry()
    {
        // Arrange
        var request = LookUpAddressRequestFactory.Create() with { Country = "MX" };

        // Act
        var result = await ValidateAsync(request);

        // Assert
        result.Errors.Select(error => error.ErrorCode).ShouldContain("LookUpAddressRequest.CountryInvalid");
    }

    [Fact(DisplayName = "No message should repeat a submitted value")]
    public async Task Validate_ShouldNotRepeatValues()
    {
        // Arrange
        var request = new LookUpAddressRequest
        {
            Street = new string('s', 101),
            Unit = new string('u', 51),
            City = new string('c', 51),
            PostalCode = new string('9', 11),
            Region = "QQQQ",
            Country = "WWWW"
        };

        // Act
        var result = await ValidateAsync(request);

        // Assert
        result.Errors.Count.ShouldBe(6);
        foreach (var value in new[] { request.Street, request.Unit, request.City, request.PostalCode, request.Region, request.Country })
        {
            result.Errors.ShouldAllBe(error => !error.ErrorMessage.Contains(value, StringComparison.Ordinal));
        }
    }
}
