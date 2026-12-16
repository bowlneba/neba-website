using System.Diagnostics.CodeAnalysis;

namespace Neba.Website.Server.Management.TaxReporting.Filing;

/// <summary>The page's three numbered stages.</summary>
[SuppressMessage("Design", "CA1008:Enums should have zero value", Justification = "Values are the numbers on the tabs.")]
public enum FilingStage
{
    /// <summary>Who can be prepared, is blocked or is left out.</summary>
    Prepare = 1,

    /// <summary>Drafts, not sent.</summary>
    CheckAndFile = 2,

    /// <summary>Sent returns.</summary>
    FollowUp = 3,
}
