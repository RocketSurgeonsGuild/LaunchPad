using System.Collections.Immutable;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;

using Rocket.Surgery.LaunchPad.Analyzers.EntityFramework;

namespace Generators.Eventing.Tests;

/// <summary>
///     LPAD5001 in an application: when it warns about an <c>IDesignTimeDbContextFactory</c>, and which fixes it offers. Removing the factory deletes
///     the user's code, so it is offered only where the application is seen to give Entity Framework Core's tools the same DbContext. The harness of
///     the other tests compiles libraries only, so this builds the application's workspace itself.
/// </summary>
public class DesignTimeFactoryFixTests() : GeneratorTest()
{
    private const string Remove = "Remove the factory";
    private const string RemoveOtherDatabase = "Remove the factory (dotnet ef then uses the application's database)";
    private const string Apply = "Apply the application's joints in the design-time factory";

    private const string Options = "options => options.UseNpgsql(\"Host=launch\", npgsql => npgsql.MigrationsAssembly(\"Launch\").EnableRetryOnFailure(3)).EnableDetailedErrors()";
    private const string Program = $"var builder = WebApplication.CreateBuilder(args); builder.Services.AddDbContext<LaunchContext>({Options}); await using var app = await builder.ConfigureDovetail(); app.Run();";
    private const string PlainProgram = "var builder = WebApplication.CreateBuilder(args); await using var app = await builder.ConfigureDovetail(); app.Run();";

    private const string Context = "public class LaunchContext(DbContextOptions<LaunchContext> options) : DbContext(options) { public DbSet<Launch> Launches => Set<Launch>(); } public class Launch { public int Id { get; set; } public List<Crew> Crew { get; } = []; } public class Crew { public int Id { get; set; } public CrewName? Name { get; set; } } public readonly record struct CrewName : Rocket.Surgery.LaunchPad.Primitives.IDomainPrimitive<CrewName>;";

    private static string Factory(string body) =>
        $$"""
        public class LaunchContextFactory : IDesignTimeDbContextFactory<LaunchContext>
        {
            public LaunchContext CreateDbContext(string[] args) {{body}}
        }
        """;

    private static readonly string Plain = Factory("=> new(new DbContextOptionsBuilder<LaunchContext>().UseNpgsql(\"Host=launch\").Options);");

    [Test]
    public async Task Should_Not_Report_An_Application_Whose_Joints_Do_Nothing_To_The_Context()
    {
        await ( await Fixes(new() { Context = "public class LaunchContext(DbContextOptions<LaunchContext> options) : DbContext(options) { public DbSet<Launch> Launches => Set<Launch>(); } public class Launch { public int Id { get; set; } }" }) ).Should().BeNull();
        // Without the joint of Primitives.
        await ( await Fixes(new() { HasPrimitives = false }) ).Should().BeNull();
        // A DbContext that calls what the joint does itself.
        await ( await Fixes(new() { Context = Context.Replace("{ public DbSet<Launch>", "{ protected override void ConfigureConventions(ModelConfigurationBuilder builder) => Rocket.Surgery.LaunchPad.Primitives.Generated.LaunchPadPrimitivesEntityFramework.ConfigureDomainPrimitives(builder); public DbSet<Launch>", StringComparison.Ordinal) }) ).Should().BeNull();
        // A factory that applies the joints.
        await ( await Fixes(new() { Factory = Factory("=> new(new Rocket.Surgery.LaunchPad.EntityFramework.JointDbContextOptionsBuilder<LaunchContext>(args).UseNpgsql(\"Host=design\").Options);") }) ).Should().BeNull();
    }

    [Test]
    public async Task Should_Say_What_The_Joints_Would_Add()
    {
        var result = await Fixes(
            new()
            {
                More = """
                    [EventHost(EventTransport.AzureServiceBus)] [Sends<string>] public static partial class LaunchEvents;
                    [DovetailExport] internal sealed class LaunchJoint : IServiceJoint
                    {
                        public void Register(IDovetailContext context, IServiceCollection services) => services.ConfigureDbContext<LaunchContext>(options => options.EnableDetailedErrors());
                    }
                    """,
            }
        );

        await result!.Message.Should().BeEqualTo(
            "LaunchContextFactory makes LaunchContext without the application's joints, so its migrations don't have the outbox of LaunchEvents and the mapping of its domain primitives and what LaunchJoint configures; "
          + "remove it, since dotnet ef takes LaunchContext from the application, or make its options with new JointDbContextOptionsBuilder<LaunchContext>(args)"
        );
    }

    [Test]
    // The registration in Program.cs, in a method it calls, and in a joint.
    [Arguments(Program, "")]
    [Arguments("var builder = WebApplication.CreateBuilder(args); Database.Add(builder.Services); await using var app = await builder.ConfigureDovetail(); app.Run();", $"public static class Database {{ public static void Add(IServiceCollection services) {{ ArgumentNullException.ThrowIfNull(services); services.AddDbContextPool<LaunchContext>({Options}); }} }}")]
    [Arguments(PlainProgram, $"[DovetailExport, LiveJoint] public class DataJoint : IServiceJoint {{ public void Register(IDovetailContext context, IServiceCollection services) => services.AddDbContextFactory<LaunchContext>({Options}); }}")]
    public async Task Should_Offer_To_Remove_A_Factory_The_Application_Makes_Needless(string program, string more)
    {
        var result = await Fixes(new() { Program = program, More = more });

        await result!.Titles.Should().BeEquivalentTo([Remove, Apply], CollectionOrdering.Matching);
    }

    [Test]
    // Settings the registration has too.
    [Arguments("=> new(new DbContextOptionsBuilder<LaunchContext>().UseNpgsql(\"Host=launch\", x => x.MigrationsAssembly(\"Launch\")).Options);", Remove)]
    [Arguments("{ var options = new DbContextOptionsBuilder<LaunchContext>(); options.EnableDetailedErrors(); options.UseNpgsql(\"Host=launch\"); return new LaunchContext(options.Options); }", Remove)]
    // Another database, or one that can't be compared: the title says what changes.
    [Arguments("=> new(new DbContextOptionsBuilder<LaunchContext>().UseNpgsql(\"Host=design\").Options);", RemoveOtherDatabase)]
    [Arguments("{ var configuration = new ConfigurationBuilder().AddEnvironmentVariables().Build(); return new(new DbContextOptionsBuilder<LaunchContext>().UseNpgsql(configuration.GetConnectionString(\"Launch\")).Options); }", RemoveOtherDatabase)]
    // No database at all, so dotnet ef database update had nothing to change.
    [Arguments("=> new(new DbContextOptionsBuilder<LaunchContext>().UseNpgsql().Options);", RemoveOtherDatabase)]
    [Arguments("=> new(new DbContextOptionsBuilder<LaunchContext>().Options);", RemoveOtherDatabase)]
    public async Task Should_Say_Whether_The_Database_Changes(string body, string title)
    {
        var result = await Fixes(new() { Factory = Factory(body) });

        await result!.Titles.Should().BeEquivalentTo([title, Apply], CollectionOrdering.Matching);
    }

    [Test]
    // Something the registration doesn't set: a migrations assembly, another one, another provider, any other option.
    [Arguments("=> new(new DbContextOptionsBuilder<LaunchContext>().UseNpgsql(\"Host=launch\", x => x.MigrationsHistoryTable(\"History\")).Options);")]
    [Arguments("=> new(new DbContextOptionsBuilder<LaunchContext>().UseNpgsql(\"Host=launch\", x => x.MigrationsAssembly(\"Other\")).Options);")]
    [Arguments("=> new(new DbContextOptionsBuilder<LaunchContext>().UseSqlite(\"Host=launch\").Options);")]
    [Arguments("=> new(new DbContextOptionsBuilder<LaunchContext>().UseNpgsql(\"Host=launch\").EnableDetailedErrors(false).Options);")]
    [Arguments("{ var assembly = \"Launch\"; return new(new DbContextOptionsBuilder<LaunchContext>().UseNpgsql(\"Host=launch\", x => x.MigrationsAssembly(assembly + args)).Options); }")]
    // Its arguments, a condition, and something it does with the DbContext.
    [Arguments("=> new(new DbContextOptionsBuilder<LaunchContext>().UseNpgsql(args[0]).Options);")]
    [Arguments("{ var options = new DbContextOptionsBuilder<LaunchContext>(); if (Environment.ProcessorCount > 1) options.EnableDetailedErrors(); options.UseNpgsql(\"Host=launch\"); return new(options.Options); }")]
    [Arguments("{ var context = new LaunchContext(new DbContextOptionsBuilder<LaunchContext>().UseNpgsql(\"Host=launch\").Options); context.Database.SetCommandTimeout(60); return context; }")]
    [Arguments("{ Console.WriteLine(\"design\"); return new(new DbContextOptionsBuilder<LaunchContext>().UseNpgsql(\"Host=launch\").Options); }")]
    public async Task Should_Not_Offer_To_Remove_A_Factory_That_Says_Something_Of_Its_Own(string body)
    {
        var result = await Fixes(new() { Factory = Factory(body) });

        await result!.Titles.Should().BeEquivalentTo([Apply]);
        await result.Message.Should().NotContain("remove it");
    }

    [Test]
    // Not registered, registered twice, only sometimes, or not to be seen; and joints the program doesn't apply.
    [Arguments(PlainProgram, "")]
    [Arguments($"{Program} builder.Services.AddDbContext<LaunchContext>({Options});", "")]
    [Arguments($"var builder = WebApplication.CreateBuilder(args); if (args.Length == 0) builder.Services.AddDbContext<LaunchContext>({Options}); await using var app = await builder.ConfigureDovetail(); app.Run();", "")]
    [Arguments($"var builder = WebApplication.CreateBuilder(args); if (args.Length == 0) return; builder.Services.AddDbContext<LaunchContext>({Options}); await using var app = await builder.ConfigureDovetail(); app.Run();", "")]
    [Arguments($"var builder = WebApplication.CreateBuilder(args); builder.Services.AddDbContext<LaunchContext>({Options}); await using var app = builder.Build(); app.Run();", "")]
    [Arguments("Action<DbContextOptionsBuilder> options = _ => { }; var builder = WebApplication.CreateBuilder(args); builder.Services.AddDbContext<LaunchContext>(options); await using var app = await builder.ConfigureDovetail(); app.Run();", "")]
    [Arguments(PlainProgram, $"[DovetailExport, UnitTestJoint] public class DataJoint : IServiceJoint {{ public void Register(IDovetailContext context, IServiceCollection services) => services.AddDbContext<LaunchContext>({Options}); }}")]
    [Arguments(PlainProgram, $"public class Unused {{ public void Register(IServiceCollection services) => services.AddDbContext<LaunchContext>({Options}); }}")]
    // The registration has the factory's provider only sometimes.
    [Arguments("var builder = WebApplication.CreateBuilder(args); builder.Services.AddDbContext<LaunchContext>(options => { if (args.Length == 0) options.UseNpgsql(\"Host=launch\"); else options.UseSqlite(\"Data Source=launch\"); }); await using var app = await builder.ConfigureDovetail(); app.Run();", "")]
    [Arguments("var builder = WebApplication.CreateBuilder(args); builder.Services.AddDbContext<LaunchContext>(options => { if (args.Length == 0) return; options.UseNpgsql(\"Host=launch\"); }); await using var app = await builder.ConfigureDovetail(); app.Run();", "")]
    // Something uses the factory.
    [Arguments(Program, "public static class Seed { public static LaunchContext Context() => new LaunchContextFactory().CreateDbContext([]); }")]
    public async Task Should_Not_Offer_To_Remove_A_Factory_The_Application_May_Need(string program, string more)
    {
        var result = await Fixes(new() { Program = program, More = more });

        await result!.Titles.Should().BeEquivalentTo([Apply]);
    }

    // An application that only makes migrations: the DbContext and its registration are elsewhere.
    [Test]
    public async Task Should_Only_Apply_The_Joints_In_A_Migrations_Project()
    {
        var result = await Fixes(new() { Program = PlainProgram });

        await result!.Titles.Should().BeEquivalentTo([Apply]);
        await result.Message.Should().NotContain("remove it");
    }

    // The outbox or the inbox of an event host in a library, whose joint the application applies. The code the generator writes for the host uses
    // the package of its direction, and not the one both share.
    [Test]
    [Arguments("[Sends<string>]", "Producers.EntityFramework.OutboxServiceCollectionExtensions", "outbox")]
    [Arguments("[Receives<string>]", "Consumers.EntityFramework.InboxServiceCollectionExtensions", "inbox")]
    public async Task Should_Report_A_Factory_That_Leaves_Out_The_Tables_Of_A_Referenced_Event_Host(string listing, string used, string missing)
    {
        var library = "public class LaunchContext(DbContextOptions<LaunchContext> options) : DbContext(options); [EventHost(EventTransport.AzureServiceBus)] " + listing + " public static partial class LaunchEvents { static partial void Register(); static partial void Register() => typeof(Rocket.Surgery.LaunchPad.Events." + used + ").ToString(); }";
        var result = await Fixes(new() { Context = "", Library = library });

        await result!.Message.Should().Contain($"don't have the {missing} of LaunchEvents;");
        await result.Titles.Should().BeEquivalentTo([Remove, Apply], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Should_Be_Silent_In_A_Library_About_Domain_Primitives() =>
        await ( await Fixes(new() { IsLibrary = true }) ).Should().BeNull();

    [Test]
    public async Task Should_Remove_The_File_Of_A_Factory_That_Is_Alone_In_It()
    {
        var result = await Fixes(new());

        var changed = await result!.Apply(Remove);
        await changed.Keys.Should().NotContain("Factory.cs");
        await changed["Application.cs"].Should().BeEqualTo(result.Before["Application.cs"]);
    }

    [Test]
    public async Task Should_Leave_The_Rest_Of_The_File_Alone()
    {
        const string before = "// What makes the launches.\npublic class First   { }\n\n";
        const string after = "\n\n// Unrelated.\npublic class   Last { }\n";
        var result = await Fixes(new() { Factory = $"{before}/// <summary>For dotnet ef.</summary>\n{Plain}{after}" });

        var changed = await result!.Apply(Remove);
        await changed["Factory.cs"].Should().BeEqualTo(Usings + before + after.TrimStart('\n'));
    }

    [Test]
    // Before what the factory configures, whatever form that has.
    [Arguments("{\n        // The design-time database.\n        var options = new DbContextOptionsBuilder<LaunchContext>().UseNpgsql(\"Host=design\");\n        return new(options.Options);\n    }", "{\n        // The design-time database.\n        var options = new JointDbContextOptionsBuilder<LaunchContext>(args).UseNpgsql(\"Host=design\");\n        return new(options.Options);\n    }")]
    [Arguments("{\n        DbContextOptionsBuilder<LaunchContext> options = new();\n        options.UseNpgsql(args[0]);\n        return new(options.Options);\n    }", "{\n        DbContextOptionsBuilder<LaunchContext> options = new JointDbContextOptionsBuilder<LaunchContext>(args);\n        options.UseNpgsql(args[0]);\n        return new(options.Options);\n    }")]
    public async Task Should_Apply_The_Joints(string body, string expected)
    {
        var result = await Fixes(new() { Factory = Factory(body) });

        var changed = await result!.Apply(Apply);
        await changed["Factory.cs"].Should().BeEqualTo(Usings.TrimEnd() + "\nusing Rocket.Surgery.LaunchPad.EntityFramework;\n\n" + Factory(expected));
    }

    // Nothing to write the call in.
    [Test]
    public async Task Should_Offer_Nothing_For_A_Factory_Without_Options()
    {
        var result = await Fixes(new() { Program = PlainProgram, Factory = Factory("=> new(new DbContextOptions<LaunchContext>());") });

        await result!.Titles.Should().BeEmpty();
    }

    // dotnet format fixes with a FixAllProvider only: it applies the joints, and leaves the decision to delete a factory to someone.
    [Test]
    public async Task Should_Not_Remove_Factories_In_Bulk()
    {
        await new RemoveDesignTimeFactoryCodeFix().GetFixAllProvider().Should().BeNull();
        await new ApplyJointsInFactoryCodeFix().GetFixAllProvider().Should().NotBeNull();
    }

    private const string Usings = """
        using System;
        using System.Collections.Generic;
        using Joinery.Dovetail;
        using Joinery.Dovetail.Attributes;
        using Joinery.Dovetail.Joints;
        using Microsoft.AspNetCore.Builder;
        using Microsoft.EntityFrameworkCore;
        using Microsoft.EntityFrameworkCore.Design;
        using Microsoft.Extensions.Configuration;
        using Microsoft.Extensions.DependencyInjection;
        using Rocket.Surgery.LaunchPad.Events;


        """;

    // What the templates and generators write into an application.
    private const string ApplicationTemplates = """
        namespace Rocket.Surgery.LaunchPad.EntityFramework
        {
            internal sealed class JointDbContextOptionsBuilder<TContext>(string[] args) : Microsoft.EntityFrameworkCore.DbContextOptionsBuilder<TContext> where TContext : Microsoft.EntityFrameworkCore.DbContext
            {
                public string[] Args => args;
            }
        }

        namespace Joinery.Dovetail
        {
            internal static class ApplicationDovetailExtensions
            {
                public static System.Threading.Tasks.ValueTask<Microsoft.AspNetCore.Builder.WebApplication> ConfigureDovetail(this Microsoft.AspNetCore.Builder.WebApplicationBuilder builder) => new(builder.Build());
            }
        }
        """;

    private const string Primitives = "namespace Rocket.Surgery.LaunchPad.Primitives { public interface IDomainPrimitive<TSelf>; }";

    private const string PrimitivesTemplate = """
        namespace Rocket.Surgery.LaunchPad.Primitives.Generated
        {
            internal static class LaunchPadPrimitivesEntityFramework
            {
                public static Microsoft.EntityFrameworkCore.ModelConfigurationBuilder ConfigureDomainPrimitives(this Microsoft.EntityFrameworkCore.ModelConfigurationBuilder builder) => builder;
            }
        }
        """;

    private static readonly ImmutableArray<MetadataReference> References =
    [
        .. ( (string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")! )
          .Split(Path.PathSeparator)
          .Where(path => !Path.GetFileName(path).StartsWith("Generators.", StringComparison.Ordinal))
          .Select(TestProjectBuilder.Reference),
    ];

    // The one warning about the application and the fixes for it, in the order they are offered, or null without a warning.
    private static async Task<Reported?> Fixes(Application application)
    {
        var parse = new CSharpParseOptions(LanguageVersion.Preview, preprocessorSymbols: ["NET7_0_OR_GREATER"]);
        using var workspace = new AdhocWorkspace();
        var references = References;
        if (application.Library is { } library)
        {
            var contracts = CSharpCompilation.Create(
                "Launch.Contracts",
                [CSharpSyntaxTree.ParseText(Usings + library, parse), CSharpSyntaxTree.ParseText(AttributeSources, parse)],
                references,
                new(OutputKind.DynamicallyLinkedLibrary)
            );
            references = references.Add(MetadataReference.CreateFromImage(Emit(contracts)));
        }

        var project = workspace.CurrentSolution
                               .AddProject("Launch", "Launch", LanguageNames.CSharp)
                               .WithParseOptions(parse)
                               .WithCompilationOptions(new CSharpCompilationOptions(application.IsLibrary ? OutputKind.DynamicallyLinkedLibrary : OutputKind.ConsoleApplication))
                               .WithMetadataReferences(references);
        (string Name, string Text)[] files =
        [
            ("Program.cs", application.IsLibrary ? "" : Usings + application.Program),
            ("Application.cs", Usings + application.Context + "\n" + application.More),
            ("Factory.cs", Usings + application.Factory),
            ("Generated.cs", string.Join("\n", Primitives, application.IsLibrary ? "" : ApplicationTemplates, application.HasPrimitives && !application.IsLibrary ? PrimitivesTemplate : "")),
            ("Attributes.cs", AttributeSources),
        ];
        project = files.Aggregate(project, (current, file) => current.AddDocument(file.Name, SourceText.From(file.Text)).Project);

        var compilation = ( await project.GetCompilationAsync() )!;
        AssertCompiles(compilation);
        var diagnostics = await compilation.WithAnalyzers([new DesignTimeFactoryAnalyzer()]).GetAllDiagnosticsAsync();
        await diagnostics.Where(d => d.Id == "AD0001").Should().BeEmpty();
        if (diagnostics.SingleOrDefault(d => d.Id == "LPAD5001") is not { } diagnostic) return null;

        List<CodeAction> actions = [];
        foreach (var provider in (CodeFixProvider[])[new RemoveDesignTimeFactoryCodeFix(), new ApplyJointsInFactoryCodeFix(), new AddOutboxToModelCodeFix()])
        {
            await provider.RegisterCodeFixesAsync(new(project.GetDocument(diagnostic.Location.SourceTree)!, diagnostic, (action, _) => actions.Add(action), CancellationToken.None));
        }

        return new(diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture), actions, files.ToDictionary(f => f.Name, f => f.Text));
    }

    private static void AssertCompiles(Compilation compilation)
    {
        var errors = compilation.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error).ToArray();
        if (errors.Length > 0) throw new InvalidOperationException(string.Join("\n", (object[])errors));
    }

    private static byte[] Emit(Compilation compilation)
    {
        using var stream = new MemoryStream();
        var result = compilation.Emit(stream);
        return result.Success ? stream.ToArray() : throw new InvalidOperationException(string.Join("\n", result.Diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error)));
    }

    private sealed record Application
    {
        public string Program { get; init; } = DesignTimeFactoryFixTests.Program;
        public string Context { get; init; } = DesignTimeFactoryFixTests.Context;
        public string Factory { get; init; } = Plain;
        public string More { get; init; } = "";
        public string? Library { get; init; }
        public bool HasPrimitives { get; init; } = true;
        public bool IsLibrary { get; init; }
    }

    private sealed record Reported(string Message, List<CodeAction> Actions, Dictionary<string, string> Before)
    {
        public IEnumerable<string> Titles => Actions.Select(a => a.Title);

        // The files after a fix, which has to leave an application the compiler reports no error for. Nothing is emitted.
        public async Task<Dictionary<string, string>> Apply(string title)
        {
            var operations = await Actions.Single(a => a.Title == title).GetOperationsAsync(CancellationToken.None);
            var project = operations.OfType<ApplyChangesOperation>().Single().ChangedSolution.Projects.Single();
            AssertCompiles(( await project.GetCompilationAsync() )!);
            Dictionary<string, string> files = [];
            foreach (var document in project.Documents) files[document.Name] = ( await document.GetTextAsync() ).ToString();
            return files;
        }
    }
}
