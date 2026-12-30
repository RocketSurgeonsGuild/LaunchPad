using Microsoft.CodeAnalysis;

namespace Rocket.Surgery.LaunchPad.Analyzers.Api.Core;

/// <summary>What the transport generators report about their hosts, in an output of its own: writing the servers needs no position.</summary>
internal static class HostDiagnostics
{
    /// <summary>What was wrong with the hosts when they were read.</summary>
    public static void Report(SourceProductionContext output, EquatableArray<HostReading> hosts)
    {
        foreach (var host in hosts) Report(output, host);
    }

    /// <summary>What was wrong with a host when it was read.</summary>
    public static void Report(SourceProductionContext output, HostReading host)
    {
        foreach (var diagnostic in host.Diagnostics) output.ReportDiagnostic(diagnostic.ToDiagnostic());
    }

    /// <summary>What was wrong with the hosts of an HTTP transport, and what is wrong between them and with their versions.</summary>
    public static void ReportHttp(SourceProductionContext output, EquatableArray<HostReading> hosts)
    {
        foreach (var host in hosts)
        {
            Report(output, host);
            if (!host.Host.HasMediator) continue;
            ReportUnmappedVersions(output, host);
            ReportDeprecatedWithoutVersioning(output, host);
        }

        ReportDuplicateRoutes(output, hosts);
    }

    // LPAD1024 for a host whose operations have versions that nothing maps.
    private static void ReportUnmappedVersions(SourceProductionContext output, HostReading reading)
    {
        var host = reading.Host;
        // A version in the path needs nothing; one in the query string needs Asp.Versioning.
        if (host.HasApiVersioning || !host.VersionInQueryString) return;
        foreach (var (operation, location) in reading.Operations)
        {
            if (ServerEmit.Version(host, operation) is { } version) output.ReportDiagnostic(DiagnosticInfo.Create(ApiDiagnostics.VersionNotMapped, location, operation.Name, version).ToDiagnostic());
        }
    }

    // LPAD1054 for each operation of a host whose request is [Deprecated], when the server can't send its headers.
    private static void ReportDeprecatedWithoutVersioning(SourceProductionContext output, HostReading reading)
    {
        if (reading.Host.WritesVersionHeaders) return;
        foreach (var (operation, location) in reading.Operations)
        {
            if (operation.DeprecatedOn is { }) output.ReportDiagnostic(DiagnosticInfo.Create(ApiDiagnostics.DeprecatedWithoutVersioning, location, reading.Host.Name, operation.Name).ToDiagnostic());
        }
    }

    // LPAD1008 for a verb and route two hosts have. Two operations of one host are found when it is read.
    private static void ReportDuplicateRoutes(SourceProductionContext output, EquatableArray<HostReading> hosts)
    {
        var routes = hosts.SelectMany(static h => h.Operations.Select(o => (h.Host, o.Operation, o.Location)))
                          .GroupBy(static x => (x.Operation.Verb, Route: "/" + x.Host.Route(x.Operation).ToLowerInvariant()))
                          .Where(static g => g.Select(static x => x.Host.Name).Distinct().Count() > 1);
        foreach (var route in routes)
        {
            var items = route.ToArray();
            output.ReportDiagnostic(
                DiagnosticInfo.Create(ApiDiagnostics.DuplicateRoute, items[1].Location, ServerEmit.Verb(route.Key.Verb), route.Key.Route, items[0].Host.Name, items[1].Host.Name).ToDiagnostic()
            );
        }
    }
}
