namespace Neba.Api.Features.Series.Domain;

/// <summary>Whether a change may reset what is already Official.</summary>
public enum OfficialReset
{
    /// <summary>Refuse the change and ask for confirmation.</summary>
    Refuse,

    /// <summary>The admin confirmed the reset.</summary>
    Confirmed,
}