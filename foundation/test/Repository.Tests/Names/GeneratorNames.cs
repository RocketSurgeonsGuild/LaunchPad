using System.Collections.Concurrent;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Repository.Tests.Names;

/// <summary>
///     The LaunchPad names in the source of the generators, analyzers and code fixes, and in that of the MSBuild task. Each string is read as the
///     compiler computes it, so <c>Namespace + ".SendsAttribute`1"</c> is one name, and its use is read from the code around it.
/// </summary>
internal static partial class GeneratorNames
{
    // In a computed text: a part that isn't a constant.
    private const char Hole = '\uFFFC';

    private static readonly CSharpParseOptions Options = new(LanguageVersion.Preview);

    // Enough to bind Roslyn's own types, which say what a name is compared with. What is missing (Polyfill, MSBuild) is not about names. The other
    // assemblies of the tests stay out, as a type of theirs could make a name of the generators ambiguous.
    private static readonly Lazy<MetadataReference[]> References = new(
        () =>
        [
            .. ( (string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")! )
              .Split(Path.PathSeparator)
              .Where(z => Path.GetDirectoryName(z) == Path.GetDirectoryName(typeof(object).Assembly.Location) || Path.GetFileName(z).StartsWith("Microsoft.CodeAnalysis.", StringComparison.Ordinal))
              .Select(z => (MetadataReference)MetadataReference.CreateFromFile(z)),
        ]
    );

    // A test that changes one file parses the others once.
    private static readonly ConcurrentDictionary<(string Path, string Text), SyntaxTree> Trees = new();

    private static readonly SyntaxTree Usings = CSharpSyntaxTree.ParseText(
        "global using System; global using System.Collections.Generic; global using System.IO; global using System.Linq; global using System.Threading; global using System.Threading.Tasks; global using Rocket.Surgery.LaunchPad.Generation;",
        Options
    );

    /// <summary>
    ///     Collects the names.
    /// </summary>
    /// <param name="files">The files of the repository.</param>
    /// <param name="only">The one file to collect them from, or <see langword="null" /> for all.</param>
    /// <returns>Each place a name is written in.</returns>
    public static IEnumerable<NameLookup> Collect(SourceFiles files, string? only = null)
    {
        // What runs in the compiler or in MSBuild knows LaunchPad only by its names, as it targets netstandard2.0 and references none of it.
        var projects = files.Projects.Where(z => files.All[z.Path] is var text
                                              && ( text.Contains("<IsRoslynComponent>true", StringComparison.Ordinal) || text.Contains("Microsoft.Build.Utilities.Core", StringComparison.Ordinal) ));
        foreach (var project in projects)
        {
            var compilation = Compile(files, project);
            foreach (var lookup in compilation.SyntaxTrees.Where(z => z != Usings).Where(z => only is null || z.FilePath == only).AsParallel().AsOrdered().WithDegreeOfParallelism(4).SelectMany(z => Collect(compilation.GetSemanticModel(z)).ToArray())) yield return lookup;
        }
    }

    /// <summary>
    ///     Compiles a project of generators from its files and the shared ones, as far as the names in it need it.
    /// </summary>
    /// <param name="files">The files of the repository.</param>
    /// <param name="project">The project.</param>
    /// <returns>The compilation, whose trees have the paths of the files.</returns>
    public static CSharpCompilation Compile(SourceFiles files, SourceProject project)
    {
        var paths = files.All.Keys.Where(z => z.EndsWith(".cs", StringComparison.Ordinal) && ( files.ProjectOf(z) == project || IsShared(files, z) ));
        var trees = paths.Select(z => Trees.GetOrAdd((z, files.All[z]), key => CSharpSyntaxTree.ParseText(key.Text, Options, key.Path)));
        return CSharpCompilation.Create(project.AssemblyName, [Usings, .. trees], References.Value, new(OutputKind.DynamicallyLinkedLibrary));
    }

    private static bool IsShared(SourceFiles files, string path) => path.Contains("/Shared/", StringComparison.Ordinal) && files.ProjectOf(path) is null;

    private static IEnumerable<NameLookup> Collect(SemanticModel model)
    {
        foreach (var expression in model.SyntaxTree.GetRoot().DescendantNodes().OfType<ExpressionSyntax>())
        {
            if (Compute(model, expression) is not { } text) continue;

            if (text.Contains(KnownNames.Prefix, StringComparison.Ordinal))
            {
                // Part of a longer text, which is read as one.
                if (expression.Parent is ExpressionSyntax parent && Compute(model, parent) is { }) continue;
                if (expression.Parent is InterpolationSyntax) continue;
                foreach (var lookup in Read(model, expression, text)) yield return lookup;
            }
            else if (expression is LiteralExpressionSyntax
                  // the end of a longer name, whose namespace says whose it is
                  && !( expression.Parent is ExpressionSyntax whole && Compute(model, whole) is { } )
                  && ( ShortTypeName().IsMatch(text) || IsNameOfType(model, expression) ))
            {
                yield return At(expression, text, NameUse.ShortType);
            }
        }

        foreach (var pattern in model.SyntaxTree.GetRoot().DescendantNodes().OfType<RecursivePatternSyntax>())
        {
            if (NamespaceByParts(pattern) is { } ns) yield return At(pattern, ns, NameUse.Namespace);
        }
    }

    // i is { Name: "IOptionalTracking" }, type.Name == "..." or type.Name is "..." or "...", where i and type are the symbol of a type
    private static bool IsNameOfType(SemanticModel model, ExpressionSyntax literal)
    {
        if (literal.Parent is BinaryExpressionSyntax { RawKind: (int)SyntaxKind.EqualsExpression or (int)SyntaxKind.NotEqualsExpression } comparison)
        {
            return IsName(comparison.Left == literal ? comparison.Right : comparison.Left);
        }

        var pattern = literal.Parent;
        while (pattern?.Parent is BinaryPatternSyntax or UnaryPatternSyntax or ParenthesizedPatternSyntax) pattern = pattern.Parent;
        return pattern?.Parent switch
        {
            IsPatternExpressionSyntax test => IsName(test.Expression),
            SubpatternSyntax { ExpressionColon.Expression: IdentifierNameSyntax { Identifier.ValueText: "Name" or "MetadataName" }, Parent.Parent: RecursivePatternSyntax whole } => IsType(model.GetTypeInfo(whole)),
            _ => false,
        };

        bool IsName(ExpressionSyntax other) =>
            other switch
            {
                MemberAccessExpressionSyntax { Name.Identifier.ValueText: "Name" or "MetadataName", Expression: var type } => IsType(model.GetTypeInfo(type)),
                ConditionalAccessExpressionSyntax { WhenNotNull: MemberBindingExpressionSyntax { Name.Identifier.ValueText: "Name" or "MetadataName" }, Expression: var type } => IsType(model.GetTypeInfo(type)),
                _ => false,
            };

        static bool IsType(Microsoft.CodeAnalysis.TypeInfo info) => info.ConvertedType?.Name is nameof(ITypeSymbol) or nameof(INamedTypeSymbol) || info.Type?.Name is nameof(ITypeSymbol) or nameof(INamedTypeSymbol);
    }

    private static IEnumerable<NameLookup> Read(SemanticModel model, ExpressionSyntax expression, string text)
    {
        if (Use(model, expression) is not { } use) yield break;
        var plain = text.StartsWith("global::", StringComparison.Ordinal) ? text["global::".Length..] : text;
        var matches = Name().Matches(plain);
        if (matches is [{ Index: 0 } whole] && whole.Length == plain.Length)
        {
            if (IsWritten(whole.Value) && use is NameUse.Unknown or NameUse.Namespace) yield break;
            // global:: is how generated code names a namespace or a type, which the compiler checks where that code is compiled.
            yield return At(expression, whole.Value, use) with { IsText = plain != text };

            if (use is NameUse.Namespace or NameUse.Assembly or NameUse.Package)
            {
                foreach (var type in TypesBeside(model, expression)) yield return At(expression, type, NameUse.Type) with { In = whole.Value, InUse = use };
            }

            yield break;
        }

        foreach (var name in Expand(model, expression, text)) yield return At(expression, name, use);
        foreach (Match match in matches)
        {
            // Rocket.Surgery.LaunchPad.Foundation.JsonContextManifest.g.cs is a file a generator writes, and Generated a namespace it writes into.
            if (match.Value.EndsWith(".g.cs", StringComparison.Ordinal) || IsWritten(match.Value) || match.Value == KnownNames.Prefix) continue;
            var before = plain[..match.Index];
            // the name of the tool in the attribute that says what generated the code
            if (before.EndsWith("GeneratedCode(\"", StringComparison.Ordinal)) continue;
            yield return At(expression, match.Value, ToldToReference().IsMatch(before) ? NameUse.Package : NameUse.Unknown) with { IsText = true };
        }
    }

    // What the code does with a whole name; null for one that isn't looked up.
    private static NameUse? Use(SemanticModel model, ExpressionSyntax expression)
    {
        SyntaxNode node = expression;
        while (node.Parent is ParenthesizedExpressionSyntax or CastExpressionSyntax) node = node.Parent;
        switch (node.Parent)
        {
            case ArgumentSyntax { Parent: ArgumentListSyntax { Parent: { } call } } argument:
                var method = model.GetSymbolInfo(call) is var info ? info.Symbol ?? info.CandidateSymbols.FirstOrDefault() : null;
                // The names of the files and the tool the generators write are their own, and a resource that isn't there throws.
                if (method is { Name: "AddSource" or "GeneratedCode" or "GetManifestResourceStream" }) return null;
                if (method is { Name: "NamespaceImportDeclaration" }) return NameUse.Namespace;
                if (Parameter(method, argument) is not { } parameter) break;
                if (ByName(parameter.Name) is not NameUse.Unknown and var named) return named;
                if (ComparedInside(model, parameter) is not NameUse.Unknown and var compared) return compared;
                break;

            case BinaryExpressionSyntax { RawKind: (int)SyntaxKind.EqualsExpression or (int)SyntaxKind.NotEqualsExpression } comparison:
                if (Compared(model, comparison.Left == node ? comparison.Right : comparison.Left) is not NameUse.Unknown and var other) return other;
                break;

            case ConstantPatternSyntax { Parent: SubpatternSyntax { ExpressionColon.Expression: { } member } }:
                return ByName(member.ToString());

            case EqualsValueClauseSyntax { Parent: VariableDeclaratorSyntax declarator }:
                return ByName(declarator.Identifier.ValueText);
            default:
                break;
        }

        return model.GetSymbolInfo(expression).Symbol is { } symbol ? ByName(symbol.Name) : NameUse.Unknown;
    }

    // What a method compares the parameter with that takes the name.
    private static NameUse ComparedInside(SemanticModel model, IParameterSymbol parameter)
    {
        if (parameter.ContainingSymbol.DeclaringSyntaxReferences is not [var reference]) return NameUse.Unknown;
        var method = reference.GetSyntax();
        var inside = method.SyntaxTree == model.SyntaxTree ? model : model.Compilation.GetSemanticModel(method.SyntaxTree);
        return method.DescendantNodes()
                     .OfType<BinaryExpressionSyntax>()
                     .Where(z => z.IsKind(SyntaxKind.EqualsExpression))
                     .SelectMany(z => new[] { (Own: z.Left, Other: z.Right), (Own: z.Right, Other: z.Left) })
                     .Where(z => z.Own is IdentifierNameSyntax name && SymbolEqualityComparer.Default.Equals(inside.GetSymbolInfo(name).Symbol, parameter))
                     .Select(z => Compared(inside, z.Other))
                     .FirstOrDefault(z => z != NameUse.Unknown);
    }

    // a.Name == "..." where a is an assembly, ns.ToDisplayString() == "..." where ns is a namespace
    private static NameUse Compared(SemanticModel model, ExpressionSyntax other)
    {
        var receiver = other switch
        {
            InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax access } => access.Expression,
            MemberAccessExpressionSyntax access => access.Expression,
            ConditionalAccessExpressionSyntax access => access.Expression,
            _ => null,
        };
        return other is MemberAccessExpressionSyntax { Name.Identifier.ValueText: "AssemblyName" }
            ? NameUse.Assembly
            : receiver is null ? NameUse.Unknown : model.GetTypeInfo(receiver).Type?.Name switch
            {
                nameof(IAssemblySymbol) or nameof(AssemblyIdentity) => NameUse.Assembly,
                nameof(INamespaceSymbol) or nameof(INamespaceOrTypeSymbol) => NameUse.Namespace,
                nameof(ITypeSymbol) or nameof(INamedTypeSymbol) => NameUse.Type,
                _ => NameUse.Unknown,
            };
    }

    // What the name of a constant, a parameter or a member says it holds.
    private static NameUse? ByName(string name) =>
        name switch
        {
            _ when name.EndsWith("Tool", StringComparison.Ordinal) => null,
            _ when name.EndsWith("Switch", StringComparison.Ordinal) => NameUse.Switch,
            _ when name.EndsWith("Package", StringComparison.OrdinalIgnoreCase) => NameUse.Package,
            _ when name.EndsWith("Assembly", StringComparison.OrdinalIgnoreCase) || name.EndsWith("Library", StringComparison.Ordinal) || name.EndsWith("Assembly.Name", StringComparison.Ordinal) => NameUse.Assembly,
            _ when name.EndsWith("Namespace", StringComparison.OrdinalIgnoreCase) => NameUse.Namespace,
            _ when name.EndsWith("MetadataName", StringComparison.OrdinalIgnoreCase) => NameUse.Type,
            _ => NameUse.Unknown,
        };

    // { Name: "Assigned", ContainingAssembly.Name: "..." }, type.Name == "X" && type.ContainingNamespace... == "...", Is(type, "...", "X")
    private static IEnumerable<string> TypesBeside(SemanticModel model, ExpressionSyntax expression)
    {
        // ("Azure Service Bus", AzureServiceBusPackage, AzureServiceBusOptions)
        if (expression.Parent is ArgumentSyntax { Parent: TupleExpressionSyntax tuple } item)
        {
            return tuple.Arguments.Where(z => z != item).Select(z => Compute(model, z.Expression)).OfType<string>().Where(z => z.StartsWith(KnownNames.Prefix, StringComparison.Ordinal));
        }

        if (expression.Parent is ArgumentSyntax { Parent: ArgumentListSyntax list } own)
        {
            return Use(model, expression) != NameUse.Namespace
                ? []
                : list.Arguments.Where(z => z != own && Parameter(model.GetSymbolInfo(list.Parent!).Symbol, z) is { Name: "name" })
                       .Select(z => Compute(model, z.Expression))
                       .OfType<string>()
                       .Where(z => !z.Contains(Hole, StringComparison.Ordinal));
        }

        // references.FirstOrDefault(a => a.Name == PrimitivesAssembly)?.GetTypeByMetadataName(DomainPrimitive)
        if (expression.FirstAncestorOrSelf<LambdaExpressionSyntax>() is { Parent: ArgumentSyntax { Parent.Parent: InvocationExpressionSyntax { Parent: { } found } search } }
         && found.DescendantNodes()
                 .OfType<InvocationExpressionSyntax>()
                 .FirstOrDefault(z => !search.Span.Contains(z.Span) && z.Expression is MemberBindingExpressionSyntax { Name.Identifier.ValueText: "GetTypeByMetadataName" }) is { ArgumentList.Arguments: [var wanted] }
         && Compute(model, wanted.Expression) is { } inAssembly)
        {
            return [inAssembly];
        }

        SyntaxNode scope = expression;
        while (scope.Parent is PatternSyntax or SubpatternSyntax or PropertyPatternClauseSyntax or ParenthesizedExpressionSyntax or IsPatternExpressionSyntax
            or BinaryExpressionSyntax { RawKind: (int)SyntaxKind.LogicalAndExpression or (int)SyntaxKind.EqualsExpression })
        {
            scope = scope.Parent!;
        }

        return scope.DescendantNodesAndSelf()
                    .Select(
                         node => node switch
                         {
                             SubpatternSyntax { ExpressionColon.Expression: IdentifierNameSyntax { Identifier.ValueText: "Name" or "MetadataName" }, Pattern: ConstantPatternSyntax { Expression: var name } }
                                 => name,
                             BinaryExpressionSyntax { RawKind: (int)SyntaxKind.EqualsExpression, Left: var left, Right: var right } when Compared(model, left) == NameUse.Type => right,
                             _ => null,
                         }
                     )
                    .OfType<ExpressionSyntax>()
                    .Select(name => Compute(model, name))
                    .OfType<string>()
                    .Where(name => !name.StartsWith(KnownNames.Prefix, StringComparison.Ordinal));
    }

    // ns is { Name: "Primitives" } && ns.ContainingNamespace is { Name: "LaunchPad" } && ...
    private static string? NamespaceByParts(RecursivePatternSyntax pattern)
    {
        if (PartName(pattern) != "LaunchPad") return null;
        SyntaxNode scope = pattern;
        while (scope.Parent is IsPatternExpressionSyntax or BinaryExpressionSyntax { RawKind: (int)SyntaxKind.LogicalAndExpression }) scope = scope.Parent!;
        return string.Join('.', scope.DescendantNodes().OfType<RecursivePatternSyntax>().Select(PartName).OfType<string>().Reverse());
    }

    private static string? PartName(RecursivePatternSyntax pattern) =>
        pattern.PropertyPatternClause?.Subpatterns is [{ ExpressionColon.Expression: IdentifierNameSyntax { Identifier.ValueText: "Name" }, Pattern: ConstantPatternSyntax { Expression: LiteralExpressionSyntax name } }]
            ? name.Token.ValueText
            : null;

    private static IParameterSymbol? Parameter(ISymbol? method, ArgumentSyntax argument)
    {
        if (method is not IMethodSymbol { Parameters: var parameters }) return null;
        if (argument.NameColon is { } named) return parameters.FirstOrDefault(z => z.Name == named.Name.Identifier.ValueText);
        var index = ( (BaseArgumentListSyntax)argument.Parent! ).Arguments.IndexOf(argument);
        return index < parameters.Length ? parameters[index] : parameters.LastOrDefault();
    }

    // $"Rocket.Surgery.LaunchPad.Foundation.{name}" for each name of the array whose Select the lambda is given to.
    private static IEnumerable<string> Expand(SemanticModel model, ExpressionSyntax expression, string text)
    {
        if (text.Count(z => z == Hole) != 1) return [];
        var parameters = expression.DescendantNodes().OfType<InterpolationSyntax>().Select(z => model.GetSymbolInfo(z.Expression).Symbol).OfType<IParameterSymbol>();
        return parameters.SelectMany(z => z.ContainingSymbol.DeclaringSyntaxReferences.Select(reference => reference.GetSyntax()))
                         .OfType<LambdaExpressionSyntax>()
                         .Select(
                              z => z.Parent?.Parent?.Parent is InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax { Name.Identifier.ValueText: "Select", Expression: var source } }
                                  ? model.GetSymbolInfo(source).Symbol
                                  : null
                          )
                         .OfType<IFieldSymbol>()
                         .SelectMany(z => z.DeclaringSyntaxReferences)
                         .SelectMany(z => z.GetSyntax().DescendantNodes().OfType<LiteralExpressionSyntax>())
                         .Select(z => text.Replace($"{Hole}", z.Token.ValueText, StringComparison.Ordinal));
    }

    // The text of an expression, with a hole for each part only the running generator knows.
    private static string? Compute(SemanticModel model, ExpressionSyntax expression)
    {
        if (model.GetConstantValue(expression) is { HasValue: true, Value: string constant }) return constant;
        switch (expression)
        {
            case ParenthesizedExpressionSyntax parenthesized:
                return Compute(model, parenthesized.Expression);
            case BinaryExpressionSyntax { RawKind: (int)SyntaxKind.AddExpression } sum:
                var (left, right) = (Compute(model, sum.Left), Compute(model, sum.Right));
                return left is null && right is null ? null : ( left ?? $"{Hole}" ) + ( right ?? $"{Hole}" );
            case InterpolatedStringExpressionSyntax interpolated:
                var text = new StringBuilder();
                foreach (var content in interpolated.Contents)
                {
                    text.Append(content is InterpolationSyntax { Expression: var part } ? Compute(model, part) ?? $"{Hole}" : ( (InterpolatedStringTextSyntax)content ).TextToken.ValueText);
                }

                return text.ToString();
            // static readonly string RegistryName = ...
            case IdentifierNameSyntax or MemberAccessExpressionSyntax when model.GetSymbolInfo(expression).Symbol is IFieldSymbol { IsStatic: true, IsReadOnly: true, Type.SpecialType: SpecialType.System_String } field
                                                                        && field.DeclaringSyntaxReferences is [var reference]
                                                                        && reference.GetSyntax() is VariableDeclaratorSyntax { Initializer.Value: { } value }:
                return Compute(value.SyntaxTree == model.SyntaxTree ? model : model.Compilation.GetSemanticModel(value.SyntaxTree), value);
            default:
                return null;
        }
    }

    // A namespace the generators write into, whose types are none of the solution's. A template's joint in one is looked up as a type.
    private static bool IsWritten(string name) => name.Split('.').Contains("Generated");

    private static NameLookup At(SyntaxNode node, string name, NameUse use)
    {
        var where = Whitespace().Replace(( node.FirstAncestorOrSelf<StatementSyntax>() ?? node.FirstAncestorOrSelf<MemberDeclarationSyntax>() ?? node ).ToString(), " ");
        return new(name, use, node.SyntaxTree.FilePath, node.GetLocation().GetLineSpan().StartLinePosition.Line + 1, where.Length > 160 ? where[..160] + "..." : where);
    }

    [GeneratedRegex(@"Rocket\.Surgery\.LaunchPad(?:\.g\.cs|\.[A-Za-z_]\w*(?:\+[A-Za-z_]\w*)*)*(?:`\d+)?")]
    private static partial Regex Name();

    [GeneratedRegex(@"^[A-Z]\w*(?:Attribute|Joint)$")]
    private static partial Regex ShortTypeName();

    [GeneratedRegex(@"(PackageReference to|reference|references) $")]
    private static partial Regex ToldToReference();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();
}
