using Rocket.Surgery.LaunchPad.Analyzers.Core;

namespace Rocket.Surgery.LaunchPad.Analyzers.Hosts.Operations;

/// <summary>What the files of all operation hosts have in common.</summary>
internal static class HostFiles
{
    /// <summary>
    ///     A host's generated file with the obsolete warnings (CS0612, CS0618) turned off when one of its operations is deprecated, or carries
    ///     something obsolete, and those of the experimental members it fills: the server names them on purpose, and the application can't change
    ///     the file.
    /// </summary>
    public static string AllowObsolete<TOperation>(this string text, HostModel<TOperation> host)
        where TOperation : OperationModel, IEquatable<TOperation> =>
        text.Allow(host.Operations.SelectMany(static o => (RequestFilling?[])[o.InputFilling, o.Filling]).OfType<RequestFilling>().SelectMany(static f => f.Experimental).Distinct())
            .AllowObsolete(host.Operations.Any(o => o.IsDeprecated || o.NamesObsolete));
}
