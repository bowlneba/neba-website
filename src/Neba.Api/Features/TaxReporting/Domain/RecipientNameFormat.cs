namespace Neba.Api.Features.TaxReporting.Domain;

/// <summary>A legal name written the way the filer takes it, or why it cannot be.</summary>
internal sealed record RecipientNameFormat
{
    private RecipientNameFormat()
    {
    }

    public RecipientName? Name { get; private init; }

    public FilingBlockReason? Problem { get; private init; }

    public static RecipientNameFormat Formatted(RecipientName name)
    {
        ArgumentNullException.ThrowIfNull(name);

        return new() { Name = name };
    }

    public static RecipientNameFormat TooLong { get; } = new() { Problem = FilingBlockReason.NameTooLong };

    public static RecipientNameFormat NotSendable { get; } = new() { Problem = FilingBlockReason.NameNotSendable };

    public override string ToString() => "[REDACTED]";
}
