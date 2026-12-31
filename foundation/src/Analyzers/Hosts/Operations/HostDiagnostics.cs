using Microsoft.CodeAnalysis;

namespace Rocket.Surgery.LaunchPad.Analyzers.Hosts.Operations;

/// <summary>What the transport generators report about their hosts, in an output of its own: writing the servers needs no position.</summary>
internal static class HostDiagnostics
{
    /// <summary>What was wrong with the hosts when they were read.</summary>
    public static void Report<THost>(SourceProductionContext output, EquatableArray<HostReading<THost>> hosts)
        where THost : HostModel, IEquatable<THost>
    {
        foreach (var host in hosts) Report(output, host);
    }

    /// <summary>What was wrong with a host when it was read.</summary>
    public static void Report<THost>(SourceProductionContext output, HostReading<THost> host)
        where THost : HostModel, IEquatable<THost>
    {
        foreach (var diagnostic in host.Diagnostics) output.ReportDiagnostic(diagnostic.ToDiagnostic());
    }
}
