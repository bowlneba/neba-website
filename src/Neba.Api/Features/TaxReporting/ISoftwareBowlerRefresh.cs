namespace Neba.Api.Features.TaxReporting;

/// <summary>
/// Reads one bowler from the Software again, so the recorded differences are current.
/// </summary>
internal interface ISoftwareBowlerRefresh
{
    void Queue(int legacyBowlerId);
}
