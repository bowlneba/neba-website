using ErrorOr;

using Neba.Api.Domain;

namespace Neba.Api.Features.Fines.Domain;

/// <summary>An entry in the list of fines: something a bowler can be fined for.</summary>
public sealed class FineTemplate : AggregateRoot
{
    private FineTemplate() { }

    /// <summary>The template's ID.</summary>
    public FineTemplateId Id { get; private init; }

    /// <summary>What staff pick it by.</summary>
    public string Name { get; private set; } = string.Empty;

    /// <summary>What the bowler did.</summary>
    public string Description { get; private set; } = string.Empty;

    /// <summary>What a bowler fine starts at. Changing it leaves fines already given alone.</summary>
    public decimal DefaultAmount { get; private set; }

    /// <summary>A retired fine stays on record and cannot be given.</summary>
    public bool IsRetired { get; private set; }

    /// <summary>Row version; a save over someone else's change is refused.</summary>
    public uint Version { get; internal set; }

    /// <summary>Adds a fine to the list.</summary>
    public static ErrorOr<FineTemplate> Create(string name, string description, decimal defaultAmount)
    {
        var template = new FineTemplate { Id = FineTemplateId.New() };
        var updated = template.Update(name, description, defaultAmount, isRetired: false);

        return updated.IsError ? updated.Errors : template;
    }

    /// <summary>Changes the entry, retiring it or bringing it back.</summary>
    public ErrorOr<Updated> Update(string name, string description, decimal defaultAmount, bool isRetired)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return FineTemplateErrors.NameRequired;
        }

        if (string.IsNullOrWhiteSpace(description))
        {
            return FineTemplateErrors.DescriptionRequired;
        }

        if (!FineAmount.IsValid(defaultAmount))
        {
            return FineTemplateErrors.DefaultAmountInvalid;
        }

        Name = name.Trim();
        Description = description.Trim();
        DefaultAmount = defaultAmount;
        IsRetired = isRetired;

        return Result.Updated;
    }

    /// <summary>A fine that has been given can be retired, not deleted.</summary>
    public static ErrorOr<Success> EnsureCanDelete(bool hasBeenGiven)
        => hasBeenGiven ? FineTemplateErrors.HasBeenGiven : Result.Success;
}
