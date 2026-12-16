using Neba.Api.TaxBandits;

namespace Neba.TestFactory.TaxBandits;

internal static class TaxBanditsSettingsFactory
{
    public const string ValidClientId = "test-client-id";
    public const string ValidClientSecret = "test-client-secret-made-up";
    public const string ValidUserToken = "test-user-token";
    public const string ValidReferenceId = "test-reference-id";
    public const string ValidEnvironment = "Sandbox";
    public const string ValidPayerBusinessId = "471409de-made-up-business";
    public const string ValidPayerContactFirstName = "Pat";
    public const string ValidPayerContactLastName = "Payer";
    public const string ValidPayerContactPhone = "8605550100";
    public const string ValidPayerContactEmail = "payer@example.com";

    public static TaxBanditsSettings Create(
        string? clientId = null,
        string? clientSecret = null,
        string? userToken = null,
        string? referenceId = null,
        string? environment = null,
        string? payerBusinessId = null,
        string? payerContactFirstName = null,
        string? payerContactLastName = null,
        string? payerContactPhone = null,
        string? payerContactEmail = null,
        string? tinPublicKey = null)
        => new()
        {
            ClientId = clientId ?? ValidClientId,
            ClientSecret = clientSecret ?? ValidClientSecret,
            UserToken = userToken ?? ValidUserToken,
            ReferenceId = referenceId ?? ValidReferenceId,
            Environment = environment ?? ValidEnvironment,
            PayerBusinessId = payerBusinessId ?? ValidPayerBusinessId,
            PayerContactFirstName = payerContactFirstName ?? ValidPayerContactFirstName,
            PayerContactLastName = payerContactLastName ?? ValidPayerContactLastName,
            PayerContactPhone = payerContactPhone ?? ValidPayerContactPhone,
            PayerContactEmail = payerContactEmail ?? ValidPayerContactEmail,
            TinPublicKey = tinPublicKey ?? string.Empty,
        };

    public static IReadOnlyCollection<TaxBanditsSettings> Bogus(int count, int? seed = null)
        => Bogus(count, SeededFaker.Create(seed));

    internal static IReadOnlyCollection<TaxBanditsSettings> Bogus(int count, Faker faker)
        => [.. Enumerable.Range(0, count).Select(_ => Create(
            faker.Random.AlphaNumeric(12),
            faker.Random.AlphaNumeric(32),
            faker.Random.AlphaNumeric(20),
            faker.Random.AlphaNumeric(12)))];
}