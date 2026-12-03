using Microsoft.Extensions.Options;

using Neba.Api.Features.Bowlers;

namespace Neba.Api.Legacy;

internal sealed class LegacySoftwareAddressWriteBack(IOptions<LegacySettings> settings)
    : ISoftwareAddressWriteBack
{
    public bool IsEnabled => settings.Value.CanWrite;
}
