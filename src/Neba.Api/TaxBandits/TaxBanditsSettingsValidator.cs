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
