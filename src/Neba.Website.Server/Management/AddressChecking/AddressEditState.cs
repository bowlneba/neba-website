namespace Neba.Website.Server.Management.AddressChecking;

/// <summary>What an address form holds that a navigation would lose.</summary>
public enum AddressEditState
{
    /// <summary>Nothing to lose.</summary>
    Clean,

    /// <summary>A picked match, Keep what I typed or the checkbox, with no field edited.</summary>
    ChoiceOnly,

    /// <summary>A field was edited.</summary>
    TextEdited,
}
