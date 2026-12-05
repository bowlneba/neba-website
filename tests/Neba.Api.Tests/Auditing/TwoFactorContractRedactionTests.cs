using System.Reflection;
using System.Text.Json;

using Audit.Core;
using Audit.WebApi;

using FastEndpoints;

using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Compliance.Classification;
using Microsoft.Extensions.Logging.Abstractions;

using Neba.Api.Auditing;
using Neba.Api.Contracts.Security.ConfirmTwoFactorSetup;
using Neba.Api.Contracts.Security.GetTwoFactorStatus;
using Neba.Api.Contracts.Security.Login;
using Neba.Api.Contracts.Security.ReplaceRecoveryCodes;
using Neba.Api.Contracts.Security.SignInWithTwoFactor;
using Neba.Api.Contracts.Security.StartTwoFactorSetup;
using Neba.Api.Contracts.Security.TurnOffTwoFactor;
using Neba.Api.Security.TwoFactor.SignInWithTwoFactor;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Security;

namespace Neba.Api.Tests.Auditing;

[UnitTest]
[Component("Auditing")]
public sealed class TwoFactorContractRedactionTests
{
    private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);

    [Theory(DisplayName = "Every password, code, challenge, token and email should be classified")]
    [InlineData(typeof(LoginResponse), "ExpiresAt,UserId", TestDisplayName = "Login response")]
    [InlineData(typeof(SignInWithTwoFactorInput), "IsRecoveryCode,UserId", TestDisplayName = "Code step request")]
    [InlineData(typeof(SignInWithTwoFactorResponse), "ExpiresAt,UserId", TestDisplayName = "Code step response")]
    [InlineData(typeof(GetTwoFactorStatusResponse), "IsEnabled,RecoveryCodesRemaining", TestDisplayName = "Status response")]
    [InlineData(typeof(StartTwoFactorSetupInput), "", TestDisplayName = "Start setup request")]
    [InlineData(typeof(StartTwoFactorSetupResponse), "", TestDisplayName = "Start setup response")]
    [InlineData(typeof(ConfirmTwoFactorSetupInput), "", TestDisplayName = "Confirm request")]
    [InlineData(typeof(ConfirmTwoFactorSetupResponse), "ExpiresAt,UserId", TestDisplayName = "Confirm response")]
    [InlineData(typeof(ReplaceRecoveryCodesInput), "IsRecoveryCode", TestDisplayName = "New codes request")]
    [InlineData(typeof(ReplaceRecoveryCodesResponse), "ExpiresAt,UserId", TestDisplayName = "New codes response")]
    [InlineData(typeof(TurnOffTwoFactorInput), "IsRecoveryCode", TestDisplayName = "Turn off request")]
    [InlineData(typeof(TurnOffTwoFactorResponse), "ExpiresAt,UserId", TestDisplayName = "Turn off response")]
    public void Contract_ShouldLeaveOnlyTheseUnclassified(Type contract, string allowed)
    {
        // Arrange
        ArgumentNullException.ThrowIfNull(contract);
        ArgumentNullException.ThrowIfNull(allowed);

        // Act
        var open = contract.GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(property => property.GetCustomAttribute<DataClassificationAttribute>() is null)
            .Select(property => property.Name)
            .Order(StringComparer.Ordinal);

        // Assert
        open.ShouldBe(allowed.Split(',', StringSplitOptions.RemoveEmptyEntries));
    }

    [Fact(DisplayName = "An audited code step should show that a recovery code was used, but not the code or challenge")]
    public void Scrub_ShouldKeepIsRecoveryCode_AndDropTheSecrets()
    {
        // Arrange
        var httpContext = new DefaultHttpContext();
        httpContext.SetEndpoint(new Microsoft.AspNetCore.Http.Endpoint(
            _ => Task.CompletedTask,
            new EndpointMetadataCollection(new EndpointDefinition(
                typeof(SignInWithTwoFactorEndpoint), typeof(SignInWithTwoFactorRequest), typeof(SignInWithTwoFactorResponse))),
            "test"));
        var sut = new ApiAuditPayloadScrubbingAction(
            new HttpContextAccessor { HttpContext = httpContext }, NullLogger<ApiAuditPayloadScrubbingAction>.Instance);
        var request = SignInWithTwoFactorRequestFactory.Create(code: "ABCDE-FGHJK", isRecoveryCode: true);
        var auditEvent = new AuditEventWebApi
        {
            Action = new AuditApiAction
            {
                RequestBody = new BodyContent { Value = JsonSerializer.Serialize(request, Web) }
            }
        };

        // Act
        sut.Scrub(auditEvent);

        // Assert
        var scrubbed = JsonSerializer.Serialize(auditEvent.Action.RequestBody!.Value);
        scrubbed.ShouldContain("\"IsRecoveryCode\":true");
        scrubbed.ShouldNotContain(request.SignIn.Code);
        scrubbed.ShouldNotContain(request.SignIn.Challenge);
    }
}