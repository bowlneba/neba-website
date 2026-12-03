using AngleSharp.Dom;

using Bunit;

using Microsoft.AspNetCore.Components;

namespace Neba.Website.Tests.Management;

/// <summary>The gestures both address forms share.</summary>
internal static class AddressPageActions
{
    public static Task LookUpAsync<T>(IRenderedComponent<T> cut)
        where T : IComponent
        => cut.Find("form").SubmitAsync();

    public static Task PickMatchAsync<T>(IRenderedComponent<T> cut, int index = 0)
        where T : IComponent
        => cut.FindAll(".mgmt-match input[type=radio]")[index].ChangeAsync(new ChangeEventArgs { Value = true });

    public static Task KeepTypedAsync<T>(IRenderedComponent<T> cut)
        where T : IComponent
        => cut.Find("input[type=radio][value=typed]").ChangeAsync(new ChangeEventArgs { Value = true });

    public static IElement Button<T>(IRenderedComponent<T> cut, string text)
        where T : IComponent
        => cut.FindAll("button").Single(button => button.TextContent.Trim() == text);

    public static Task ClickAsync<T>(IRenderedComponent<T> cut, string text)
        where T : IComponent
        => Button(cut, text).ClickAsync(new());
}
