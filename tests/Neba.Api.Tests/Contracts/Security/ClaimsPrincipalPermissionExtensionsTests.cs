using System.Security.Claims;

using Neba.Api.Contracts.Security;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Contracts.Security;

[UnitTest]
[Component("Api.Contracts")]
public sealed class ClaimsPrincipalPermissionExtensionsTests
{
    [Fact(DisplayName = "HasAnyPermission should return true when the user has one of the requested permission claims")]
    public void HasAnyPermission_ShouldReturnTrue_WhenUserHasOneOfRequestedPermissionClaims()
    {
        // Arrange
        var user = new ClaimsPrincipal(new ClaimsIdentity(
        [
            new Claim(Permissions.ClaimType, Permissions.CreateArticle.Value),
        ]));

        // Act
        var result = user.HasAnyPermission([Permissions.CreateArticle, Permissions.EditArticle]);

        // Assert
        result.ShouldBeTrue();
    }

    [Fact(DisplayName = "HasAnyPermission should return true when the user has all of the requested permission claims")]
    public void HasAnyPermission_ShouldReturnTrue_WhenUserHasAllRequestedPermissionClaims()
    {
        // Arrange
        var user = new ClaimsPrincipal(new ClaimsIdentity(
        [
            new Claim(Permissions.ClaimType, Permissions.CreateArticle.Value),
            new Claim(Permissions.ClaimType, Permissions.EditArticle.Value),
        ]));

        // Act
        var result = user.HasAnyPermission([Permissions.CreateArticle, Permissions.EditArticle]);

        // Assert
        result.ShouldBeTrue();
    }

    [Fact(DisplayName = "HasAnyPermission should return false when the user has none of the requested permission claims")]
    public void HasAnyPermission_ShouldReturnFalse_WhenUserHasNoneOfRequestedPermissionClaims()
    {
        // Arrange
        var user = new ClaimsPrincipal(new ClaimsIdentity(
        [
            new Claim(Permissions.ClaimType, Permissions.DeleteArticle.Value),
        ]));

        // Act
        var result = user.HasAnyPermission([Permissions.CreateArticle, Permissions.EditArticle]);

        // Assert
        result.ShouldBeFalse();
    }

    [Fact(DisplayName = "HasAnyPermission should return false when the user has no claims")]
    public void HasAnyPermission_ShouldReturnFalse_WhenUserHasNoClaims()
    {
        // Arrange
        var user = new ClaimsPrincipal(new ClaimsIdentity());

        // Act
        var result = user.HasAnyPermission([Permissions.CreateArticle, Permissions.EditArticle]);

        // Assert
        result.ShouldBeFalse();
    }

    [Fact(DisplayName = "HasAnyPermission should return false when the requested permissions collection is empty")]
    public void HasAnyPermission_ShouldReturnFalse_WhenRequestedPermissionsCollectionIsEmpty()
    {
        // Arrange
        var user = new ClaimsPrincipal(new ClaimsIdentity(
        [
            new Claim(Permissions.ClaimType, Permissions.CreateArticle.Value),
        ]));

        // Act
        var result = user.HasAnyPermission([]);

        // Assert
        result.ShouldBeFalse();
    }

    [Fact(DisplayName = "HasAnyPermission should return false when the user has a claim of a different type with a matching value")]
    public void HasAnyPermission_ShouldReturnFalse_WhenUserHasMatchingValueUnderDifferentClaimType()
    {
        // Arrange
        var user = new ClaimsPrincipal(new ClaimsIdentity(
        [
            new Claim(ClaimTypes.Role, Permissions.CreateArticle.Value),
        ]));

        // Act
        var result = user.HasAnyPermission([Permissions.CreateArticle]);

        // Assert
        result.ShouldBeFalse();
    }

    [Theory(DisplayName = "SignedInWithTwoFactor should be true only when an amr claim says mfa")]
    [InlineData(AuthenticationMethods.ClaimType, AuthenticationMethods.MultiFactor, true, TestDisplayName = "Short type, mfa")]
    [InlineData(AuthenticationMethods.MappedClaimType, AuthenticationMethods.MultiFactor, true, TestDisplayName = "Mapped type, mfa")]
    [InlineData(AuthenticationMethods.ClaimType, AuthenticationMethods.Password, false, TestDisplayName = "Password only")]
    [InlineData(AuthenticationMethods.ClaimType, AuthenticationMethods.OneTimeCode, false, TestDisplayName = "One-time code only")]
    [InlineData("other", AuthenticationMethods.MultiFactor, false, TestDisplayName = "Another claim type")]
    public void SignedInWithTwoFactor_ShouldReadTheMultiFactorValue(string claimType, string value, bool expected)
    {
        // Arrange
        var user = new ClaimsPrincipal(new ClaimsIdentity([new Claim(claimType, value)]));

        // Act
        var result = user.SignedInWithTwoFactor;

        // Assert
        result.ShouldBe(expected);
    }

    [Fact(DisplayName = "TwoFactorCodeAcceptedAt should read the claim as Unix seconds")]
    public void TwoFactorCodeAcceptedAt_ShouldReadUnixSeconds()
    {
        // Arrange
        var user = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(AuthenticationMethods.CodeAcceptedAtClaimType, "1765454400")]));

        // Act
        var result = user.TwoFactorCodeAcceptedAt;

        // Assert
        result.ShouldBe(DateTimeOffset.FromUnixTimeSeconds(1765454400));
    }

    [Theory(DisplayName = "TwoFactorCodeAcceptedAt should be null when the claim is missing or unreadable")]
    [InlineData(null, TestDisplayName = "Missing")]
    [InlineData("", TestDisplayName = "Empty")]
    [InlineData("soon", TestDisplayName = "Not a number")]
    [InlineData("-1", TestDisplayName = "Negative")]
    [InlineData("253402300800", TestDisplayName = "Past year 9999")]
    [InlineData("99999999999999999999", TestDisplayName = "Overflow")]
    public void TwoFactorCodeAcceptedAt_ShouldBeNull_WhenClaimIsNotAUsableTime(string? value)
    {
        // Arrange
        var claims = value is null ? [] : new[] { new Claim(AuthenticationMethods.CodeAcceptedAtClaimType, value) };
        var user = new ClaimsPrincipal(new ClaimsIdentity(claims));

        // Act
        var result = user.TwoFactorCodeAcceptedAt;

        // Assert
        result.ShouldBeNull();
    }
}
