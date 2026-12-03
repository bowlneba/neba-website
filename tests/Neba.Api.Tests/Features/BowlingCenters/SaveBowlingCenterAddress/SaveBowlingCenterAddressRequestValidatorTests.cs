using FluentValidation.TestHelper;

using Neba.Api.Contracts.BowlingCenters.SaveBowlingCenterAddress;
using Neba.Api.Features.BowlingCenters.SaveBowlingCenterAddress;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.BowlingCenters;

namespace Neba.Api.Tests.Features.BowlingCenters.SaveBowlingCenterAddress;

[UnitTest]
[Component("BowlingCenters")]
public sealed class SaveBowlingCenterAddressRequestValidatorTests
{
    private readonly SaveBowlingCenterAddressRequestValidator _validator = new();

    private async Task<TestValidationResult<SaveBowlingCenterAddressRequest>> ValidateAsync(SaveBowlingCenterAddressRequest request)
        => await _validator.TestValidateAsync(request, cancellationToken: TestContext.Current.CancellationToken);

    private static SaveBowlingCenterAddressRequest With(SaveBowlingCenterAddressInput input)
        => SaveBowlingCenterAddressRequestFactory.Create(address: input);

    public static TheoryData<string, SaveBowlingCenterAddressRequest> ValidRequests => new()
    {
        { "Digits", SaveBowlingCenterAddressRequestFactory.Create() },
        { "Placeholder", SaveBowlingCenterAddressRequestFactory.Create(certificationNumber: "x001") },
        {
            "Longest values",
            With(SaveBowlingCenterAddressInputFactory.Create(matchToken: new string('t', 4096), unit: new string('u', 50)))
        }
    };

    [Theory(DisplayName = "A well formed request should pass")]
    [MemberData(nameof(ValidRequests), DisableDiscoveryEnumeration = true)]
    public async Task Validate_ShouldPass(string scenario, SaveBowlingCenterAddressRequest request)
    {
        // Arrange
        scenario.ShouldNotBeNull();

        // Act
        var result = await ValidateAsync(request);

        // Assert
        result.ShouldNotHaveAnyValidationErrors();
    }

#nullable disable
    public static TheoryData<string, SaveBowlingCenterAddressRequest> InvalidRequests => new()
    {
        { "CertificationNumberRequired", SaveBowlingCenterAddressRequestFactory.Create(certificationNumber: "") },
        { "CertificationNumberTooLong", SaveBowlingCenterAddressRequestFactory.Create(certificationNumber: "1234567") },
        { "AddressRequired", SaveBowlingCenterAddressRequestFactory.Create() with { Address = null } },
        { "MatchTokenRequired", With(SaveBowlingCenterAddressInputFactory.Create(matchToken: "")) },
        { "MatchTokenTooLong", With(SaveBowlingCenterAddressInputFactory.Create(matchToken: new string('t', 4097))) },
        { "UnitTooLong", With(SaveBowlingCenterAddressInputFactory.Create(unit: new string('u', 51))) }
    };
#nullable enable

    [Theory(DisplayName = "A badly formed request should fail with its own error code")]
    [MemberData(nameof(InvalidRequests), DisableDiscoveryEnumeration = true)]
    public async Task Validate_ShouldFail(string errorCode, SaveBowlingCenterAddressRequest request)
    {
        // Arrange

        // Act
        var result = await ValidateAsync(request);

        // Assert
        result.Errors.ShouldHaveSingleItem().ErrorCode.ShouldBe($"SaveBowlingCenterAddressRequest.{errorCode}");
    }
}