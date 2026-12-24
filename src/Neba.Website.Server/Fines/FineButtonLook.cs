namespace Neba.Website.Server.Fines;

/// <summary>How a <see cref="FineButton"/> looks.</summary>
public enum FineButtonLook
{
    /// <summary>A plain text button.</summary>
    Link,

    /// <summary>The row's main action.</summary>
    Primary,

    /// <summary>A text button that removes something.</summary>
    Danger,
}
