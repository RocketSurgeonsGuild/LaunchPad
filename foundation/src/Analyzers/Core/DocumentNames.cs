namespace Rocket.Surgery.LaunchPad.Analyzers.Core;

/// <summary>Who an operation or event is for, as <c>ApiAudience</c> says, in the same order.</summary>
internal enum OperationAudience
{
    Internal = 0,
    Private = 1,
    Public = 2,
}

/// <summary>The names of the documents that describe an application's operations (OpenAPI) and events (AsyncAPI), which are the same (ADR-0018).</summary>
internal static class DocumentNames
{
    /// <summary>The document of an audience and version: <c>public-v2</c>, or <c>internal</c> without a version.</summary>
    public static string For(OperationAudience audience, string? version)
    {
        var name = audience switch
        {
            OperationAudience.Internal => "internal",
            OperationAudience.Private => "private",
            OperationAudience.Public => "public",
            _ => "internal",
        };
        return version is { Length: > 0 } ? name + "-" + RouteText.VersionSegment(version) : name;
    }
}
