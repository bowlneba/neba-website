using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace Neba.Api.TaxBandits;

internal static class TaxBanditsConfiguration
{
    extension(WebApplicationBuilder builder)
    {
        public WebApplicationBuilder AddTaxBandits()
        {
            ArgumentNullException.ThrowIfNull(builder);

            builder.Services.TryAddEnumerable(
                ServiceDescriptor.Singleton<IValidateOptions<TaxBanditsSettings>, TaxBanditsSettingsValidator>());

            builder.Services
                .AddOptions<TaxBanditsSettings>()
                .Bind(builder.Configuration.GetSection(TaxBanditsSettings.SectionName))
                .ValidateOnStart();

            return builder;
        }
    }
}
