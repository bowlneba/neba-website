using System.Reflection;
using System.Text.Json;

using Audit.Core;
using Audit.WebApi;

using FastEndpoints;

using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;

using Neba.Api.Auditing;
using Neba.Api.Contracts.AddressLookups.LookUpAddress;
using Neba.Api.Contracts.Compliance;
using Neba.Api.Features.AddressLookups.LookUpAddress;
using Neba.TestFactory.AddressLookups;
using Neba.TestFactory.Attributes;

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
}
