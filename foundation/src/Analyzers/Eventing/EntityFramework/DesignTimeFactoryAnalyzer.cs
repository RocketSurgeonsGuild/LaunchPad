using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Rocket.Surgery.LaunchPad.Analyzers.Core;

namespace Rocket.Surgery.LaunchPad.Analyzers.Eventing.EntityFramework;

/// <summary>
///     Reports LPAD5001 for an <c>IDesignTimeDbContextFactory</c> that makes a DbContext without the application's joints, when they would change
///     it. A factory in a library, whose own build doesn't know the application, is reported on the event host whose outbox or inbox it leaves out.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class DesignTimeFactoryAnalyzer : DiagnosticAnalyzer
{
    /// <summary>The metadata name of the DbContext, for the fix that adds the outbox to its model: where a factory can't apply the joints.</summary>
    internal const string DbContextProperty = "DbContext";

    /// <summary>The <see cref="EventTables" /> that fix adds.</summary>
    internal const string AddTablesProperty = "AddTables";

    /// <summary>What <see cref="DesignTimeFactoryRemoval" /> says, for the fix that removes the factory.</summary>
    internal const string RemovalProperty = "Removal";

    public static readonly DiagnosticDescriptor FactoryWithoutJoints = new(
        "LPAD5001",
        "Design-time factory leaves out the application's joints",
        "{0} makes {1} without the application's joints, so its migrations don't have {2}; {3}",
        "LaunchPad.EntityFramework",
        DiagnosticSeverity.Warning,
        true,
        "dotnet ef takes a DbContext from the application, with everything its joints configure, unless there is an IDesignTimeDbContextFactory for it. A factory that is needed makes the options with a JointDbContextOptionsBuilder, which applies the joints.",
        helpLinkUri: HelpLinks.Of("LPAD5001")
    );

    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } = [FactoryWithoutJoints];

    /// <inheritdoc />
    public override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.RegisterSymbolAction(Analyze, SymbolKind.NamedType);
    }

    private static void Analyze(SymbolAnalysisContext context)
    {
        var type = (INamedTypeSymbol)context.Symbol;
        if (EventNames.EventHost(type) is { }) ReportReferencedFactory(context, type);
        ReportFactory(context, type);
    }

    // A factory of the project is reported itself, whichever project its DbContext is in.
    private static void ReportFactory(SymbolAnalysisContext context, INamedTypeSymbol type)
    {
        var (compilation, cancellationToken) = (context.Compilation, context.CancellationToken);
        foreach (var dbContext in DesignTimeFactoryReader.Contexts(type, compilation))
        {
            if (DesignTimeFactoryReader.AppliesTheJoints(type, compilation, cancellationToken)) return;
            string[] leftOut = [.. DesignTimeFactoryReader.LeftOut(dbContext, compilation, cancellationToken)];
            if (leftOut.Length == 0) continue;

            var properties = ImmutableDictionary<string, string?>.Empty;
            string advice;
            if (!DesignTimeFactoryReader.HasJointBuilder(compilation))
            {
                var tables = DesignTimeFactoryReader.MissingTables(dbContext, compilation, cancellationToken);
                advice = Library(dbContext, tables);
                if (SymbolEqualityComparer.Default.Equals(dbContext.ContainingAssembly, compilation.Assembly)) properties = properties.Add(DbContextProperty, dbContext.MetadataName()).Add(AddTablesProperty, $"{tables}");
            }
            else
            {
                advice = $"make its options with new {DesignTimeFactoryReader.JointBuilder}<{dbContext.Name}>(args)";
                if (DesignTimeFactoryRemoval.Read(type, dbContext, compilation, cancellationToken) is { } removal)
                {
                    properties = properties.Add(RemovalProperty, removal);
                    advice = $"remove it, since dotnet ef takes {dbContext.Name} from the application, or {advice}";
                }
            }

            context.ReportDiagnostic(Diagnostic.Create(FactoryWithoutJoints, type.Locations.FirstOrDefault(), properties, type.Name, dbContext.Name, string.Join(" and ", leftOut), advice));
        }
    }

    // The build of a library with the DbContext and its factory knows of no event host, so the host's own build reports it, on the host.
    private static void ReportReferencedFactory(SymbolAnalysisContext context, INamedTypeSymbol host)
    {
        var compilation = context.Compilation;
        if (EventHostReader.EventsContext(host, compilation, context.CancellationToken) is not var (dbContext, hostTables)
         || SymbolEqualityComparer.Default.Equals(dbContext.ContainingAssembly, compilation.Assembly)
         || compilation.GetTypeByMetadataName(DesignTimeFactoryReader.DbContext) is not { } entityFramework
         || DesignTimeFactoryReader.LeftOut(dbContext, hostTables, compilation, context.CancellationToken) is not ( not EventTables.None and var tables ))
        {
            return;
        }

        var factory = EventHostReader.EntityFrameworkAssemblies(compilation, entityFramework)
                                     .SelectMany(a => AssemblyTypes.Of(a, context.CancellationToken))
                                     .FirstOrDefault(t => DesignTimeFactoryReader.Contexts(t, compilation).Contains(dbContext, SymbolEqualityComparer.Default));
        if (factory is null) return;
        context.ReportDiagnostic(Diagnostic.Create(FactoryWithoutJoints, host.Locations.FirstOrDefault(), factory.ToDisplayString(), dbContext.Name, $"{DesignTimeFactoryReader.Describe(tables)} of {host.Name}", Library(dbContext, tables)));
    }

    // A library doesn't know the joints of the applications that use it.
    private static string Library(INamedTypeSymbol dbContext, EventTables tables) =>
        ( tables is EventTables.None ? "" : $"call modelBuilder.{DesignTimeFactoryReader.AddTables(tables)} in the OnModelCreating of {dbContext.Name}, or " ) + "have a factory in the application apply the joints";
}
