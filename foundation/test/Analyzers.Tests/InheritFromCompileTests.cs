using Microsoft.CodeAnalysis.CSharp.Syntax;
using Rocket.Surgery.Extensions.Testing.SourceGenerators;
using Rocket.Surgery.LaunchPad.Analyzers;
using Rocket.Surgery.LaunchPad.Foundation;

namespace Analyzers.Tests;

/// <summary>
///     What <c>[InheritFrom]</c> writes compiles for the types an application has, and its <c>With</c> takes the same members from a type of the
///     project as from one of a referenced assembly.
/// </summary>
public class InheritFromCompileTests() : GeneratorTest()
{
    /// <summary>A type to copy from, one to complete, and the members its <c>With</c> methods take.</summary>
    /// <param name="Name">What the case is about.</param>
    /// <param name="Source">What the project, or the assembly it references, has in the namespace <c>Sample.Contracts</c>.</param>
    /// <param name="Target">What the project has in the namespace <c>Sample.Requests</c>.</param>
    /// <param name="Taken">What each <c>With</c> sets, in its order: <c>Name</c> from the value, and <c>this.Name</c> from the type itself.</param>
    public sealed record Case(string Name, string Source, string Target, params string[] Taken)
    {
        /// <summary>What <c>With</c> returns.</summary>
        public string Returns { get; init; } = "Request";

        /// <summary>The members a type of another assembly has and LPAD0002 says are not copied.</summary>
        public int NotCopied { get; init; }

        public override string ToString() => Name;
    }

    private static readonly Case[] _cases =
    [
        new("a computed property", "public record Model { public string First { get; set; } = \"\"; public string Upper => First.ToUpperInvariant(); }", "[InheritFrom(typeof(Model))] public partial record Request;", "First")
        {
            NotCopied = 1,
        },
        new("a computed property of a class", "public class Model { public string First { get; set; } = \"\"; public string Upper => First.ToUpperInvariant(); }", "[InheritFrom(typeof(Model))] public partial class Request;", "First")
        {
            NotCopied = 1,
        },
        new("a static property", "public record Model { public static string Default { get; set; } = \"\"; public string First { get; set; } = \"\"; }", "[InheritFrom(typeof(Model))] public partial record Request;", "First")
        {
            NotCopied = 1,
        },
        new("a constant and a static field", "public record Model { public const int Most = 3; public static int Count = 1; public string First { get; set; } = \"\"; }", "[InheritFrom(typeof(Model))] public partial record Request;", "First")
        {
            NotCopied = 2,
        },
        new("a property without a setter and a read-only field", "public class Model { public string Code { get; } = \"\"; public readonly int Version = 1; public string First { get; set; } = \"\"; }", "[InheritFrom(typeof(Model))] public partial class Request;", "First")
        {
            NotCopied = 2,
        },
        new("a property with code and its field", "public class Model { private string _first = \"\"; public string First { get => _first; set => _first = value.Trim(); } }", "[InheritFrom(typeof(Model))] public partial class Request;", "First"),
        new("an indexer", "public class Model { public string First { get; set; } = \"\"; public string this[int index] { get => First; set => First = value; } }", "[InheritFrom(typeof(Model))] public partial class Request;", "First"),
        new("a property only its own type can read", "public class Model { public string Secret { private get; set; } = \"\"; public string First { get; set; } = \"\"; public override string ToString() => Secret; }", "[InheritFrom(typeof(Model))] public partial class Request;", "First")
        {
            NotCopied = 2,
        },
        new("constructors and operators", "public class Model { public Model() { } public Model(string first) => First = first; ~Model() { } public static bool operator !(Model value) => false; public static implicit operator string(Model value) => value.First; public string First { get; set; } = \"\"; }", "[InheritFrom(typeof(Model))] public partial class Request;", "First"),
        new("a field of a record", "public record Model { public string First { get; set; } = \"\"; }", "[InheritFrom(typeof(Model))] public partial record Request { public int Count; private readonly int _seed = 1; public int Seed => _seed + Count; }", "First"),
        new("fields of the source", "public record Model { public int Count, Limit; public string First { get; set; } = \"\"; }", "[InheritFrom(typeof(Model))] public partial record Request { public int Other; }", "First", "Count", "Limit"),
        new("a field that is left out", "public record Model { public int Count, Limit, Most; }", "[InheritFrom(typeof(Model), Exclude = new[] { \"Limit\" })] public partial record Request { public string Limit { get; init; } = \"\"; }", "Count", "Most"),
        new("a last field that is left out", "public record Model { public int Count, Limit, Most; }", "[InheritFrom(typeof(Model), Exclude = new[] { \"Limit\", \"Most\" })] public partial record Request;", "Count"),
        new("a class with members of its own", "public class Model { public string First { get; set; } = \"\"; }", "[InheritFrom(typeof(Model))] public partial class Request { public const int Most = 3; public static int Total { get; set; } public int Id { get; init; } public int Next => Id + 1; public int Fixed { get; } = 1; private int _count, _limit; public readonly int Version = 1; public int Sum => _count + _limit; }", "this.Id", "this._count", "this._limit", "First"),
        new("a class with two parts", "public class Model { public string First { get; set; } = \"\"; }", "[InheritFrom(typeof(Model))] public partial class Request { public int Id { get; init; } } public partial class Request { public int Other { get; init; } }", "this.Id", "this.Other", "First"),
        new("a class with a base class", "public class Model { public string First { get; set; } = \"\"; }", "public class Request0 { public int Id { get; init; } public int Hidden { get; private set; } } [InheritFrom(typeof(Model))] public partial class Request : Request0 { public required string Other { get; init; } }", "this.Other", "this.Id", "First"),
        new("a class that derives from the source", "public class Model { public string First { get; set; } = \"\"; public string Upper => First; public static int Count { get; set; } }", "[InheritFrom(typeof(Model))] public partial class Request : Model { public int Id { get; init; } }", "this.Id", "First"),
        new("a record that derives from the source", "public record Base { public int Number { get; init; } } public record Model : Base { public string First { get; set; } = \"\"; }", "[InheritFrom(typeof(Model))] public partial record Request : Model;", "First", "Number"),
        new("a source with a base class", "public class Base { public int Number { get; init; } } public interface IHaveFirst { string First { get; } } public class Model : Base, IHaveFirst { public string First { get; set; } = \"\"; }", "[InheritFrom(typeof(Model))] public partial class Request { public int Id { get; init; } }", "this.Id", "First", "Number"),
        new("a source and a target with base classes", "public class Base { public int Number { get; init; } } public class Model : Base { public string First { get; set; } = \"\"; }", "public class Request0; [InheritFrom(typeof(Model))] public partial class Request : Request0;", "First"),
        new("an interface", "public interface IModel { string First { get; set; } int Count { get; } }", "[InheritFrom(typeof(IModel))] public partial record Request;", "First")
        {
            NotCopied = 1,
        },
        new("a target that has the interface", "public interface IModel { string First { get; set; } int Count { get; } }", "[InheritFrom(typeof(IModel))] public partial record Request : IModel { public string First { get; set; } = \"\"; public int Count => 1; }", "First"),
        new("an abstract class", "public class Model { public string First { get; set; } = \"\"; }", "[InheritFrom(typeof(Model))] public abstract partial class Request;"),
        new("a class without a constructor to call", "public class Model { public string First { get; set; } = \"\"; }", "[InheritFrom(typeof(Model))] public partial class Request(int id) { public int Id => id; }"),
        new("a source that is less accessible", "public record Model { public string First { get; set; } = \"\"; }", "internal record Hidden { public string First { get; set; } = \"\"; } [InheritFrom(typeof(Hidden))] public partial record Request;", "First"),
        new("a generic record", "public record Model { public string First { get; set; } = \"\"; }", "[InheritFrom(typeof(Model))] public partial record Request<T, @event> where T : class, new() where @event : struct { public T? Value { get; init; } public @event Other { get; init; } }", "First")
        {
            Returns = "Request<T, @event>",
        },
        new("a generic class", "public class Model { public string First { get; set; } = \"\"; }", "[InheritFrom(typeof(Model))] public partial class Request<T> where T : notnull { public required T Value { get; init; } }", "this.Value", "First")
        {
            Returns = "Request<T>",
        },
        new("a generic source", "public record Pair<T1, T2> where T2 : struct { public T1? First { get; set; } public T2 Second { get; init; } public Pair<T2, T1[]>? Turned { get; init; } }".Replace("Pair<T2, T1[]>?", "System.Collections.Generic.Dictionary<T2, T1[]>?"), "[InheritFrom(typeof(Pair<string, int>))] public partial record Request;", "First", "Second", "Turned"),
        new("in a generic class", "public record Model { public string First { get; set; } = \"\"; }", "public partial class Outer<T> { [InheritFrom(typeof(Model))] public partial record Request { public T? Value { get; init; } } }", "First"),
        new("in a struct", "public record Model { public string First { get; set; } = \"\"; }", "public partial struct Outer { [InheritFrom(typeof(Model))] public partial record Request; }", "First"),
        new("in a record struct", "public record Model { public string First { get; set; } = \"\"; }", "public readonly partial record struct Outer(int Id) { [InheritFrom(typeof(Model))] public partial record Request; }", "First"),
        new("in an interface", "public class Model { public string First { get; set; } = \"\"; }", "public partial interface IOuter<T> { [InheritFrom(typeof(Model))] public partial class Request; }", "First"),
        new("keywords", "public enum @enum { @default, Other } public record @struct { public string @class { get; set; } = \"\"; public @enum? @event { get; init; } = @enum.@default; public int @int; }", "[InheritFrom(typeof(@struct))] public partial record @record { public int @this { get; init; } }", "@class", "@event", "@int")
        {
            Returns = "@record",
        },
        new("keywords of a class", "public class @struct { public string @class { get; set; } = \"\"; }", "[InheritFrom(typeof(@struct))] public partial class @required { public int @this { get; init; } public int @value; }", "this.@this", "this.value", "@class")
        {
            Returns = "@required",
        },
        new("types of the source's namespace", "public enum Kind { First, Second } public record Part(int Id); public record Model { public Kind Kind { get; set; } = Kind.Second; public System.Collections.Generic.List<Part[]> Parts { get; init; } = new() { new Part[] { new Part(1) } }; }", "public class Kind; public class Part; public class System; [InheritFrom(typeof(global::Sample.Contracts.Model))] public partial record Request;", "Kind", "Parts"),
        new("a type inside the source", "public record Model { public enum Kind { First, Second } public Kind Shown { get; set; } = Kind.Second; }", "[InheritFrom(typeof(Model))] public partial record Request;", "Shown"),
        new("attributes", "public enum Kind { First, Second } [System.AttributeUsage(System.AttributeTargets.All)] public sealed class MarkAttribute(object value) : System.Attribute { public object Value => value; public System.Type? Type { get; set; } public Kind[]? Kinds { get; set; } } public record Model { [Mark(Kind.Second, Type = typeof(System.Collections.Generic.List<>), Kinds = new[] { Kind.First })] public string First { get; set; } = \"\"; [Mark((byte)1)] public string Second { get; set; } = \"\"; [Mark(1.5f, Kinds = null)] public string Third { get; set; } = \"\"; [Mark((Kind)7)] public string Fourth { get; set; } = \"\"; }", "public class Kind; public class Sample; [InheritFrom(typeof(global::Sample.Contracts.Model))] public partial record Request;", "First", "Second", "Third", "Fourth"),
        new("a struct", "public readonly record struct Model { public string? First { get; init; } }", "[InheritFrom(typeof(Model))] public partial class Request;", "First"),
        new("a virtual property for a sealed type", "public class Model { public virtual string First { get; set; } = \"\"; }", "[InheritFrom(typeof(Model))] public sealed partial class Request;", "First"),
        new("an abstract source", "public abstract class Model { public abstract string First { get; set; } public abstract void Launch(); }", "public class Request0; [InheritFrom(typeof(Model))] public partial class Request : Request0;", "First")
        {
            NotCopied = 1,
        },
        new("an override whose base class comes with it", "public class Base { public virtual string First { get; set; } = \"\"; } public class Model : Base { public override string First { get; set; } = \"\"; public sealed override string ToString() => First; }", "[InheritFrom(typeof(Model))] public partial class Request;", "First")
        {
            NotCopied = 1,
        },
        new("an override without its base class", "public class Base { public virtual string First { get; set; } = \"\"; } public class Model : Base { public override string First { get; set; } = \"\"; public override string ToString() => First; }", "public class Request0; [InheritFrom(typeof(Model))] public partial class Request : Request0;", "First")
        {
            NotCopied = 1,
        },
        new("a base class that needs an argument", "public class Base(int id) { public int Id => id; } public class Model() : Base(1) { public string First { get; set; } = \"\"; }", "[InheritFrom(typeof(Model))] public partial class Request;", "First"),
        new("an interface it declares for itself", "public interface IHaveCode { string Code { get; set; } } public class Model : IHaveCode { string IHaveCode.Code { get; set; } = \"\"; public string First { get; set; } = \"\"; }", "[InheritFrom(typeof(Model))] public partial record Request;", "First"),
        new("two sources with fields", "public record Model { public int Count; public string First { get; set; } = \"\"; } public record Other { public int Limit; public string Second { get; set; } = \"\"; }", "[InheritFrom(typeof(Model)), InheritFrom(typeof(Other))] public partial record Request { public int Own; }", "First", "Count", "Second", "Limit"),
        new("two sources with fields of a class", "public class Model { public int Count; } public class Other { public int Limit; }", "[InheritFrom(typeof(Model)), InheritFrom(typeof(Other))] public partial class Request { public int Own; }", "this.Own", "this.Limit", "Count", "this.Own", "this.Count", "Limit"),
        new("the same type twice", "public record Model { public string First { get; set; } = \"\"; }", "[InheritFrom(typeof(Model))] [InheritFrom(typeof(Model))] public partial record Request;", "First"),
        new("nothing to take", "public record Model { public int Count => 1; }", "[InheritFrom(typeof(Model))] public partial record Request;")
        {
            NotCopied = 1,
        },
    ];

    // With is no more accessible than the type it takes, which another assembly doesn't show at all.
    private static readonly Case[] _lessAccessible =
    [
        new("an internal type for a public one", "internal class Model { public string First { get; set; } = \"\"; }", "[InheritFrom(typeof(Model))] public partial class Request;", "First"),
        new("a private type beside it", "public class Unused;", "public static partial class Edit { private class Model { public string First { get; set; } = \"\"; } [InheritFrom(typeof(Model))] public partial class Request; }", "First"),
        new("a protected type around it", "public class Unused;", "public partial class Edit { protected class Model { public string First { get; set; } = \"\"; } protected internal class Other { public string Second { get; set; } = \"\"; } private protected class Third { public string Last { get; set; } = \"\"; } [InheritFrom(typeof(Model)), InheritFrom(typeof(Other)), InheritFrom(typeof(Third))] public partial record Request; }", "First", "Second", "Last"),
        new("a generic type of an internal one", "internal class Item; public class Page<T> { public int Count { get; set; } }", "[InheritFrom(typeof(Page<Item>))] public partial record Request;", "Count"),
    ];

    public static IEnumerable<Func<Case>> LessAccessible() => _lessAccessible.Select(static @case => (Func<Case>)( () => @case ));

    public static IEnumerable<Func<Case>> Cases() => _cases.Select(static @case => (Func<Case>)( () => @case ));

    [Test]
    [MethodDataSource(nameof(Cases))]
    [MethodDataSource(nameof(LessAccessible))]
    public async Task Should_Compile_For_A_Type_Of_The_Project(Case @case)
    {
        var result = await Builder.AddSources(Contracts(@case.Source), Requests(@case.Target)).CompileAsync(TestContext.CancellationToken);

        await Taken(result).Should().BeEquivalentTo(@case.Taken);
        await Returned(result).Should().All(type => type == @case.Returns);
        await Output(result).Diagnostics.Should().BeEmpty();
    }

    [Test]
    [MethodDataSource(nameof(Cases))]
    public async Task Should_Take_The_Same_From_A_Type_Of_A_Referenced_Assembly(Case @case)
    {
        var contracts = await CompileReferencedAssembly("Sample.Contracts", [], Contracts(@case.Source), TestContext.CancellationToken);
        var result = await Builder.AddCompilationReferences(contracts).AddSources(Requests(@case.Target)).CompileAsync(TestContext.CancellationToken);

        await Taken(result).Should().BeEquivalentTo(@case.Taken);
        await Returned(result).Should().All(type => type == @case.Returns);
        await Output(result).Diagnostics.Select(z => z.Id).Should().BeEquivalentTo(Enumerable.Repeat("LPAD0002", @case.NotCopied));
    }

    [Test]
    [Arguments("typeof(Page<>)", "Sample.Contracts.Page<>")]
    [Arguments("typeof(Outer<>.Inner)", "Sample.Contracts.Outer<>.Inner")]
    [Arguments("typeof(Kind)", "Sample.Contracts.Kind")]
    [Arguments("typeof(string[])", "string[]")]
    public async Task Should_Report_A_Type_It_Can_Not_Copy_From(string source, string named)
    {
        var contracts = Contracts("public class Page<T> { public T? Item { get; set; } } public class Outer<T> { public class Inner { public T? Item { get; set; } } } public enum Kind { First }");
        var result = await Builder.AddSources(contracts, Requests($"[InheritFrom({source})] public partial record Request;")).CompileAsync(TestContext.CancellationToken);

        var diagnostic = await Output(result).Diagnostics.Should().HaveSingleItem();
        await diagnostic.Id.Should().BeEqualTo("LPAD0009");
        await diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture).Should().Contain($"copy from {named}:");
        await WithMethods(result).Should().BeEmpty();
    }

    // What the source's file imports, its aliases and the types around it are not there where the code goes, and a string says what it says.
    [Test]
    public async Task Should_Copy_Code_As_It_Is_Written()
    {
        var result = await Builder
                          .AddReferences(typeof(Enumerable))
                          .AddSources(
                               """
                               #nullable enable
                               namespace Sample.Extensions { public static class Words { public static string Shout(this string word) => word + "!"; } }
                               """,
                               """"
                               #nullable enable
                               using System;
                               using System.Linq;
                               using System.Text;
                               using Sample.Extensions;
                               using static System.Math;
                               using Names = System.Collections.Generic.List<string?>;
                               using Texts = System.Text;

                               namespace Sample.Contracts
                               {
                                   using System.Globalization;

                                   public class Rockets<TKey>
                                   {
                                       public const int Most = 3;

                                       /// <summary>A launch.</summary>
                                       public enum Kind { First, Second }

                                       public class Model<TItem>
                                       {
                                   #region Names
                                           /// <summary>The kind, a <see cref="Kind" /> such as <see cref="Kind.First" />, never of <see cref="StringBuilder" />.</summary>
                                           /// <remarks>See <see cref="Describe(TItem)" />.</remarks>
                                           public Kind Shown { get; set; } = Kind.Second;

                                   #endregion
                                   #if OTHER
                                           public int Other { get; set; }
                                   #else
                                           public TItem? Item { get; init; }
                                   #endif

                                           // Two on one line.
                                           public int Count = Most, Limit = Max(Most, 4);

                                           public TKey? Key { get; set; }
                                           public Names Names { get; } = new Names { nameof(Kind), "a" };

                                           /* The string has lines
                                              of its own. */
                                           public string Describe(TItem item)
                                           {
                                               var builder = new Texts.StringBuilder();
                                       #if !OTHER
                                               builder.Append(item);
                                       #endif
                                               foreach (var name in Names.Select(static z => z?.Shout()))
                                               {
                                                   // Each on a line.
                                                   builder.Append(CultureInfo.InvariantCulture, $@"
                                     name: {
                                                       name
                                                   }
                                         ").Append("""
                                                   as
                                                     it is
                                                   """);
                                               }

                                               return builder.ToString();
                                           }
                                       }
                                   }
                               }
                               """",
                               """
                               #nullable enable
                               using Rocket.Surgery.LaunchPad.Foundation;
                               namespace Sample.Requests
                               {
                                   public class Kind;
                                   public class StringBuilder;
                                   public static partial class Edit
                                   {
                                       [InheritFrom<Sample.Contracts.Rockets<int>.Model<string>>(Exclude = new[] { "Limit" })]
                                       public partial class Request
                                       {
                                           public int Id { get; init; }
                                       }
                                   }
                               }
                               """
                           )
                          .CompileAsync(TestContext.CancellationToken);

        await Verify(result);
    }

    public override async Task InitializeAsync()
    {
        await base.InitializeAsync();
        Builder = Builder.WithGenerator<InheritFromGenerator>().AddReferences(typeof(InheritFromAttribute));
    }

    private static string Contracts(string source) => "#nullable enable\nnamespace Sample.Contracts\n{\n    " + source + "\n}\n";

    private static string Requests(string target) => "#nullable enable\nusing Rocket.Surgery.LaunchPad.Foundation;\nusing Sample.Contracts;\nnamespace Sample.Requests\n{\n    " + target + "\n}\n";

    private static GeneratorTestResult Output(GeneratorTestResults results) => results.TryGetResult<InheritFromGenerator>(out var output) ? output : throw new InvalidOperationException("The generator did not run.");

    private static IEnumerable<MethodDeclarationSyntax> WithMethods(GeneratorTestResults results) =>
        Output(results).SyntaxTrees.SelectMany(static tree => tree.GetRoot().DescendantNodes().OfType<MethodDeclarationSyntax>()).Where(static method => method.Identifier.ValueText == "With");

    private static string[] Returned(GeneratorTestResults results) => [.. WithMethods(results).Select(static method => method.ReturnType.ToString())];

    // Each member a With method sets, as "First" for First = value.First, and "this.First" for First = this.First.
    private static string[] Taken(GeneratorTestResults results) =>
        [
            .. WithMethods(results)
              .SelectMany(static method => method.DescendantNodes().OfType<AssignmentExpressionSyntax>())
              .Select(static set => set.Right is MemberAccessExpressionSyntax { Expression: ThisExpressionSyntax } ? "this." + set.Left : set.Left.ToString()),
        ];
}
