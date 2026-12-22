using Neba.Api.Contracts.OilPatterns;

namespace Neba.Website.Server.Tournaments;

/// <summary>Carries Kegel warnings from the add page to the new pattern's page, once.</summary>
internal sealed class OilPatternWarningHandoff
{
    private (string Id, IReadOnlyCollection<OilPatternKegelWarningResponse> Warnings)? _held;

    public void Hold(string oilPatternId, IReadOnlyCollection<OilPatternKegelWarningResponse> warnings)
        => _held = (oilPatternId, warnings);

    public IReadOnlyCollection<OilPatternKegelWarningResponse> Take(string oilPatternId)
    {
        if (_held is not { } held || held.Id != oilPatternId)
        {
            return [];
        }

        _held = null;
        return held.Warnings;
    }
}
