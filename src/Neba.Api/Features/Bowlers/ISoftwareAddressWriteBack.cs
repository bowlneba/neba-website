namespace Neba.Api.Features.Bowlers;

/// <summary>
/// Whether verified addresses can be sent to the organization management software. Implemented in <c>Legacy</c>;
/// removed at Software sunset.
/// </summary>
internal interface ISoftwareAddressWriteBack
{
    bool IsEnabled { get; }
}
