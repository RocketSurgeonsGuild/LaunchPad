namespace Rocket.Surgery.LaunchPad.AspNetCore;

/// <summary>
///     A document for the viewer of <c>Rocket.Surgery.LaunchPad.Scalar</c> to list after the application's OpenAPI documents, which it finds
///     itself: an AsyncAPI document, for one.
/// </summary>
/// <remarks>
///     <para>
///         A package or an application registers one for each document, as a singleton
///         (<c>services.AddSingleton(new ApiDocument("internal events", "/asyncapi/internal.json"))</c>), and serves the document itself. It needs
///         no reference to the Scalar package: in an application without the viewer the registration does nothing.
///     </para>
///     <para>
///         The endpoint that serves the document is an operation of the application's OpenAPI documents unless it calls
///         <c>ExcludeFromDescription()</c>.
///     </para>
///     <para>
///         The viewer lists the documents in the order they were registered. It tells an OpenAPI document from an AsyncAPI one by its content,
///         so nothing here says which it is.
///     </para>
/// </remarks>
/// <param name="Title">
///     The document's name in the viewer's list. An OpenAPI document is listed by its name (<c>internal</c>, <c>public-v2</c>), so a document of
///     another kind with the same name needs a title that says what it is.
/// </param>
/// <param name="Url">
///     Where the document is served: a path from the root of the application (<c>/asyncapi/internal.json</c>), to which the viewer adds the path
///     base the application runs under, or an absolute <c>http</c> or <c>https</c> URL.
/// </param>
[PublicAPI]
public sealed record ApiDocument(string Title, [StringSyntax(StringSyntaxAttribute.Uri)] string Url);
