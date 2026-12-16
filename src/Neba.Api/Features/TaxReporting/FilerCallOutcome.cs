namespace Neba.Api.Features.TaxReporting;

/// <summary>How a whole vendor request ended.</summary>
internal enum FilerCallOutcome
{
    /// <summary>The vendor answered. Read each return's result.</summary>
    Completed,

    /// <summary>Nothing left the API.</summary>
    NotSent,

    NoCredit,

    RateLimited,

    /// <summary>The vendor refused the whole request.</summary>
    Refused,

    /// <summary>No readable answer. The request may have taken effect.</summary>
    Unknown,
}
