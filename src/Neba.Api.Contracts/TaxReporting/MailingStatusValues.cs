namespace Neba.Api.Contracts.TaxReporting;

/// <summary>Where the mailed copy stands.</summary>
public static class MailingStatusValues
{
    /// <summary>Not ordered.</summary>
    public const string Created = "created";

    /// <summary>Mailing has started.</summary>
    public const string Initiated = "initiated";

    /// <summary>Every value.</summary>
    public static IReadOnlyCollection<string> All { get; } = [Created, Initiated];
}
