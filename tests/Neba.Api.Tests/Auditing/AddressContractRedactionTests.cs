using System.Reflection;
using System.Text.Json;

using Audit.Core;
using Audit.WebApi;

using FastEndpoints;

using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;

using Neba.Api.Auditing;
using Neba.Api.Contracts.AddressLookups.LookUpAddress;
using Neba.Api.Contracts.Bowlers.SaveBowlerAddress;
using Neba.Api.Contracts.BowlingCenters.SaveBowlingCenterAddress;
using Neba.Api.Contracts.Compliance;
using Neba.Api.Features.AddressLookups.LookUpAddress;
using Neba.Api.Features.Bowlers.SaveBowlerAddress;
using Neba.TestFactory.AddressLookups;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;

namespace Neba.Api.Tests.Auditing;

[UnitTest]
[Component("Auditing")]
public sealed class AddressContractRedactionTests
{
    private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);

    [Theory(DisplayName = "Every address, coordinate and token property should be private")]
    [InlineData(typeof(LookUpAddressRequest), "", TestDisplayName = "Lookup request")]
    [InlineData(typeof(LookUpAddressResponse), "IsAvailable,Matches", TestDisplayName = "Lookup response")]
    [InlineData(typeof(AddressMatchResponse), "CanBeSelected,Confidence,IsPartial", TestDisplayName = "Match")]
    [InlineData(typeof(SaveBowlerAddressRequest), "Address,BowlerId", TestDisplayName = "Bowler save request")]
    [InlineData(typeof(SaveBowlerAddressInput), "CannotBeVerified,Typed,Version", TestDisplayName = "Bowler save input")]
    [InlineData(typeof(TypedAddressInput), "", TestDisplayName = "Typed address")]
    [InlineData(typeof(SaveBowlingCenterAddressRequest), "Address,CertificationNumber", TestDisplayName = "Center save request")]
    [InlineData(typeof(SaveBowlingCenterAddressInput), "Version", TestDisplayName = "Center save input")]
    public void Contract_ShouldLeaveOnlyTheseUnclassified(Type contract, string allowed)
    {
        // Arrange
        ArgumentNullException.ThrowIfNull(contract);
        ArgumentNullException.ThrowIfNull(allowed);

        // Act
        var open = contract.GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(property => property.GetCustomAttribute<PrivateDataAttribute>() is null)
            .Select(property => property.Name)
            .Order(StringComparer.Ordinal);

        // Assert
        open.ShouldBe(allowed.Split(',', StringSplitOptions.RemoveEmptyEntries));
    }

    [Fact(DisplayName = "An audited lookup should keep no part of the address, coordinates or token")]
    public void Scrub_ShouldDropAddressFromLookupBodies()
    {
        // Arrange
        var httpContext = new DefaultHttpContext();
        httpContext.SetEndpoint(new Microsoft.AspNetCore.Http.Endpoint(
            _ => Task.CompletedTask,
            new EndpointMetadataCollection(new EndpointDefinition(
                typeof(LookUpAddressEndpoint), typeof(LookUpAddressRequest), typeof(LookUpAddressResponse))),
            "test"));
        var sut = new ApiAuditPayloadScrubbingAction(
            new HttpContextAccessor { HttpContext = httpContext }, NullLogger<ApiAuditPayloadScrubbingAction>.Instance);
        var request = LookUpAddressRequestFactory.Create(unit: "Unit 77");
        var response = LookUpAddressResponseFactory.Create(unit: "Unit 77");
        var auditEvent = new AuditEventWebApi
        {
            Action = new AuditApiAction
            {
                RequestBody = new BodyContent { Value = JsonSerializer.Serialize(request, Web) },
                ResponseBody = new BodyContent { Value = JsonSerializer.Serialize(response, Web) }
            }
        };

        // Act
        sut.Scrub(auditEvent);

        // Assert
        JsonSerializer.Serialize(auditEvent.Action.RequestBody!.Value).ShouldBe("{}");
        JsonSerializer.Serialize(auditEvent.Action.ResponseBody!.Value)
            .ShouldBe("""{"IsAvailable":true,"Matches":[{"Confidence":"High","IsPartial":false,"CanBeSelected":true}]}""");
    }

    [Fact(DisplayName = "An audited bowler save should keep no part of the typed address or unit")]
    public void Scrub_ShouldDropAddressFromBowlerSaveBody()
    {
        // Arrange
        var httpContext = new DefaultHttpContext();
        httpContext.SetEndpoint(new Microsoft.AspNetCore.Http.Endpoint(
            _ => Task.CompletedTask,
            new EndpointMetadataCollection(new EndpointDefinition(
                typeof(SaveBowlerAddressEndpoint), typeof(SaveBowlerAddressRequest), typeof(object))),
            "test"));
        var sut = new ApiAuditPayloadScrubbingAction(
            new HttpContextAccessor { HttpContext = httpContext }, NullLogger<ApiAuditPayloadScrubbingAction>.Instance);
        var request = SaveBowlerAddressRequestFactory.Create(address: SaveBowlerAddressInputFactory.Create(
            unit: "Unit 77", typed: TypedAddressInputFactory.Create()));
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
        JsonSerializer.Serialize(auditEvent.Action.RequestBody!.Value).ShouldBe(
            "{\"BowlerId\":\"" + request.BowlerId + "\",\"Address\":{\"Version\":1234,\"CannotBeVerified\":false,\"Typed\":{}}}");
    }
}
