using System.Text.Json;
using System.Text.RegularExpressions;

namespace Scalar.Tests;

/// <summary>
///     What the page of the viewer hands to Scalar, read from its HTML.
/// </summary>
/// <param name="Path">The path of the viewer, which Scalar takes off the page's own address to find the path base.</param>
/// <param name="Documents">The documents the viewer lists, in its order. The first is open unless one says it is the default.</param>
internal sealed partial record ScalarViewer(string Path, IReadOnlyList<ScalarViewer.Document> Documents)
{
    /// <summary>
    ///     Opens the viewer.
    /// </summary>
    /// <param name="client">The client.</param>
    /// <param name="pathBase">The path base the application runs under.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    public static async Task<ScalarViewer> Open(HttpClient client, string pathBase = "", CancellationToken cancellationToken = default)
    {
        var page = await client.GetStringAsync(new Uri($"{pathBase}/scalar/", UriKind.Relative), cancellationToken);
        var arguments = Initialize().Match(page);
        using var configuration = JsonDocument.Parse(arguments.Groups["configuration"].Value);
        return new(
            Uri.UnescapeDataString(arguments.Groups["path"].Value),
            [
                .. configuration.RootElement.GetProperty("sources").EnumerateArray().Select(
                    source => new Document(
                        source.GetProperty("title").GetString()!,
                        source.GetProperty("url").GetString()!,
                        source.TryGetProperty("default", out var isDefault) && isDefault.GetBoolean()
                    )
                ),
            ]
        );
    }

    /// <summary>
    ///     The address the page fetches a document from, worked out as Scalar's <c>scalar.aspnetcore.js</c> does: relative to the page's own
    ///     address without the path of the viewer, which leaves the path base.
    /// </summary>
    /// <param name="page">The address of the page.</param>
    /// <param name="document">The document.</param>
    public Uri Resolve(Uri page, Document document) => new(new Uri(page, page.AbsolutePath[..^Path.Length] + "/"), document.Url);

    // initialize('%2Fscalar%2F', false, { ... }, '')
    [GeneratedRegex(@"initialize\(\s*'(?<path>[^']*)',\s*(true|false),\s*(?<configuration>\{.*\}),\s*'[^']*'\)", RegexOptions.Singleline | RegexOptions.ExplicitCapture)]
    private static partial Regex Initialize();

    /// <summary>
    ///     A document the viewer lists.
    /// </summary>
    /// <param name="Title">Its name in the list.</param>
    /// <param name="Url">The URL it is fetched from, relative to the root of the application.</param>
    /// <param name="IsDefault">Whether it says it is the one to open first.</param>
    internal sealed record Document(string Title, string Url, bool IsDefault = false);
}
