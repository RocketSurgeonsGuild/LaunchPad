using Microsoft.CodeAnalysis.CSharp.Syntax;
using Rocket.Surgery.Extensions.Testing.SourceGenerators;
using Rocket.Surgery.LaunchPad.Analyzers.Members;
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
        new("a member of a base class that can only be set", "public class Model { public string First { get; set; } = \"\"; } public class Base { string _word = \"\"; public string Password { set => _word = value; } public string Secret { private get; set; } = \"\"; public string Shown() => _word + Secret; }", "[InheritFrom(typeof(Model))] public partial class Request : Base;", "First"),
        new("a member of its own that can only be set", "public class Model { public string First { get; set; } = \"\"; }", "[InheritFrom(typeof(Model))] public partial class Request { string _word = \"\"; public string Password { set => _word = value; } public string Shown() => _word; }", "this._word", "First"),
        new("a member of a base class that is obsolete or new", "public class Model { public string First { get; set; } = \"\"; } public class Base { [System.Obsolete(\"No.\", true)] public string Old { get; set; } = \"\"; [System.Diagnostics.CodeAnalysis.Experimental(\"SAMPLE1\")] public string New { get; set; } = \"\"; public int Id { get; set; } }", "[InheritFrom(typeof(Model))] public partial class Request : Base;", "this.New", "this.Id", "First"),
        new("a member of the value that nobody may use", "public class Model { [System.Obsolete(\"No.\", true)] public string Old { get; set; } = \"\"; public string First { get; set; } = \"\"; }", "[InheritFrom(typeof(Model))] public partial class Request;", "First"),
        new("members of the value and of its own that are new", "public class Model { [System.Diagnostics.CodeAnalysis.Experimental(\"SAMPLE1\")] public string New { get; set; } = \"\"; public string First { get; set; } = \"\"; }", "[InheritFrom(typeof(Model))] public partial class Request { [System.Diagnostics.CodeAnalysis.Experimental(\"SAMPLE2\")] public int Own { get; set; } }", "this.Own", "New", "First"),
        new("members that hide those of a base class", "public class Model { public string First { get; set; } = \"\"; } public class Base { public int Most { get; set; } public int Least { get; set; } public int All { get; set; } public int Id { get; set; } }", "[InheritFrom(typeof(Model))] public partial class Request : Base { public new int Most() => 3; public new const int Least = 1; public static new int All { get; set; } }", "this.Id", "First"),
        new("an override that only reads", "public class Model { public string First { get; set; } = \"\"; } public class Base { public virtual int Id { get; set; } public virtual int Count { get; set; } }", "[InheritFrom(typeof(Model))] public partial class Request : Base { public override int Id { get => base.Id; } public override int Count { set => base.Count = value; } }", "this.Id", "this.Count", "First"),
        new("a constructor that takes any number", "public class Model { public string? First { get; set; } }", "[InheritFrom(typeof(Model))] public partial class Request { public Request(params int[] numbers) => Count = numbers.Length; public int Count { get; set; } }", "this.Count", "First"),
        new("a base class whose constructor takes any number", "public class Base { public Base(params int[] numbers) => Count = numbers.Length; public int Count { get; set; } } public class Model : Base { public string First { get; set; } = \"\"; }", "[InheritFrom(typeof(Model))] public partial class Request;", "First", "Count"),
        new("no names to leave out", "public class Model { public string First { get; set; } = \"\"; }", "[InheritFrom(typeof(Model), Exclude = null!)] public partial class Request;", "First"),
        new("an interface that extends another", "public interface IBase { int Id { get; set; } } public interface IModel : IBase { string First { get; set; } }", "[InheritFrom(typeof(IModel))] public partial class Request;", "First"),
        new("an interface that extends one it has the members of", "public interface IBase { int Id { get; set; } } public interface IModel : IBase { string First { get; set; } }", "[InheritFrom(typeof(IModel))] public partial class Request { public int Id { get; set; } } public class Uses { public IBase Base { get; } = new Request(); }", "First", "Id"),
        new("a struct with readonly members", "public struct Model { public int Count { get; set; } public readonly int Twice() => Count * 2; public int Once { readonly get => Count; set => Count = value; } public readonly int Half => Count / 2; }", "[InheritFrom(typeof(Model))] public partial class Request;", "Count", "Once") { NotCopied = 2 },
        new("an attribute that names a type others can not see", "internal class Hidden; public sealed class MarkAttribute(System.Type type) : System.Attribute { public System.Type Type { get; } = type; } public class Model { [Mark(typeof(Hidden))] public string First { get; set; } = \"\"; }", "[InheritFrom(typeof(Model))] public partial class Request;", "First"),
        new("an interface that extends one the base class has the members of", "public interface INamed { string Name { get; } } public interface IModel : INamed { int Id { get; set; } } public class Base { public string Name { get; set; } = \"\"; }", "[InheritFrom(typeof(IModel))] public partial class Request : Base; public class Uses { public INamed Named { get; } = new Request(); }", "Id", "Name"),
        new("an interface that extends one whose member is of another type here", "public interface INamed { string Name { get; } } public interface IModel : INamed { int Id { get; set; } }", "[InheritFrom(typeof(IModel))] public partial class Request { public int Name { get; set; } }", "this.Name", "Id"),
        new("an interface that extends one whose member is private here", "public interface INamed { string Name { get; } } public interface IModel : INamed { int Id { get; set; } }", "[InheritFrom(typeof(IModel))] public partial record Request { private readonly string Name = \"\"; public override string ToString() => Name; }", "Id"),
        new("an interface that has a member from two", "public interface IBase { string Name { get; } } public interface IOther { string Name { get; } } public interface IModel : IBase, IOther { int Id { get; set; } }", "[InheritFrom(typeof(IModel))] public partial class Request { public string Name { get; set; } = \"\"; }", "Id", "Name"),
        new("two constructors that take any number", "public class Model { public int First { get; set; } }", "[InheritFrom(typeof(Model))] public partial class Request { public Request(params int[] numbers) => First = numbers.Length; public Request(params string[] words) => First = words.Length; }"),
        new("constructors of which the compiler takes the most exact", "public class Model { public int First { get; set; } }", "[InheritFrom(typeof(Model))] public partial class Request { public Request(params object[] all) => First = all.Length; public Request(params string[] words) => First = words.Length; }", "First"),
        new("constructors of which one comes first", "public class Model { public int First { get; set; } }", "[InheritFrom(typeof(Model))] public partial class Request { [System.Runtime.CompilerServices.OverloadResolutionPriority(1)] public Request(int number = 0) => First = number; public Request(string word = \"\") => First = word.Length; }", "First"),
        new("a base class of whose constructors the compiler takes the most exact", "public abstract class Base { public int Id { get; set; } public Base(params object[] all) => Id = all.Length; public Base(params string[] words) => Id = words.Length; } public class Model : Base { public int First { get; set; } }", "[InheritFrom(typeof(Model))] public partial class Request; public class Uses { public Base Base { get; } = new Request(); }", "First", "Id"),
        new("a base class of whose constructors the compiler can take none", "public class Base { public int Id { get; set; } public Base(params int[] all) => Id = all.Length; public Base(params string[] words) => Id = words.Length; } public class Model() : Base(1) { public int First { get; set; } }", "[InheritFrom(typeof(Model))] public partial class Request;", "First"),
        new("members of the base class that can be null when they are read", "public class Base<T> { [System.Diagnostics.CodeAnalysis.MaybeNull] public string Name { get; set; } = \"\"; [System.Diagnostics.CodeAnalysis.DisallowNull] public string? Other { get; set; } [System.Diagnostics.CodeAnalysis.MaybeNull] public T Item { get; set; } = default!; [System.Diagnostics.CodeAnalysis.MaybeNull] public string Field = \"\"; } public class Model : Base<string> { public int First { get; set; } }", "[InheritFrom(typeof(Model))] public partial class Request; public class Uses { public Base<string> Base { get; } = new Request(); }", "First", "Name", "Other", "Item", "Field"),
        new("members of the base record that can be null when they are read", "public record Base { [System.Diagnostics.CodeAnalysis.MaybeNull] public string Name { get; init; } = \"\"; } public record Model : Base { public int First { get; set; } }", "[InheritFrom(typeof(Model))] public partial record Request; public class Uses { public Base Base { get; } = new Request(); }", "First", "Name"),
        new("an interface whose items can not be null", "public interface INamed { System.Collections.Generic.List<string> Names { get; set; } string?[] All { get; } } public interface IModel : INamed { new System.Collections.Generic.List<string?> Names { get; set; } int First { get; set; } }", "[InheritFrom(typeof(IModel))] public partial class Request { public string[] All { get; set; } = []; } public class Uses { public INamed Named { get; } = new Request(); }", "this.All", "Names", "First"),
        new("a setter for what derives from it", "public class Model { public string? Name { get; protected set; } public string? Other { get; protected internal init; } public string First { get; set; } = \"\"; }", "[InheritFrom(typeof(Model))] public partial class Request;", "Name", "Other", "First"),
        new("a setter for what derives from it, for a sealed type", "public class Model { public string? Name { get; protected set; } public string? Other { get; protected internal init; } public string First { get; set; } = \"\"; }", "[InheritFrom(typeof(Model))] public sealed partial record Request;", "Name", "Other", "First"),
        new("members that can be null when they are read", "public class Model { [System.Diagnostics.CodeAnalysis.MaybeNull, System.Diagnostics.CodeAnalysis.AllowNull] public string Name { get; set; } = \"\"; [System.Diagnostics.CodeAnalysis.MaybeNull] public required string Other { get; set; } [System.Diagnostics.CodeAnalysis.MaybeNull] public string Field = \"\"; public string First { get; set; } = \"\"; }", "[InheritFrom(typeof(Model))] public partial class Request;", "Name", "Other", "First", "Field"),
        new("an interface with static members", "public interface ITable { static abstract string Tab(int x); static abstract int Size { get; } } public interface IModel : ITable { int Id { get; set; } }", "[InheritFrom(typeof(IModel))] public partial class Request { public static string Tab(int x) => \"\"; public static int Size => 1; } public class Uses { public static string Get<T>() where T : ITable => T.Tab(T.Size); public string Value { get; } = Get<Request>(); }", "Id"),
        new("an interface whose member can not be null", "public interface INamed { string Name { get; } } public interface IModel : INamed { int Id { get; set; } }", "\n#pragma warning disable CS8766\n[InheritFrom(typeof(IModel))] public partial class Request { public string? Name { get; set; } } public class Uses { public INamed Named { get; } = new Request(); }", "Id", "Name"),
        new("an interface whose member can be null in a copy", "public interface INamed { string Name { get; } } public interface IModel : INamed { int Id { get; set; } } public class Other { public string? Name { get; set; } }", "[InheritFrom(typeof(IModel))] [InheritFrom(typeof(Other))] public partial record Request; public class Uses { public INamed Named { get; } = new Request(); }", "Id", "Name", "Name"),
        new("a member that hides one of the base class", "public interface INamed { string Name { get; } } public interface IModel : INamed { new string Name { get; set; } } public class Base { public string Name { get; set; } = \"\"; }", "[InheritFrom(typeof(IModel))] public partial class Request : Base; public class Uses { public INamed Named { get; } = new Request(); }", "Name"),
        new("members that hide those of another base class", "public class Model { public string Name { get; set; } = \"\"; public int Id; } public class Base { public string Name() => \"\"; public int Id { get; set; } }", "[InheritFrom(typeof(Model))] public partial class Request : Base;", "Name", "Id"),
    ];

    // With is no more accessible than the type it takes, which another assembly doesn't show at all.
    private static readonly Case[] _lessAccessible =
    [
        new("an internal type for a public one", "internal class Model { public string First { get; set; } = \"\"; }", "[InheritFrom(typeof(Model))] public partial class Request;", "First"),
        new("a private type beside it", "public class Unused;", "public static partial class Edit { private class Model { public string First { get; set; } = \"\"; } [InheritFrom(typeof(Model))] public partial class Request; }", "First"),
        new("a protected type around it", "public class Unused;", "public partial class Edit { protected class Model { public string First { get; set; } = \"\"; } protected internal class Other { public string Second { get; set; } = \"\"; } private protected class Third { public string Last { get; set; } = \"\"; } [InheritFrom(typeof(Model)), InheritFrom(typeof(Other)), InheritFrom(typeof(Third))] public partial record Request; }", "First", "Second", "Last"),
        new("a generic type of an internal one", "internal class Item; public class Page<T> { public int Count { get; set; } }", "[InheritFrom(typeof(Page<Item>))] public partial record Request;", "Count"),
        new("an array of an internal type", "internal class Item; public class Page<T> { public int Count { get; set; } }", "[InheritFrom(typeof(Page<Item[]>))] public partial record Request;", "Count"),
        new("a type in a generic one of an internal type", "internal class Item; public class Outer<T> { public class Page { public int Count { get; set; } } }", "[InheritFrom(typeof(Outer<Item>.Page))] public partial record Request;", "Count"),
        new("an internal type for a protected one", "internal class Model { public string First { get; set; } = \"\"; }", "public partial class Edit { [InheritFrom(typeof(Model))] protected partial class Request; }", "First"),
        new("a private type for a protected one", "public class Unused;", "public partial class Edit { private class Model { public string First { get; set; } = \"\"; } [InheritFrom(typeof(Model))] protected partial class Request; }", "First"),
        new("a protected type for a protected one", "public class Unused;", "public partial class Edit { protected class Model { public string First { get; set; } = \"\"; } [InheritFrom(typeof(Model))] protected partial class Request; } public class Edits : Edit { protected object Get() => new Request().With(new Model()); }", "First"),
        new("a protected type of a base class", "public class Unused;", "public class Edits { protected class Model { public string First { get; set; } = \"\"; } } public partial class Edit : Edits { [InheritFrom(typeof(Model))] protected partial class Request; protected string Get(Request request) => request.With(new Model { First = \"\" }).First; }", "First"),
        new("a private type for a private one deeper in it", "public class Unused;", "public partial class Edit { private class Model { public string First { get; set; } = \"\"; } public partial class Inner { [InheritFrom(typeof(Model))] private partial class Request; private static string Get(Request request) => request.With(new Model { First = \"\" }).First; } }", "First"),
        new("a protected internal type for an internal one", "public class Unused;", "public partial class Edit { protected internal class Model { public string First { get; set; } = \"\"; } [InheritFrom(typeof(Model))] internal partial class Request; } internal class Edits { public object Get(Edit.Request request) => request.With(new Edit.Model { First = \"\" }); }", "First"),
        new("a private protected type for a protected one", "public class Unused;", "public partial class Edit { private protected class Model { public string First { get; set; } = \"\"; } [InheritFrom(typeof(Model))] protected partial class Request; public partial class Inner { [InheritFrom(typeof(Model))] private protected partial class Request; } internal partial class Other { [InheritFrom(typeof(Model))] internal partial class Request; } }", "First", "First", "First"),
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

    // An attribute that LaunchPad writes into every project is internal in the assembly the type is from. The copy has that of its own project. One of
    // another library that has the same name here can be another attribute.
    [Test]
    [Arguments("Rocket.Surgery.LaunchPad.Marks", "internal sealed class MarkAttribute : System.Attribute;", 1)]
    [Arguments("Rocket.Surgery.LaunchPad.Marks", "", 0)]
    [Arguments("Sample.Marks", "internal sealed class MarkAttribute(string text) : System.Attribute { public string Text => text; }", 0)]
    public async Task Should_Copy_An_Attribute_Every_Project_Has(string space, string own, int count)
    {
        var contracts = await CompileReferencedAssembly("Sample.Contracts", [], $"namespace {space} {{ internal sealed class MarkAttribute : System.Attribute; }}\n" + Contracts($"public class Model {{ [{space}.Mark] public string? First {{ get; set; }} }}"), TestContext.CancellationToken);
        var result = await Builder
                          .AddCompilationReferences(contracts)
                          .AddSources($"namespace {space} {{ {own} }}", Requests("[InheritFrom(typeof(Model))] public partial class Request;"))
                          .CompileAsync(TestContext.CancellationToken);

        var property = result.FinalCompilation.GetTypeByMetadataName("Sample.Requests.Request")!.GetMembers("First").Single();
        await property.GetAttributes().Count(static z => z.AttributeClass is { Name: "MarkAttribute" }).Should().BeEqualTo(count);
    }

    // What the file of the source says around the type, and what only code of the same project has.
    private static readonly Case[] _files =
    [
        new("an extension method of its own namespace", "namespace Sample { public static class Words { public static string Whisper(this string word) => word; } } namespace Sample.Contracts { public static class Words { public static string Shout(this string word) => word; } public class Model { public string First { get; set; } = \"\"; public string Loud() => First.Shout().Whisper(); } }", "[InheritFrom(typeof(Model))] public partial class Request;", "First"),
        new("a method that hides a property of the base class", "namespace Sample.Contracts { public class Base { public int Most { get; set; } public int Id { get; set; } } public class Model : Base { public new int Most() => 3; public string First { get; set; } = \"\"; } }", "[InheritFrom(typeof(Model))] public partial class Request;", "First", "Id"),
        new("types another generator writes", "using Sample.Late; using Later = Sample.Late.LateType; namespace Sample.Contracts { public class Model { [LateMark] public LateType? First { get; set; } public System.Collections.Generic.List<LateType> All { get; } = []; public Later? Second { get; set; } public LateOfContracts? Third { get; set; } } }", "[InheritFrom(typeof(Model))] public partial class Request;", "First", "Second", "Third"),
        new("a private enum and delegate", "namespace Sample.Contracts { public record Model { private enum State { First, Second } private delegate State Next(State state); private State _state = Model.State.First; private State Current() { Next next = state => state == State.First ? Sample.Contracts.Model.State.Second : state; return next(_state); } public string First { get; set; } = \"\"; } }", "[InheritFrom(typeof(Model))] public partial record Request;", "First"),
        new("the name of a namespace and of a type without one", "public class Alone; namespace Sample.Contracts { public class Model { public string First { get; set; } = nameof(System) + nameof(Alone) + nameof(System.Text) + nameof(Model); } }", "[InheritFrom(typeof(Model))] public partial class Request;", "First"),
        new("a name after an alias", "using T = System.Text; namespace Sample.Contracts { public class Model { public T::StringBuilder First { get; } = new T::StringBuilder(); public global::System.Text.Rune? Second { get; set; } } }", "[InheritFrom(typeof(Model))] public partial class Request;", "Second"),
        new("a warning that is off", "namespace Sample.Contracts { [System.Diagnostics.CodeAnalysis.Experimental(\"SAMPLE1\")] public class New;\n#pragma warning disable SAMPLE1, CS0219 // It is new.\npublic class Model { public New? First { get; set; } public void Run() { var unused = 1; } }\n#pragma warning restore SAMPLE1, CS0219\n}", "[InheritFrom(typeof(Model))] public partial class Request;", "First"),
        new("a condition around the start of a member", "namespace Sample.Contracts { public class Model {\n#if OTHER\npublic int First {\n#else\n    public string? First\n    {\n#endif\n#region Accessors\n        get;\n        set;\n    }\n#endregion\npublic int Count()\n    {\n#if OTHER\n        return 1;\n#else\n        return 2;\n#endif\n    } } }", "[InheritFrom(typeof(Model))] public partial class Request;", "First"),
        new("a generic type of a value that can be null", "namespace Sample.Contracts { public class Page<T> { public T? Item { get; set; } public bool Is(object value) => value is T; } }", "[InheritFrom(typeof(Page<int?>))] public partial class Request;", "Item"),
        new("a generic type of a reference that can be null", "namespace Sample.Contracts { public class Page<T> where T : class? { public T? Item { get; set; }\n/// <summary>Whether it is a <typeparamref name=\"T\" />.</summary>\npublic bool Is(object value) => value is T && value is T item && value as T == item; public string Name => nameof(T) + typeof(T).Name; } }", "[InheritFrom(typeof(Page<System.Collections.Generic.List<string?>?>))] public partial class Request;", "Item"),
        new("the names of generic types", "namespace Sample.Contracts { public class Part<T>; public class Item; public class Page<T> { public string First { get; set; } = nameof(Part<Item>) + nameof(Part<T>) + nameof(Page<T>) + nameof(System.Collections.Generic.List<Item>); } }", "[InheritFrom(typeof(Page<string>))] public partial class Request;", "First"),
        new("an extension method that is imported too", "using System; using System.Linq; namespace Sample.Contracts { public static class Words { public static T? MaxBy<T, TKey>(this System.Collections.Generic.IEnumerable<T> items, Func<T, TKey> key) => items.FirstOrDefault(); } public class Model { public int First { get; set; } public int Most() => new[] { 1, 2 }.MaxBy(z => z); } }", "[InheritFrom(typeof(Model))] public partial class Request;", "First"),
        new("a comment before a directive", "namespace Sample.Contracts { public class Other; public class Model {\n    /// <summary>See <see cref=\"Other\" />.</summary>\n#pragma warning disable CS0169\n    public Other? First { get; set; }\n#region Second\n/// <summary>See <see cref=\"Other\" />.</summary>\n#endregion\npublic Other? Second { get; set; } } }", "[InheritFrom(typeof(Model))] public partial class Request;", "First", "Second"),
        new("a private enum whose values name each other", "namespace Sample.Contracts { public class Model { [System.Flags] private enum State { A = 1, B = 2, All = A | B | State.A } private const State Start = State.All; public int First { get; set; } = (int)Start; } }", "[InheritFrom(typeof(Model))] public partial class Request;", "First"),
        new("what a type argument that can be null can not be named as", "namespace Sample.Contracts { public class Page<T> where T : class? { public T? First { get; set; } public int Which(object value) { switch (value) { case T: return 1; default: return value is (T) ? 2 : 3; } } } }", "[InheritFrom(typeof(Page<string?>))] public partial class Request;", "First"),
        new("an array of an array", "namespace Sample.Contracts { public class Page<T> { public T[] First { get; set; } = new T[2]; public T[][] Second { get; set; } = new T[2][]; public T? Third { get; set; } } }", "[InheritFrom(typeof(Page<int[,]>))] public partial class Request; public class Uses { public int[][,] First { get; } = new Request().First; public int[][][,] Second { get; } = new Request().Second; }", "First", "Second", "Third"),
        new("all warnings off", "namespace Sample.Contracts { [System.Diagnostics.CodeAnalysis.Experimental(\"SAMPLE1\")] public class New;\n#pragma warning disable\npublic class Model { public New? First { get; set; } }\n#pragma warning restore\n}", "[InheritFrom(typeof(Model))] public partial class Request;", "First"),
        new("code without nullable annotations", "\n#nullable disable\nnamespace Sample.Contracts { public class Model { public string First { get; set; } = null; public string Second() { string none = null; return none; } } }", "[InheritFrom(typeof(Model))] public partial class Request;", "First"),
        new("a constant of a base class it does not get", "namespace Sample.Contracts { public class Base { public const int Most = 3; public static int Least() => 1; public int Id { get; set; } } public class Model : Base { public int First { get; set; } = Most + Least(); } public class Other; }", "[InheritFrom(typeof(Model))] public partial class Request : Other;", "First"),
        new("a protected member for a sealed type", "namespace Sample.Contracts { public class Model { protected int Id { get; set; } protected internal int Other { get; set; } private protected int Last { get; set; } public int First { get; set; } } }", "[InheritFrom(typeof(Model))] public sealed partial class Request { public int All => Id + Other + Last; }", "Other", "First"),
        new("interfaces and what copies implement of them", "namespace Sample.Contracts { public interface INamed { string Name { get; } } public interface IModel : INamed { int Id { get; set; } } public interface IRenamed : INamed { new string Name { get; set; } } public class Other { public string Name { get; set; } = \"\"; } }", "[InheritFrom(typeof(IModel))] [InheritFrom(typeof(Other))] public partial record First; [InheritFrom(typeof(IRenamed))] public partial record Second; [InheritFrom(typeof(IModel))] [InheritFrom(typeof(INamed))] public partial record Third; public class Uses { public INamed[] All { get; } = [new First(), new Second(), new Third()]; }", "Id", "Name", "Name", "Name", "Id"),
        new("setters only it can call", "namespace Sample.Contracts { public class Model { public string? Name { get; private set; } public string? Other { get; private init; } public string First { get; set; } = \"\"; } }", "[InheritFrom(typeof(Model))] public partial class Request; [InheritFrom(typeof(Model))] public partial record Second;", "Name", "Other", "First", "Name", "Other", "First"),
        new("extension methods of two namespaces around both", "namespace Sample { public static class Outer { public static int Twice(this int value) => 0; } } namespace Sample.Contracts { public static class Inner { public static int Twice(this int value) => value * 2; } public class Model { public int First { get; set; } public int Most() => 1.Twice(); } namespace Edits { [Rocket.Surgery.LaunchPad.Foundation.InheritFrom(typeof(Model))] public partial class Edit; } } namespace Sample.Others { [Rocket.Surgery.LaunchPad.Foundation.InheritFrom(typeof(Sample.Contracts.Model))] public partial class Edit; }", "public class Unused;", "First", "First"),
        new("accessors and overrides for a sealed type", "namespace Sample.Contracts { public class Base { protected virtual int Last => 1; } public class Model : Base { public int First { get; protected set; } public int Second { get; protected internal set; } public int Third { get; private protected set; } protected override int Last => 2; } public class Other; }", "[InheritFrom(typeof(Model))] public sealed partial class Request : Other { public int All => Last; }", "First", "Second", "Third"),
        new("accessors of protected members for a sealed type", "namespace Sample.Contracts { public class Model { protected internal int A { get; internal set; } protected int B { get; private set; } protected int C { private get; set; } private protected int D { get; private set; } protected internal int E { get; private protected set; } public int First { get; set; } } }", "[InheritFrom(typeof(Model))] public sealed partial class Request { public int All => A + B + C + D + E; }", "A", "E", "First"),
    ];
    private static readonly string[] expected = ["Last"];

    public static IEnumerable<Func<Case>> Files() => _files.Select(static @case => (Func<Case>)( () => @case ));

    [Test]
    [MethodDataSource(nameof(Files))]
    public async Task Should_Compile_For_What_The_File_Of_The_Source_Says(Case @case)
    {
        var result = await Builder
                          .WithGenerator<LateGenerator>()
                          .AddReferences(typeof(Enumerable))
                          .AddSources("#nullable enable\n" + @case.Source, Requests(@case.Target))
                          .CompileAsync(TestContext.CancellationToken);

        await Taken(result).Should().BeEquivalentTo(@case.Taken);
        await Output(result).Diagnostics.Should().BeEmpty();
    }

    // An own property that can't be null doesn't get a value that can, which would be a warning in a file nobody can change.
    [Test]
    [Arguments("public class Model { public string? Name { get; set; } public System.Collections.Generic.List<string?> Names { get; set; } = []; public int? Count { get; set; } public string First { get; set; } = \"\"; }", "class")]
    [Arguments("public record Model(string? Name, System.Collections.Generic.List<string?> Names, int? Count) { public string First { get; set; } = \"\"; }", "record")]
    public async Task Should_Not_Take_Null_For_A_Member_Of_Its_Own_That_Can_Not_Be_Null(string source, string kind)
    {
        var target = $"[InheritFrom(typeof({( kind == "class" ? "Derived" : "Model" )}))] public partial {kind} Request {{ public string Name {{ get; set; }} = \"\"; public System.Collections.Generic.List<string> Names {{ get; set; }} = []; public int Count {{ get; set; }} }}";
        var contracts = source + ( kind == "class" ? " public class Between : Model; public class Derived : Between { public int Last { get; set; } }" : "" );
        // The base class is one the target has none of, so its members are taken but not copied.
        if (kind == "class") target = target.Replace("class Request ", "class Request : Requested ", StringComparison.Ordinal) + " public class Requested;";
        var result = await Builder.AddSources(Contracts(contracts), Requests(target)).CompileAsync(TestContext.CancellationToken);

        await Taken(result).Where(static z => !z.StartsWith("this.", StringComparison.Ordinal)).Should().BeEquivalentTo(kind == "class" ? expected : ["First"]);
    }

    // The source has the member from its base class, so it isn't copied, and the type declares it itself.
    private static readonly (string From, string To, bool IsTaken)[] _nullable =
    [
        ("List<string?>", "IEnumerable<string>", false),
        ("List<string>", "IEnumerable<string?>", true),
        ("Dictionary<string, object?>", "IReadOnlyDictionary<string, object>", false),
        ("List<string>", "List<string?>", false),
        ("List<string>", "List<string>", true),
        ("List<List<string>?>", "IEnumerable<IEnumerable<string>?>", true),
        ("Action<string?>", "Action<string>", true),
        ("Action<string>", "Action<string?>", false),
        ("string?[]", "string[]", false),
        ("string[]", "IEnumerable<string>", true),
        ("string", "string?", true),
        ("[MaybeNull] string", "string", false),
        ("[MaybeNull] string", "string?", true),
        ("int", "int?", true),
        ("[NotNull] string?", "string", true),
        ("[Rocket.Surgery.LaunchPad.Validation.Rules.NotNull] string?", "string", false),
        ("string?", "[AllowNull] string", true),
        ("string?", "[DisallowNull] string?", false),
    ];

    public static IEnumerable<Func<(string From, string To, bool IsTaken)>> Nullable() => _nullable.Select(static z => (Func<(string, string, bool)>)( () => z ));

    [Test]
    [MethodDataSource(nameof(Nullable))]
    public async Task Should_Take_A_Value_That_Fits_What_Can_Be_Null(string from, string to, bool isTaken)
    {
        var result = await WithCollections.AddSources(ValueOf(from), ValueFor(to)).CompileAsync(TestContext.CancellationToken);

        await string.Join(", ", Taken(result)).Should().BeEqualTo(isTaken ? "First, Value" : "this.Value, First");
    }

    [Test]
    [MethodDataSource(nameof(Nullable))]
    public async Task Should_Take_A_Value_Of_A_Referenced_Assembly_That_Fits_What_Can_Be_Null(string from, string to, bool isTaken)
    {
        var contracts = await CompileReferencedAssembly("Sample.Contracts", [typeof(Dictionary<,>), typeof(Rocket.Surgery.LaunchPad.Validation.Rules.NotNullAttribute)], ValueOf(from), TestContext.CancellationToken);
        var result = await WithCollections.AddCompilationReferences(contracts).AddSources(ValueFor(to)).CompileAsync(TestContext.CancellationToken);

        await string.Join(", ", Taken(result)).Should().BeEqualTo(isTaken ? "First, Value" : "this.Value, First");
    }

    private const string CollectionUsings = "using System; using System.Collections.Generic; using System.Diagnostics.CodeAnalysis;\n";

    private GeneratorTestContextBuilder WithCollections => Builder.AddReferences(typeof(Dictionary<,>));

    private static string ValueOf(string type) => CollectionUsings + Contracts($"public class Base {{ {Property(type)} }} public class Model : Base {{ public int First {{ get; set; }} }}");

    private static string ValueFor(string type) => CollectionUsings + Requests($"public class Other; [InheritFrom(typeof(Model))] public partial class Request : Other {{ {Property(type)} }}");

    // The attribute goes before what the property says of itself.
    private static string Property(string type)
    {
        var end = type.StartsWith('[') ? type.IndexOf(']') + 1 : 0;
        return $"{type[..end]} public {type[end..].Trim()} Value {{ get; set; }} = default!;";
    }

    /// <summary>Another generator, whose types the ones of LaunchPad can't see.</summary>
    public sealed class LateGenerator : Microsoft.CodeAnalysis.IIncrementalGenerator
    {
        /// <inheritdoc />
        public void Initialize(Microsoft.CodeAnalysis.IncrementalGeneratorInitializationContext context) =>
            context.RegisterSourceOutput(
                context.CompilationProvider,
                static (output, _) => output.AddSource("Late.g.cs", "#pragma warning disable CS1591\nnamespace Sample.Late { public class LateType; public enum LateKind { First, Second } public class LateMarkAttribute : System.Attribute; public class LateInBoth; } namespace Sample.Contracts { public class LateOfContracts; public class LateInBoth; }")
            );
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
              .Select(static set => set.Right.ToString().StartsWith("this.", StringComparison.Ordinal) ? "this." + set.Left : set.Left.ToString()),
        ];
}
