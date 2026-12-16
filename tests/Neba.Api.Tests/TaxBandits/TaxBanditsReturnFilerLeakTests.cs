using System.Security.Cryptography;

using Microsoft.Extensions.Logging;

using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Tests.Encryption;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Encryption;
using Neba.TestFactory.TaxBandits;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.TaxBandits;

[IntegrationTest]
[Component("TaxReporting")]
public sealed class TaxBanditsReturnFilerLeakTests : IDisposable
{
    private const string Ssn = "523456789";

    private readonly TaxBanditsServer _server = new();

    public void Dispose() => _server.Dispose();

    private static async Task<CreateReturnsRequest> RequestAsync(TaxBanditsHarness harness, CancellationToken ct)
    {
        var sealedSsn = await harness.SealAsync(Ssn, ct);
        var hash = TestBowlerPii.Hash(Ssn);

        return new(TaxForm.Misc1099, 2026,
        [
            new NewReturn
            {
                Id = TaxReturnId.New(),
                BowlerId = BowlerId.New(),
                Draft = TaxReturnDraftInputFactory.Create(ssnHash: hash.Value),
                Delivery = DeliveryMethod.PostalOnly,
                Ssn = new TinSsn(sealedSsn, hash),
            },
        ]);
    }

    [Fact(DisplayName = "With a public key, the create request should carry a token and never the SSN")]
    public async Task CreateAsync_ShouldSendNoSsn_WhenTokenized()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        using var rsa = RSA.Create(2048);
        var settings = TaxBanditsSettingsFactory.Create(
            tinPublicKey: Convert.ToBase64String(rsa.ExportSubjectPublicKeyInfo()));
        await using var harness = new TaxBanditsHarness(_server, settings: settings);
        var request = await RequestAsync(harness, ct);
        var id = request.Returns[0].Id;
        _server.Token()
            .Tokenize(200, $$"""{"SuccessRecords":[{"SequenceId":"{{id}}","TINToken":"token-made-up"}]}""")
            .CreateSucceeds();

        // Act
        await harness.Filer.CreateAsync(request, ct);

        // Assert
        var secrets = SsnLeakAssertions.SecretsFor(Ssn);
        foreach (var sent in _server.Requests)
        {
            SsnLeakAssertions.ShouldHoldNone(sent.Body, secrets);
            SsnLeakAssertions.ShouldHoldNone(sent.Url, secrets);
        }

        _server.RequestsTo("/create").ShouldHaveSingleItem().Body!.ShouldContain("token-made-up");
    }

    [Theory(DisplayName = "Only a field name on the allow list should be kept from a vendor error")]
    [InlineData("TIN", "TIN", TestDisplayName = "Listed field")]
    [InlineData("zipcd", "ZipCd", TestDisplayName = "Listed field, other case")]
    [InlineData("Quillfeather", null, TestDisplayName = "A person's name")]
    [InlineData("523-45-6789", null, TestDisplayName = "An SSN")]
    public async Task CreateAsync_ShouldDropUnlistedField(string sent, string? kept)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await using var harness = new TaxBanditsHarness(_server);
        var request = await RequestAsync(harness, ct);
        var id = request.Returns[0].Id;
        _server.Token().Create(400,
            $$$"""{"Form1099Records":{"ErrorRecords":[{"SequenceId":"{{{id}}}","Errors":[{"Id":"F00-000001","Name":"{{{sent}}}"}]}]}}""");

        // Act
        var reply = await harness.Filer.CreateAsync(request, ct);

        // Assert
        var result = reply.For(id);
        result.Outcome.ShouldBe(FilerReturnOutcome.Refused);
        result.Error!.Code.ShouldBe("F00-000001");
        result.Error.Field.ShouldBe(kept);
    }

    [Theory(DisplayName = "No outcome of a create should log the SSN or ciphertext")]
    [InlineData(200, "not json", TestDisplayName = "Unreadable reply")]
    [InlineData(400, """{"Errors":[{"Id":"F00-000001","Message":"TIN 523-45-6789 is bad"}]}""", TestDisplayName = "Echoed SSN")]
    [InlineData(500, "523456789", TestDisplayName = "Server error")]
    public async Task CreateAsync_ShouldLogNoSsn(int status, string body)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        _server.Token().Create(status, body);
        await using var harness = new TaxBanditsHarness(_server);
        var request = await RequestAsync(harness, ct);

        // Act
        var reply = await harness.Filer.CreateAsync(request, ct);

        // Assert
        var secrets = SsnLeakAssertions.SecretsFor(Ssn, request.Returns[0].Ssn.Encrypted.Value);
        SsnLeakAssertions.ShouldHoldNone(harness.Logs.GetSnapshot(), secrets);
        SsnLeakAssertions.ShouldHoldNone($"{reply.Error}{string.Concat(reply.Returns)}", secrets);
    }
}
