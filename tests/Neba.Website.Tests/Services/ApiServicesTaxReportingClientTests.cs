using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json.Nodes;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http;
using Microsoft.Extensions.Http.Resilience;

using Neba.Api.Contracts.TaxReporting;
using Neba.TestFactory.Attributes;
using Neba.Website.Server.Services;

using Refit;

namespace Neba.Website.Tests.Services;

/// <summary>
/// The registered tax reporting client, run through the real factory pipeline on top of the service defaults, with
/// only the network replaced. It has its own longer timeouts, which are not tested here.
/// </summary>
[UnitTest]
[Component("Website.Services")]
public sealed class ApiServicesTaxReportingClientTests : IDisposable
{
    private const int Year = 2026;
    private const string BowlerId = "01JSTX1234567890ABCDEFGHJK";
    private const string BowlerName = "Madeup, Pat";
    private const string Amount = "2345.67";

    private readonly NetworkStub _network = new();
    private readonly ServiceProvider _provider;

    public ApiServicesTaxReportingClientTests()
    {
        var services = new ServiceCollection();
        services.AddHttpContextAccessor();
        services.AddLogging();

        // As AddServiceDefaults does for every client.
        services.ConfigureHttpClientDefaults(http => http.AddStandardResilienceHandler());

        services.AddApiServices(new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["NebaApi:BaseUrl"] = "https://api.example.com" })
            .Build());

        // Refit sets its own primary handler per client, so the network is replaced after every client's setup.
        services.PostConfigureAll<HttpClientFactoryOptions>(options =>
            options.HttpMessageHandlerBuilderActions.Add(builder => builder.PrimaryHandler = _network));

        services.PostConfigureAll<HttpStandardResilienceOptions>(options =>
        {
            options.Retry.Delay = TimeSpan.Zero;
            options.Retry.UseJitter = false;
        });

        _provider = services.BuildServiceProvider();
    }

    public void Dispose()
    {
        _provider.Dispose();
        _network.Dispose();
    }

    private ITaxReportingApi Api => _provider.GetRequiredService<ITaxReportingApi>();

    private async Task<IApiResponse> CallAsync(string call)
    {
        var ct = TestContext.Current.CancellationToken;

        return call switch
        {
            "ListTaxYears" => await Api.ListTaxYearsAsync(ct),
            "GetTaxYear" => await Api.GetTaxYearAsync(Year, ct),
            "ListYearlyEarnings" => await Api.ListYearlyEarningsAsync(Year, YearlyEarningsFilterValues.AtOrOverNoSsn, 2, 25, cancellationToken: ct),
            "GetYearlyEarningsCounts" => await Api.GetYearlyEarningsCountsAsync(Year, ct),
            "GetBowlerYearlyEarnings" => await Api.GetBowlerYearlyEarningsAsync(Year, BowlerId, ct),
            "GetTaxYearReadiness" => await Api.GetTaxYearReadinessAsync(Year, ct),
            "CheckTin" => await Api.CheckTinAsync(BowlerId, ct),
            "CheckAllUnverifiedTins" => await Api.CheckAllUnverifiedTinsAsync(Year, ct),
            "VerifyTinManually" => await Api.VerifyTinManuallyAsync(
                BowlerId, new() { BowlerId = BowlerId, Verification = new() { Reason = "Because", Version = 1 } }, ct),
            "ChangeLegalName" => await Api.ChangeLegalNameAsync(
                BowlerId, new() { BowlerId = BowlerId, LegalName = new() { FirstName = "Pat", LastName = "Sample", Reason = "Because", Version = 1 } }, ct),
            "ReturnToSoftware" => await Api.ReturnToSoftwareAsync(
                BowlerId, new() { BowlerId = BowlerId, NameOwner = new() { Owner = NameOwnerValues.Software, Reason = "Because", Version = 1 } }, ct),
            "PrepareTaxReturns" => await Api.PrepareTaxReturnsAsync(
                Year, TaxFormValues.Misc1099,
                new() { Year = Year, Form = TaxFormValues.Misc1099, Preparation = new() { OverrideReasons = [] } }, ct),
            "FileTaxReturns" => await Api.FileTaxReturnsAsync(
                Year, TaxFormValues.Misc1099,
                new() { Year = Year, Form = TaxFormValues.Misc1099, Transmission = new() { ExpectedCount = 1 } }, ct),
            "OrderMailedCopy" => await Api.OrderMailedCopyAsync(BowlerId, ct),
            "SetScholarships" => await Api.SetScholarshipsAsync(
                Year, BowlerId,
                new() { Year = Year, BowlerId = BowlerId, Scholarships = new() { Marks = [] } }, ct),
            "GetTaxPay" => await Api.GetTaxPayAsync(Year, ct),
            "GetTaxPayEntryCount" => await Api.GetTaxPayEntryCountAsync(Year, ct),
            "SetTaxPayAmount" => await Api.SetTaxPayAmountAsync(
                Year, BowlerId,
                new() { Year = Year, BowlerId = BowlerId, Pay = new() { Amount = 1500.25m, ExpectedVersion = 7 } }, ct),
            "RemoveTaxPayAmount" => await Api.RemoveTaxPayAmountAsync(Year, BowlerId, 7, ct),
            "MarkTaxPayComplete" => await Api.MarkTaxPayCompleteAsync(
                Year, new() { Year = Year, Completion = new() { AcknowledgeWarnings = false } }, ct),
            _ => throw new ArgumentOutOfRangeException(nameof(call), call, "Unknown call.")
        };
    }

    [Theory(DisplayName = "A failed tax read should be retried by one handler, not a stack of two")]
    [InlineData("ListTaxYears", TestDisplayName = "Tax years")]
    [InlineData("GetTaxYear", TestDisplayName = "Tax year")]
    [InlineData("ListYearlyEarnings", TestDisplayName = "Yearly earnings")]
    [InlineData("GetYearlyEarningsCounts", TestDisplayName = "Counts")]
    [InlineData("GetBowlerYearlyEarnings", TestDisplayName = "A bowler's earnings")]
    [InlineData("GetTaxYearReadiness", TestDisplayName = "Readiness")]
    [InlineData("GetTaxPay", TestDisplayName = "Pay")]
    [InlineData("GetTaxPayEntryCount", TestDisplayName = "Entry count")]
    public async Task SafeCall_ShouldRetryThreeTimes(string call)
    {
        // Arrange
        _network.Respond(HttpStatusCode.InternalServerError, "application/problem+json", "{}");

        // Act
        using var response = await CallAsync(call);

        // Assert
        response.IsSuccessStatusCode.ShouldBeFalse();
        _network.Requests.Count.ShouldBe(4);
    }

    [Theory(DisplayName = "A failed TIN check or change should be sent once")]
    [InlineData("CheckTin", TestDisplayName = "One bowler")]
    [InlineData("CheckAllUnverifiedTins", TestDisplayName = "Check all")]
    [InlineData("VerifyTinManually", TestDisplayName = "Verify by hand")]
    [InlineData("ChangeLegalName", TestDisplayName = "Change legal name")]
    [InlineData("ReturnToSoftware", TestDisplayName = "Return to the Software")]
    [InlineData("PrepareTaxReturns", TestDisplayName = "Prepare returns")]
    [InlineData("FileTaxReturns", TestDisplayName = "File returns")]
    [InlineData("OrderMailedCopy", TestDisplayName = "Mail a copy")]
    [InlineData("SetScholarships", TestDisplayName = "Scholarships")]
    [InlineData("SetTaxPayAmount", TestDisplayName = "Save pay")]
    [InlineData("RemoveTaxPayAmount", TestDisplayName = "Remove pay")]
    [InlineData("MarkTaxPayComplete", TestDisplayName = "Mark pay complete")]
    public async Task UnsafeCall_ShouldBeSentOnce(string call)
    {
        // Arrange
        _network.Respond(HttpStatusCode.ServiceUnavailable, "application/problem+json", "{}");

        // Act
        using var response = await CallAsync(call);

        // Assert
        response.IsSuccessStatusCode.ShouldBeFalse();
        _network.Requests.ShouldHaveSingleItem();
    }

    [Theory(DisplayName = "Each tax call should reach its own address under /tax-years")]
    [InlineData("ListTaxYears", "/tax-years", TestDisplayName = "Tax years")]
    [InlineData("GetTaxYear", "/tax-years/2026", TestDisplayName = "Tax year")]
    [InlineData("ListYearlyEarnings", "/tax-years/2026/earnings?filter=atOrOverNoSsn&page=2&pageSize=25", TestDisplayName = "Yearly earnings")]
    [InlineData("GetYearlyEarningsCounts", "/tax-years/2026/earnings/counts", TestDisplayName = "Counts")]
    [InlineData("GetBowlerYearlyEarnings", "/tax-years/2026/earnings/" + BowlerId, TestDisplayName = "A bowler's earnings")]
    [InlineData("GetTaxYearReadiness", "/tax-years/2026/readiness", TestDisplayName = "Readiness")]
    [InlineData("SetScholarships", "/tax-years/2026/earnings/" + BowlerId + "/scholarships", TestDisplayName = "Scholarships")]
    [InlineData("GetTaxPay", "/tax-years/2026/pay", TestDisplayName = "Pay")]
    [InlineData("GetTaxPayEntryCount", "/tax-years/2026/pay/entry-count", TestDisplayName = "Entry count")]
    [InlineData("SetTaxPayAmount", "/tax-years/2026/pay/amounts/" + BowlerId, TestDisplayName = "Save pay")]
    [InlineData("RemoveTaxPayAmount", "/tax-years/2026/pay/amounts/" + BowlerId + "?version=7", TestDisplayName = "Remove pay carries the version in the query")]
    [InlineData("MarkTaxPayComplete", "/tax-years/2026/pay/completion", TestDisplayName = "Mark pay complete")]
    public async Task Call_ShouldReachItsAddress(string call, string expected)
    {
        // Arrange
        // A 404 is never retried, so exactly one request goes out.
        _network.Respond(HttpStatusCode.NotFound, "application/problem+json", "{}");

        // Act
        using var response = await CallAsync(call);

        // Assert
        _network.Requests.ShouldHaveSingleItem().ShouldBe(expected);
    }

    [Theory(DisplayName = "A failed tax response should leave no name or amount in the error")]
    [InlineData("ListTaxYears", TestDisplayName = "Tax years")]
    [InlineData("GetTaxYear", TestDisplayName = "Tax year")]
    [InlineData("ListYearlyEarnings", TestDisplayName = "Yearly earnings")]
    [InlineData("GetYearlyEarningsCounts", TestDisplayName = "Counts")]
    [InlineData("GetBowlerYearlyEarnings", TestDisplayName = "A bowler's earnings")]
    [InlineData("GetTaxYearReadiness", TestDisplayName = "Readiness")]
    [InlineData("GetTaxPay", TestDisplayName = "Pay")]
    [InlineData("GetTaxPayEntryCount", TestDisplayName = "Entry count")]
    public async Task FailedCall_ShouldNotLeakPrivateData(string call)
    {
        // Arrange
        _network.Respond(HttpStatusCode.InternalServerError, "text/plain", BowlerName + " " + Amount);

        // Act
        using var response = await CallAsync(call);

        // Assert
        response.HasResponseError(out var error).ShouldBeTrue();
        error.Content.ShouldBeNull();
        error.ToString().ShouldNotContain(BowlerName);
        error.ToString().ShouldNotContain(Amount);
    }

    [Fact(DisplayName = "A pay save should put the expected version inside the pay input, and leave it null for an add")]
    public async Task SetTaxPayAmount_ShouldSendExpectedVersionInsidePay()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        _network.Respond(HttpStatusCode.NotFound, "application/problem+json", "{}");

        // Act
        using var edit = await Api.SetTaxPayAmountAsync(
            Year, BowlerId, new() { Year = Year, BowlerId = BowlerId, Pay = new() { Amount = 1500.25m, ExpectedVersion = 7 } }, ct);
        using var add = await Api.SetTaxPayAmountAsync(
            Year, BowlerId, new() { Year = Year, BowlerId = BowlerId, Pay = new() { Amount = 1500.25m } }, ct);

        // Assert
        var bodies = _network.Bodies.Select(body => JsonNode.Parse(body)!).ToList();
        bodies.Count.ShouldBe(2);
        bodies[0]["pay"]!["amount"]!.GetValue<decimal>().ShouldBe(1500.25m);
        bodies[0]["pay"]!["expectedVersion"]!.GetValue<uint>().ShouldBe(7u);
        bodies[1]["pay"]!["expectedVersion"].ShouldBeNull();
        bodies[0]["year"]!.GetValue<int>().ShouldBe(Year);
    }

    private sealed class NetworkStub : HttpMessageHandler
    {
        private HttpStatusCode _status = HttpStatusCode.OK;
        private string _mediaType = "application/json";
        private string _body = "{}";

        // The path and query of each request sent.
        public ConcurrentQueue<string> Requests { get; } = new();

        public void Respond(HttpStatusCode status, string mediaType, string body)
            => (_status, _mediaType, _body) = (status, mediaType, body);

        // The body of each request sent, empty when there is none.
        public ConcurrentQueue<string> Bodies { get; } = new();

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Enqueue(request.RequestUri?.PathAndQuery ?? string.Empty);
            Bodies.Enqueue(request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken));
            var content = new StringContent(_body, Encoding.UTF8);
            content.Headers.ContentType = new MediaTypeHeaderValue(_mediaType);

            return new HttpResponseMessage(_status) { Content = content, RequestMessage = request };
        }
    }
}