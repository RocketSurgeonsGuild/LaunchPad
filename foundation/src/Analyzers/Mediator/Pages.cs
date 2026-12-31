using Microsoft.CodeAnalysis;
using Rocket.Surgery.LaunchPad.Analyzers.Api.Core;

namespace Rocket.Surgery.LaunchPad.Analyzers.Mediator;

/// <summary>The page shape of a response: none, Foundation's <c>CursorPage&lt;T&gt;</c> or its <c>OffsetPage&lt;T&gt;</c>.</summary>
internal enum PageKind
{
    None,
    Cursor,
    Offset,
}

/// <summary>The one place that knows whether a response is a page of a list.</summary>
internal static class Pages
{
    private const string CursorPage = "Rocket.Surgery.LaunchPad.Foundation.CursorPage`1";
    private const string OffsetPage = "Rocket.Surgery.LaunchPad.Foundation.OffsetPage`1";

    public static PageKind KindOf(ITypeSymbol? response) =>
        response.Is(CursorPage) ? PageKind.Cursor : response.Is(OffsetPage) ? PageKind.Offset : PageKind.None;

    /// <summary>The type of a page's items, or null when the type isn't a page.</summary>
    public static ITypeSymbol? ItemOf(ITypeSymbol? response) => KindOf(response) is PageKind.None ? null : ( (INamedTypeSymbol)response! ).TypeArguments[0];
}
