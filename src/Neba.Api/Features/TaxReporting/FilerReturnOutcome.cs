namespace Neba.Api.Features.TaxReporting;

/// <summary>How a request ended for one return.</summary>
internal enum FilerReturnOutcome
{
    Done,
    Refused,
    AlreadyTransmitted,

    /// <summary>Try again later.</summary>
    NotYetAllowed,

    /// <summary>The reply did not name this return.</summary>
    Unknown,
}
