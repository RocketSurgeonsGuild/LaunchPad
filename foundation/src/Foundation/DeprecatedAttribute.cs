namespace Rocket.Surgery.LaunchPad.Foundation;

/// <summary>
///     The dates of a deprecated operation: on an <c>[Obsolete]</c> request, the generated HTTP servers send its <c>Deprecation</c> header, and
///     its <c>Sunset</c> and <c>Link</c> headers when they are given, in place of the policies of its API version. The OpenAPI document states
///     them as <c>x-deprecation-date</c>, <c>x-sunset-date</c> and the operation's <c>externalDocs</c>. On an <c>[Obsolete]</c> event, the
///     AsyncAPI document states them the same way.
/// </summary>
/// <remarks>
///     Each date is a day, <c>yyyy-MM-dd</c>, read as midnight UTC. The request must also be <c>[Obsolete]</c> (LPAD1052), the dates must parse
///     and the sunset may not come before the deprecation (LPAD1053). The headers need Asp.Versioning.Http (LPAD1054).
/// </remarks>
/// <remarks>Deprecates the operation of the request from <paramref name="date" />.</remarks>
/// <param name="date">The day the operation is deprecated from, <c>yyyy-MM-dd</c>, at midnight UTC.</param>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct, Inherited = false)]
[PublicAPI]
public sealed class DeprecatedAttribute(string date) : Attribute
{

    /// <summary>The day the operation is deprecated from, <c>yyyy-MM-dd</c>, at midnight UTC.</summary>
    public string Date { get; } = date;

    /// <summary>The day the operation stops answering, <c>yyyy-MM-dd</c>, at midnight UTC; none when it isn't known yet.</summary>
    public string? Sunset { get; set; }

    /// <summary>Where a caller reads about the deprecation and what replaces the operation.</summary>
    public string? Link { get; set; }
}
