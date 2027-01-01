using System.Collections.Immutable;
using System.Runtime.CompilerServices;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Rocket.Surgery.LaunchPad.Generation;

/// <summary>
///     <c>CreateSyntaxProvider</c> for a generator that looks at most types of a project: what was read of a declaration is kept until something
///     that is declared changes.
/// </summary>
/// <remarks>
///     <para>
///         Roslyn gives every declaration to a transform again after every edit, with symbols that are all new: an edit may have changed what any
///         of them means. Most edits are in the body of a method or in a comment and change nothing that is declared, which
///         <see cref="SyntaxTree.IsEquivalentTo" /> can tell without binding anything. After such an edit only the declarations of the edited file
///         are read again.
///     </para>
///     <para>
///         So a transform may read what other files declare: names, types, attributes, constants and base lists. It may not read a method body, the
///         value of a field that isn't a constant, a comment or a position of another file. A partial type with a part in another file is read
///         every time, and a generator says with <c>isKept</c> which results have a position that can be in another file.
///     </para>
/// </remarks>
internal static class DeclarationCache
{
    /// <summary>Reads declarations as <c>CreateSyntaxProvider</c> does.</summary>
    /// <param name="syntax">The syntax provider.</param>
    /// <param name="predicate">Which nodes are read, each the declaration of a type.</param>
    /// <param name="transform">Reads one.</param>
    /// <param name="isKept">Whether a result says nothing of other files but what they declare. Always, where this is left out.</param>
    public static IncrementalValuesProvider<T> CreateDeclarationProvider<T>(
        this SyntaxValueProvider syntax,
        Func<SyntaxNode, CancellationToken, bool> predicate,
        Func<GeneratorSyntaxContext, CancellationToken, T> transform,
        Func<T, bool>? isKept = null
    )
    {
        // Of this generator in one project: the driver of another has its own.
        var read = new ReadDeclarations<T>();
        return syntax.CreateSyntaxProvider(
            predicate,
            (context, cancellationToken) =>
            {
                var declarations = Declarations.Of(context.SemanticModel.Compilation);
                if (read.TryGet(context.Node, declarations, out var kept)) return kept;
                var value = transform(context, cancellationToken);
                if (isKept?.Invoke(value) != false && IsInOneFile(context, cancellationToken)) read.Keep(context.Node, declarations, value);
                return value;
            }
        );
    }

    private static bool IsInOneFile(GeneratorSyntaxContext context, CancellationToken cancellationToken) =>
        context.SemanticModel.GetDeclaredSymbol(context.Node, cancellationToken) is { } symbol && symbol.DeclaringSyntaxReferences.All(z => z.SyntaxTree == context.Node.SyntaxTree);
}

/// <summary>What was read of each declaration, with the declarations of the project it was read from.</summary>
internal sealed class ReadDeclarations<T>
{
    private readonly ConditionalWeakTable<SyntaxNode, Entry> _entries = new();

    /// <summary>What was read of a declaration, where the project still declares the same.</summary>
    public bool TryGet(SyntaxNode node, Declarations declarations, [MaybeNullWhen(false)] out T value)
    {
        var kept = _entries.TryGetValue(node, out var entry) ? entry.Kept : null;
        var isCurrent = kept is { } && kept.Declarations == declarations;
        value = isCurrent ? kept!.Value : default;
        return isCurrent;
    }

    /// <summary>Keeps what was read of a declaration.</summary>
    public void Keep(SyntaxNode node, Declarations declarations, T value) => _entries.GetValue(node, static _ => new()).Kept = new(declarations, value);

    private sealed class Entry
    {
        // Replaced as a whole, so that a thread never sees the value of one compilation with the declarations of another.
        public Kept? Kept { get; set; }
    }

    private sealed record Kept(Declarations Declarations, T Value);
}

/// <summary>What a project declares, as an object that stays the same from one compilation to the next while no declaration changes.</summary>
internal sealed class Declarations
{
    private static readonly ConditionalWeakTable<Compilation, Declarations> OfCompilation = new();

    // The last compilations a file was in. Two files are enough to find the one before: an edit changes one.
    private static readonly ConditionalWeakTable<SyntaxTree, Holder> LastOf = new();

    // An editor asks about a project with and without its generated files in turn, and may have two versions of it.
    private const int Remembered = 4;

    private Declarations() { }

    /// <summary>The declarations of a compilation: those of the one before it, where nothing that is declared changed.</summary>
    /// <param name="compilation">The compilation.</param>
    public static Declarations Of(Compilation compilation) => OfCompilation.GetValue(compilation, static z => Find(z));

    private static Declarations Find(Compilation compilation)
    {
        ImmutableArray<SyntaxTree> trees = [.. compilation.SyntaxTrees];
        var found = trees
                   .Take(2)
                   .SelectMany(static z => LastOf.TryGetValue(z, out var holder) ? holder.Last : [])
                   .FirstOrDefault(z => DeclaresTheSame(z, compilation, trees));
        var current = new Snapshot(found?.Declarations ?? new(), compilation.AssemblyName, compilation.Options, found?.References ?? [.. compilation.References.Select(Held)], trees);
        foreach (var tree in trees.Take(2)) LastOf.GetValue(tree, static _ => new()).Add(current);
        return current.Declarations;
    }

    private static bool DeclaresTheSame(Snapshot last, Compilation compilation, ImmutableArray<SyntaxTree> trees)
    {
        if (last.Trees.Length != trees.Length || last.AssemblyName != compilation.AssemblyName || !last.Options.Equals(compilation.Options) || !HasReferences(last, compilation)) return false;
        for (var i = 0; i < trees.Length; i++)
        {
            if (trees[i] == last.Trees[i]) continue;
            if (trees[i].FilePath != last.Trees[i].FilePath || !trees[i].Options.Equals(last.Trees[i].Options) || !DeclareTheSame(last.Trees[i], trees[i])) return false;
        }

        return true;
    }

    // A referenced project's compilation is an old one as soon as that project is edited, and isn't kept for this.
    private static object Held(MetadataReference reference) => reference is CompilationReference ? new WeakReference<MetadataReference>(reference) : reference;

    private static bool HasReferences(Snapshot last, Compilation compilation) =>
        last.References.Length == compilation.References.Count()
     && last.References.Zip(compilation.References, static (held, reference) => held is WeakReference<MetadataReference> weak ? weak.TryGetTarget(out var target) && target.Equals(reference) : held.Equals(reference)).All(static z => z);

    private static bool DeclareTheSame(SyntaxTree last, SyntaxTree tree)
    {
        if (tree.IsEquivalentTo(last, true)) return true;
        // Roslyn takes each top-level statement for a declaration. They declare nothing another file sees, and are where an application is written.
        return last.GetRoot() is CompilationUnitSyntax before
         && tree.GetRoot() is CompilationUnitSyntax after
         && before.Members.Any(SyntaxKind.GlobalStatement)
         && after.Members.Any(SyntaxKind.GlobalStatement)
         && SyntaxFactory.AreEquivalent(WithoutStatements(before), WithoutStatements(after), true);
    }

    private static CompilationUnitSyntax WithoutStatements(CompilationUnitSyntax file) => file.WithMembers([.. file.Members.Where(static z => z is not GlobalStatementSyntax)]);

    private sealed class Holder
    {
        private ImmutableArray<Snapshot> _last = [];

        // The newest first.
        public ImmutableArray<Snapshot> Last => _last;

        // Two versions of the same declarations are one: the older has the files as they no longer are.
        public void Add(Snapshot snapshot) =>
            ImmutableInterlocked.Update(ref _last, static (last, added) => [added, .. last.Where(z => z.Declarations != added.Declarations).Take(Remembered - 1)], snapshot);
    }

    // No compilation, which would keep all of its symbols.
    private sealed record Snapshot(Declarations Declarations, string? AssemblyName, CompilationOptions Options, ImmutableArray<object> References, ImmutableArray<SyntaxTree> Trees);
}

/// <summary>Something that is read of a whole project, kept until something that is declared changes.</summary>
/// <remarks>Of the source it may be read only from what <see cref="DeclarationCache" /> says.</remarks>
internal sealed class ReadOfProject<T>
{
    private readonly ConditionalWeakTable<Declarations, StrongBox<T>> _values = new();

    /// <summary>What was read of a project that declares the same, or else what <paramref name="read" /> does now.</summary>
    public T Of(Compilation compilation, Func<T> read) => _values.GetValue(Declarations.Of(compilation), _ => new(read())).Value!;
}
