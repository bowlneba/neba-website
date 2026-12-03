using FluentValidation.TestHelper;

using Neba.Api.Contacts.Domain;
using Neba.Api.Contracts.Bowlers.SaveBowlerAddress;
using Neba.Api.Features.Bowlers.SaveBowlerAddress;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;

namespace Neba.Api.Tests.Features.Bowlers.SaveBowlerAddress;

[UnitTest]
[Component("Bowlers")]
public sealed class SaveBowlerAddressRequestValidatorTests
{
    private readonly SaveBowlerAddressRequestValidator _validator = new();

    private async Task<TestValidationResult<SaveBowlerAddressRequest>> ValidateAsync(SaveBowlerAddressRequest request)
        => await _validator.TestValidateAsync(request, cancellationToken: TestContext.Current.CancellationToken);

    private static SaveBowlerAddressRequest With(SaveBowlerAddressInput input)
        => SaveBowlerAddressRequestFactory.Create(address: input);

    private static SaveBowlerAddressRequest Typed(TypedAddressInput typed)
        => With(SaveBowlerAddressInputFactory.Create(typed: typed));

    public static TheoryData<string, SaveBowlerAddressRequest> ValidRequests => new()
    {
        { "Picked match", With(SaveBowlerAddressInputFactory.Create(unit: new string('u', 50))) },
        { "Longest token", With(SaveBowlerAddressInputFactory.Create(matchToken: new string('t', 4096))) },
        { "Typed", Typed(TypedAddressInputFactory.Create()) },
        { "Typed and marked", With(SaveBowlerAddressInputFactory.Create(cannotBeVerified: true, typed: TypedAddressInputFactory.Create())) },
        { "Typed Canadian", Typed(TypedAddressInputFactory.Create(region: "ON", country: Country.Canada, postalCode: "K1A 0B1")) },
        {
            "Longest typed values",
            Typed(TypedAddressInputFactory.Create(
                street: new string('s', 100), city: new string('c', 50), postalCode: new string('1', 10)))
        }
    };

    [Theory(DisplayName = "A well formed request should pass")]
    [MemberData(nameof(ValidRequests), DisableDiscoveryEnumeration = true)]
    public async Task Validate_ShouldPass(string scenario, SaveBowlerAddressRequest request)
    {
        // Arrange
        scenario.ShouldNotBeNull();

        // Act
        var result = await ValidateAsync(request);

        // Assert
        result.ShouldNotHaveAnyValidationErrors();
    }

#nullable disable
    public static TheoryData<string, SaveBowlerAddressRequest> InvalidRequests => new()
    {
        { "BowlerIdInvalid", SaveBowlerAddressRequestFactory.Create() with { BowlerId = "short" } },
        { "BowlerIdInvalid", SaveBowlerAddressRequestFactory.Create() with { BowlerId = new string('!', 26) } },
        { "AddressRequired", SaveBowlerAddressRequestFactory.Create() with { Address = null } },
        { "ExactlyOneAddress", With(SaveBowlerAddressInputFactory.Create() with { MatchToken = null }) },
        { "ExactlyOneAddress", With(SaveBowlerAddressInputFactory.Create() with { Typed = TypedAddressInputFactory.Create() }) },
        { "CannotBeVerifiedNeedsTyped", With(SaveBowlerAddressInputFactory.Create(cannotBeVerified: true)) },
        { "UnitTooLong", With(SaveBowlerAddressInputFactory.Create(unit: new string('u', 51))) },
        { "MatchTokenTooLong", With(SaveBowlerAddressInputFactory.Create(matchToken: new string('t', 4097))) },
        { "StreetRequired", Typed(TypedAddressInputFactory.Create(street: "")) },
        { "StreetTooLong", Typed(TypedAddressInputFactory.Create(street: new string('s', 101))) },
        { "CityRequired", Typed(TypedAddressInputFactory.Create(city: "")) },
        { "CityTooLong", Typed(TypedAddressInputFactory.Create(city: new string('c', 51))) },
        { "RegionInvalid", Typed(TypedAddressInputFactory.Create(region: "ON")) },
        { "PostalCodeRequired", Typed(TypedAddressInputFactory.Create(postalCode: "")) },
        { "PostalCodeTooLong", Typed(TypedAddressInputFactory.Create(postalCode: new string('1', 11))) }
    };
#nullable enable

    [Theory(DisplayName = "A badly formed request should fail with its own error code")]
    [MemberData(nameof(InvalidRequests), DisableDiscoveryEnumeration = true)]
    public async Task Validate_ShouldFail(string errorCode, SaveBowlerAddressRequest request)
    {
        // Arrange

        // Act
        var result = await ValidateAsync(request);

        // Assert
        result.Errors.ShouldHaveSingleItem().ErrorCode.ShouldBe($"SaveBowlerAddressRequest.{errorCode}");
    }

    [Fact(DisplayName = "An unknown country should fail")]
    public async Task Validate_ShouldFail_ForUnknownCountry()
    {
        // Arrange
        var request = Typed(TypedAddressInputFactory.Create() with { Country = "MX" });

        // Act
        var result = await ValidateAsync(request);

        // Assert
        result.Errors.Select(error => error.ErrorCode).ShouldContain("SaveBowlerAddressRequest.CountryInvalid");
    }

    [Fact(DisplayName = "No message should repeat a submitted value")]
    public async Task Validate_ShouldNotRepeatValues()
    {
        // Arrange
        var typed = new TypedAddressInput
        {
            Street = new string('s', 101),
            City = new string('c', 51),
            Region = "QQQQ",
            Country = "WWWW",
            PostalCode = new string('9', 11)
        };
        var request = With(SaveBowlerAddressInputFactory.Create(unit: new string('u', 51), typed: typed));

        // Act
        var result = await ValidateAsync(request);

        // Assert
        result.Errors.Count.ShouldBe(6);
        foreach (var value in new[] { typed.Street, typed.City, typed.Region, typed.Country, typed.PostalCode, request.Address.Unit! })
        {
            result.Errors.ShouldAllBe(error => !error.ErrorMessage.Contains(value, StringComparison.Ordinal));
        }
    }
}