using Microsoft.Extensions.Options;

namespace Neba.Api.TaxBandits;

/// <summary>
/// Checks the TaxBandits settings at startup. Messages name the setting and never its value.
/// </summary>
internal sealed class TaxBanditsSettingsValidator(IHostEnvironment environment)
    : IValidateOptions<TaxBanditsSettings>
{
    public ValidateOptionsResult Validate(string? name, TaxBanditsSettings options)
    {
        (string Key, string Value)[] required =
        [
            (nameof(TaxBanditsSettings.ClientId), options.ClientId),
            (nameof(TaxBanditsSettings.ClientSecret), options.ClientSecret),
            (nameof(TaxBanditsSettings.UserToken), options.UserToken),
            (nameof(TaxBanditsSettings.ReferenceId), options.ReferenceId),
        ];

        List<string> failures =
        [
            .. required
                .Where(setting => string.IsNullOrWhiteSpace(setting.Value) || setting.Value.Any(char.IsWhiteSpace))
                .Select(setting => $"{TaxBanditsSettings.SectionName}:{setting.Key} is required and holds no spaces.")
        ];

        (string Key, string Value)[] unspaced =
        [
            (nameof(TaxBanditsSettings.PayerBusinessId), options.PayerBusinessId),
            (nameof(TaxBanditsSettings.PayerContactPhone), options.PayerContactPhone),
            (nameof(TaxBanditsSettings.PayerContactEmail), options.PayerContactEmail),
            (nameof(TaxBanditsSettings.TinPublicKey), options.TinPublicKey),
        ];

        failures.AddRange(unspaced
            .Where(setting => setting.Value.Any(char.IsWhiteSpace))
            .Select(setting => $"{TaxBanditsSettings.SectionName}:{setting.Key} holds no spaces."));

        // Names may hold spaces inside, but no line breaks and none at either end.
        (string Key, string Value)[] names =
        [
            (nameof(TaxBanditsSettings.PayerContactFirstName), options.PayerContactFirstName),
            (nameof(TaxBanditsSettings.PayerContactLastName), options.PayerContactLastName),
        ];

        failures.AddRange(names
            .Where(setting => setting.Value != setting.Value.Trim() || setting.Value.Any(char.IsControl))
            .Select(setting =>
                $"{TaxBanditsSettings.SectionName}:{setting.Key} holds no line breaks or outer spaces."));

        if (options.TinPublicKey.Length > 0 && !TaxBanditsTinTokenizer.IsUsableKey(options.TinPublicKey))
        {
            failures.Add($"{TaxBanditsSettings.SectionName}:TinPublicKey is not an RSA public key of 2048 bits or more.");
        }

        var hosts = TaxBanditsHosts.For(options.Environment);

        if (hosts is null)
        {
            failures.Add($"{TaxBanditsSettings.SectionName}:Environment must be Sandbox or Live.");
        }
        else if (hosts == TaxBanditsHosts.Live && environment.IsDevelopment())
        {
            failures.Add($"{TaxBanditsSettings.SectionName} Live is not allowed in Development.");
        }

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }
}