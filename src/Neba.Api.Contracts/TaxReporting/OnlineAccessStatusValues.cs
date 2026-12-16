namespace Neba.Api.Contracts.TaxReporting;

/// <summary>Where the emailed copy stands.</summary>
public static class OnlineAccessStatusValues
{
    /// <summary>Not sent.</summary>
    public const string Created = "created";

    /// <summary>Ordered.</summary>
    public const string Ordered = "ordered";

    /// <summary>The email was sent.</summary>
    public const string EmailSent = "emailSent";

    /// <summary>Every value.</summary>
    public static IReadOnlyCollection<string> All { get; } = [Created, Ordered, EmailSent];
}
