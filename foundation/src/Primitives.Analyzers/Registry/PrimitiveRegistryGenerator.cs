using System.Collections.Immutable;
using System.Text;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;

using Rocket.Surgery.LaunchPad.Primitives.Analyzers.Emit;
using Rocket.Surgery.LaunchPad.Primitives.Analyzers.Model;

namespace Rocket.Surgery.LaunchPad.Primitives.Analyzers.Registry;

/// <summary>
///     Writes what an application needs to know about every domain primitive it declares or references:
///     <list type="bullet">
///         <item>
///             the registry the Joints Primitives writes into an application as templates read (<c>LaunchPadPrimitives</c>): the description
///             of every domain primitive and value object, the representations the application chose, and when the EF Core template asks
///             for them, the DbContexts and a value converter per domain primitive. Nothing is written unless the project declares
///             <c>LaunchPadPrimitives</c> in source, which the templates do;
///         </item>
///         <item>a Dapper type handler per domain primitive, registered by a module initializer, when the project references Dapper;</item>
///         <item><c>AddLaunchPadPrimitivesInstrumentation()</c> for OpenTelemetry's builders, when the project references OpenTelemetry.</item>
///     </list>
/// </summary>
/// <remarks>
///     A domain primitive of the project itself is found by its primitive attribute (the domain primitive generator completes it in the same
///     run, so its interfaces aren't there yet); one of a referenced assembly by the <c>IDomainPrimitive</c> interface it implements.
/// </remarks>
[Generator(LanguageNames.CSharp)]
public sealed class PrimitiveRegistryGenerator : IIncrementalGenerator
{
    private const string RegistryNamespace = "Rocket.Surgery.LaunchPad.Primitives.Generated";
    private const string RegistryName = RegistryNamespace + ".LaunchPadPrimitives";
    private const string Library = "Rocket.Surgery.LaunchPad.Primitives";

    // It goes through every type of the referenced assemblies that use the library.
    private static readonly ReadOfProject<RegistryModel> References = new();

    /// <inheritdoc />
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var representations = context.AnalyzerConfigOptionsProvider.Select(
            static (provider, _) => (
                OpenApi: Option(provider.GlobalOptions, "LaunchPadPrimitivesOpenApiRepresentation", "Component"),
                GraphQL: Option(provider.GlobalOptions, "LaunchPadPrimitivesGraphQLRepresentation", "Value")
            )
        );

        // The project's own types are read a declaration at a time, so an edit re-reads only the candidates (a type with an attribute or a base
        // list) instead of every type of the project; what the compilation decides (the flags, the registry's partial methods, the referenced
        // assemblies' types, whose symbols outlive an edit) is read from it.
        var local = context.SyntaxProvider
                           .CreateDeclarationProvider(
                                static (node, _) => ( node is TypeDeclarationSyntax { AttributeLists.Count: > 0 } or TypeDeclarationSyntax { BaseList: { } } ) && node.Has(Feature.Primitives),
                                static (syntax, cancellationToken) => ReadLocal(syntax, cancellationToken)
                            )
                           .Where(static entry => entry is not null)
                           .Select(static (entry, _) => entry!)
                           .Collect()
                           .WithTrackingName("PrimitiveRegistryLocalTypes");
        var model = context
                   .CompilationProvider.Select(static (compilation, cancellationToken) => References.Of(compilation, () => Read(compilation, cancellationToken)))
                   .WithTrackingName("PrimitiveRegistryReferences")
                   .Combine(local)
                   .Select(static (pair, _) => Merge(pair.Left, pair.Right))
                   .WithTrackingName("PrimitiveRegistry");
        context.RegisterSourceOutput(
            model.Combine(representations),
            static (production, input) =>
            {
                var (registry, (openApi, graphQL)) = input;
                if (registry.HasRegistry) production.AddSource("LaunchPadPrimitives.g.cs", Text(WriteRegistry(registry, openApi, graphQL)));
                if (registry.HasDapper) production.AddSource("LaunchPadPrimitivesDapper.g.cs", Text(WriteDapper(registry)));
                if (registry.HasMetrics || registry.HasTracing) production.AddSource("LaunchPadPrimitivesInstrumentation.g.cs", Text(WriteInstrumentation(registry)));
            }
        );
    }

    private static SourceText Text(string source) => SourceText.From(source, Encoding.UTF8);

    private static string Option(AnalyzerConfigOptions options, string name, string fallback) =>
        options.TryGetValue($"build_property.{name}", out var value) && !string.IsNullOrWhiteSpace(value) ? value.Trim() : fallback;

    // MemberClasses: the classes of a closed smart enum's members, the runtime type of each member, which Dapper looks a handler up by when a
    // parameter's type isn't known (DynamicParameters, an object-typed property). A list parameter never uses a handler: its items must be
    // passed as their values.
    private sealed record PrimitiveEntry(string Type, string Value, bool IsGuidStrongId, bool IsStrongId, EquatableArray<string> MemberClasses);

    // A domain primitive or a value object with the System.Text.Json converter it names: the one the domain primitive generator writes into a
    // type of this project, which only the name says, or the one the [JsonConverter] of a referenced type names.
    private sealed record JsonEntry(string Type, string Converter);

    private sealed record RegistryModel(
        bool HasRegistry,
        bool HasDapper,
        bool HasMetrics,
        bool HasTracing,
        EquatableArray<PrimitiveEntry> Primitives,
        EquatableArray<string> ValueObjects,
        EquatableArray<string> DbContexts,
        string? DbContextParameter,
        string? ConverterParameter,
        EquatableArray<JsonEntry> JsonConverters,
        string? JsonParameter
    );

    // One type of the project: a domain primitive, a value object or a DbContext.
    private sealed record LocalEntry(PrimitiveEntry? Primitive, string? ValueObject, string? DbContext, JsonEntry? Json = null);

    private static LocalEntry? ReadLocal(GeneratorSyntaxContext syntax, CancellationToken cancellationToken)
    {
        var declaration = (TypeDeclarationSyntax)syntax.Node;
        if (syntax.SemanticModel.GetDeclaredSymbol(declaration, cancellationToken) is not INamedTypeSymbol type) return null;
        // A partial type is read once, from its first declaration.
        if (type.DeclaringSyntaxReferences is not [var first, ..] || first.SyntaxTree != declaration.SyntaxTree || first.Span != declaration.Span) return null;
        if (type is not { IsGenericType: false, IsFileLocal: false, TypeKind: TypeKind.Class or TypeKind.Struct }) return null;

        var compilation = syntax.SemanticModel.Compilation;
        if (!compilation.IsSymbolAccessibleWithin(type, compilation.Assembly)) return null;
        var name = type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        var dbContext = type is { TypeKind: TypeKind.Class, IsAbstract: false } && DerivesFromDbContext(type) ? name : null;
        if (!IsCompleted(type, cancellationToken)) return dbContext is null ? null : new(null, null, dbContext);
        // The converter the domain primitive generator writes into the type, which isn't there yet: {Type}.{Type}JsonConverter.
        var json = new JsonEntry(name, $"{name}.{Identifiers.Escape(type.Name + "JsonConverter")}");
        if (IsValueObject(type)) return new(null, name, dbContext, json);
        var primitive = Entry(type, name, compilation, cancellationToken);
        return primitive is null && dbContext is null ? null : new(primitive, null, dbContext, primitive is null ? null : json);
    }

    private static PrimitiveEntry? Entry(INamedTypeSymbol type, string name, Compilation compilation, CancellationToken cancellationToken)
    {
        if (PrimitiveReader.PrimitiveValueOf(type, compilation) is not { } value) return null;
        var isStrongId = IsStrongId(type);
        var memberClasses = new List<string>();
        foreach (var memberClass in SmartEnumSyntax.SmartEnumMemberClasses(type, compilation, cancellationToken))
        {
            memberClasses.Add($"{name}.{memberClass}");
        }

        return new(name, ValueTypeInfo.From(value).Display, isStrongId && value.MetadataName == "Guid", isStrongId, memberClasses.ToEquatableArray());
    }

    private static bool DerivesFromDbContext(INamedTypeSymbol type)
    {
        for (var current = type.BaseType; current is not null; current = current.BaseType)
        {
            if (current is { Name: "DbContext", ContainingNamespace: { Name: "EntityFrameworkCore", ContainingNamespace: { Name: "Microsoft", ContainingNamespace.IsGlobalNamespace: true } } }) return true;
        }

        return false;
    }

    // The registry of the compilation with the project's own types added, each list in order.
    private static RegistryModel Merge(RegistryModel references, ImmutableArray<LocalEntry> local)
    {
        if (!references.HasRegistry && !references.HasDapper) return references;
        var primitives = references.Primitives.Concat(local.Where(static z => z.Primitive is { }).Select(static z => z.Primitive!));
        var valueObjects = references.ValueObjects.Concat(local.Where(static z => z.ValueObject is { }).Select(static z => z.ValueObject!));
        var dbContexts = references.DbContextParameter is null
            ? references.DbContexts
            : references.DbContexts.Concat(local.Where(static z => z.DbContext is { }).Select(static z => z.DbContext!));
        return references with
        {
            Primitives = primitives.OrderBy(static z => z.Type, StringComparer.Ordinal).ToEquatableArray(),
            ValueObjects = valueObjects.OrderBy(static z => z, StringComparer.Ordinal).ToEquatableArray(),
            DbContexts = dbContexts.OrderBy(static z => z, StringComparer.Ordinal).ToEquatableArray(),
            JsonConverters = references.JsonParameter is null
                ? references.JsonConverters
                : references.JsonConverters.Concat(local.Where(static z => z.Json is { }).Select(static z => z.Json!)).OrderBy(static z => z.Type, StringComparer.Ordinal).ToEquatableArray(),
        };
    }

    // The flags, the registry's partial methods and the types of the referenced assemblies; the project's own types are LocalEntry.
    private static RegistryModel Read(Compilation compilation, CancellationToken cancellationToken)
    {
        var registry = compilation.GetTypeByMetadataName(RegistryName) is { DeclaringSyntaxReferences.Length: > 0 } declared ? declared : null;
        var primitivesReferenced = compilation.Has(Feature.Primitives) && compilation.GetTypeByMetadataName(Library + ".IDomainPrimitive`2") is not null;
        var hasDapper = primitivesReferenced && compilation.GetTypeByMetadataName("Dapper.SqlMapper") is not null;
        var hasMetrics = primitivesReferenced && compilation.GetTypeByMetadataName("OpenTelemetry.Metrics.MeterProviderBuilder") is not null;
        var hasTracing = primitivesReferenced && compilation.GetTypeByMetadataName("OpenTelemetry.Trace.TracerProviderBuilder") is not null;
        if (!primitivesReferenced || registry is null && !hasDapper)
        {
            return new(
                false,
                false,
                hasMetrics,
                hasTracing,
                EquatableArray<PrimitiveEntry>.Empty,
                EquatableArray<string>.Empty,
                EquatableArray<string>.Empty,
                null,
                null,
                EquatableArray<JsonEntry>.Empty,
                null
            );
        }

        var jsonParameter = VisitorOf(registry, "ForEachJsonConverter");
        var (primitives, valueObjects, jsonConverters) = ReferencedPrimitives(compilation, jsonParameter is not null, cancellationToken);
        var dbContext = compilation.GetTypeByMetadataName("Microsoft.EntityFrameworkCore.DbContext");
        var dbContextParameter = dbContext is null ? null : VisitorOf(registry, "ForEachDbContext");
        return new(
            registry is not null,
            hasDapper,
            hasMetrics,
            hasTracing,
            primitives,
            valueObjects,
            dbContextParameter is null ? EquatableArray<string>.Empty : ReferencedDbContexts(compilation, dbContext!, cancellationToken),
            dbContextParameter,
            VisitorOf(registry, "ForEachConverter"),
            jsonConverters,
            jsonParameter
        );
    }

    // The type of the visitor a template's registry declares a partial method for; null when it declares none, so nothing is written for it.
    private static string? VisitorOf(INamedTypeSymbol? registry, string method) =>
        registry?.GetMembers(method).OfType<IMethodSymbol>().FirstOrDefault() is { IsPartialDefinition: true, Parameters: [var visitor] }
            ? visitor.Type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)
            : null;

    // A record struct of a referenced assembly isn't a record in metadata (only a record class has a <Clone>$ to tell), so the interfaces decide.
    private static (EquatableArray<PrimitiveEntry> Primitives, EquatableArray<string> ValueObjects, EquatableArray<JsonEntry> JsonConverters) ReferencedPrimitives(
        Compilation compilation,
        bool withJson,
        CancellationToken cancellationToken
    )
    {
        var primitives = new List<PrimitiveEntry>();
        var valueObjects = new List<string>();
        var jsonConverters = new List<JsonEntry>();
        foreach (var type in ReferencedTypes(compilation, Library, cancellationToken))
        {
            if (type is not { IsGenericType: false, IsFileLocal: false, TypeKind: TypeKind.Class or TypeKind.Struct }) continue;
            if (!compilation.IsSymbolAccessibleWithin(type, compilation.Assembly)) continue;
            var name = type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
            if (IsValueObject(type)) valueObjects.Add(name);
            else if (Entry(type, name, compilation, cancellationToken) is { } primitive) primitives.Add(primitive);
            else continue;
            if (withJson && ReferencedJsonConverter(type, compilation) is { } converter) jsonConverters.Add(new(name, converter));
        }

        return (
            primitives.OrderBy(static z => z.Type, StringComparer.Ordinal).ToEquatableArray(),
            valueObjects.OrderBy(static z => z, StringComparer.Ordinal).ToEquatableArray(),
            jsonConverters.OrderBy(static z => z.Type, StringComparer.Ordinal).ToEquatableArray()
        );
    }

    // The converter the [JsonConverter] of a referenced type names, where this project can create one of it for the type.
    private static string? ReferencedJsonConverter(INamedTypeSymbol type, Compilation compilation)
    {
        foreach (var attribute in type.GetAttributes())
        {
            if (attribute.AttributeClass is not { Name: "JsonConverterAttribute" } attributeClass
             || attributeClass.ContainingNamespace?.ToDisplayString() != "System.Text.Json.Serialization")
            {
                continue;
            }

            if (attribute.ConstructorArguments is not [{ Value: INamedTypeSymbol { IsGenericType: false, IsAbstract: false } converter }]) return null;
            if (!compilation.IsSymbolAccessibleWithin(converter, compilation.Assembly)) return null;
            if (!converter.InstanceConstructors.Any(z => z.Parameters.IsEmpty && compilation.IsSymbolAccessibleWithin(z, compilation.Assembly))) return null;
            for (var current = converter.BaseType; current is not null; current = current.BaseType)
            {
                if (current is { Name: "JsonConverter", TypeArguments: [var converted] } && SymbolEqualityComparer.Default.Equals(converted, type))
                    return converter.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
            }

            return null;
        }

        return null;
    }

    private static EquatableArray<string> ReferencedDbContexts(Compilation compilation, INamedTypeSymbol dbContext, CancellationToken cancellationToken) =>
        ReferencedTypes(compilation, "Microsoft.EntityFrameworkCore", cancellationToken)
           .Where(static z => z is { TypeKind: TypeKind.Class, IsAbstract: false, IsGenericType: false, IsFileLocal: false })
           .Where(z => compilation.IsSymbolAccessibleWithin(z, compilation.Assembly) && DerivesFrom(z, dbContext))
           .Select(static z => z.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat))
           .OrderBy(static z => z, StringComparer.Ordinal)
           .ToEquatableArray();

    // What the domain primitive generator completes in this compilation: a smart enum that is a closed class or a record struct (never a record
    // class), and any other kind on a record.
    private static bool IsCompleted(INamedTypeSymbol type, CancellationToken cancellationToken) =>
        PrimitiveKind(type) == "SmartEnum"
            ? type is { TypeKind: TypeKind.Struct, IsRecord: true }
           || type is { TypeKind: TypeKind.Class, IsRecord: false } && SmartEnumSyntax.IsClosed(type, cancellationToken)
            : type.IsRecord;

    private static bool IsValueObject(INamedTypeSymbol type)
    {
        foreach (var candidate in type.AllInterfaces)
        {
            if (candidate is { Name: "IValueObject", TypeArguments.Length: 1 } && candidate.ContainingNamespace?.ToDisplayString() == Library) return true;
        }

        var kind = PrimitiveKind(type);
        return kind is "ValueObject" or "Money" or "DateRange" or "TimeRange";
    }

    private static bool IsStrongId(INamedTypeSymbol type)
    {
        foreach (var candidate in type.AllInterfaces)
        {
            if (candidate is { Name: "IStrongId", TypeArguments.Length: 2 } && candidate.ContainingNamespace?.ToDisplayString() == Library) return true;
        }

        return PrimitiveKind(type) == "StrongId";
    }

    // The kind of a domain primitive of this compilation, from its primitive attribute.
    private static string? PrimitiveKind(INamedTypeSymbol type)
    {
        if (!PrimitiveReader.MayBePrimitive(type)) return null;
        foreach (var attribute in type.GetAttributes())
        {
            if (PrimitiveReader.IsPrimitiveAttribute(attribute.AttributeClass)) return PrimitiveReader.KindOf(attribute.AttributeClass!);
        }

        return null;
    }

    // The types of every referenced assembly that is the library or references it (by its assembly name).
    private static IEnumerable<INamedTypeSymbol> ReferencedTypes(Compilation compilation, string library, CancellationToken cancellationToken)
    {
        foreach (var assembly in compilation.SourceModule.ReferencedAssemblySymbols)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (assembly.Name != library && !assembly.References(library)) continue;
            foreach (var type in AssemblyTypes.Of(assembly, cancellationToken))
            {
                yield return type;
            }
        }
    }

    private static bool DerivesFrom(INamedTypeSymbol type, INamedTypeSymbol baseType)
    {
        for (var current = type.BaseType; current is not null; current = current.BaseType)
        {
            if (SymbolEqualityComparer.Default.Equals(current, baseType)) return true;
        }

        return false;
    }

    private static string ConverterName(string type) =>
        new string([.. type.Replace("global::", "").Select(static c => char.IsLetterOrDigit(c) ? c : '_')]) + "ValueConverter";

    private static string WriteRegistry(RegistryModel model, string openApi, string graphQL)
    {
        var writer = new SourceWriter();
        writer.Line("// <auto-generated/>");
        writer.Line("#nullable enable");
        writer.Open($"namespace {RegistryNamespace}");
        writer.Open("internal static partial class LaunchPadPrimitives");
        writer.Line("/// <summary>LaunchPadPrimitivesOpenApiRepresentation: Component (a named schema) or Inline (the value's schema in place).</summary>");
        writer.Line($"public const string OpenApiRepresentation = {Names.Literal(openApi)};");
        writer.Line();
        writer.Line("/// <summary>LaunchPadPrimitivesGraphQLRepresentation: Value (the scalar of the value, ID for a strong ID) or Named (a scalar named after the domain primitive).</summary>");
        writer.Line($"public const string GraphQLRepresentation = {Names.Literal(graphQL)};");
        writer.Line();
        writer.Line("/// <summary>Every domain primitive with one value the application declares or references.</summary>");
        writer.Line($"public static global::System.Collections.Generic.IReadOnlyList<{Names.Description}> All {{ get; }} =");
        writer.Line("[");
        foreach (var primitive in model.Primitives)
        {
            writer.Line($"    {primitive.Type}.Description,");
        }

        writer.Line("];");
        writer.Line();
        writer.Line("/// <summary>Every value object the application declares or references.</summary>");
        writer.Line($"public static global::System.Collections.Generic.IReadOnlyList<{Names.ValueObjectDescription}> ValueObjects {{ get; }} =");
        writer.Line("[");
        foreach (var valueObject in model.ValueObjects)
        {
            writer.Line($"    {valueObject}.Description,");
        }

        writer.Line("];");
        if (model.DbContextParameter is { } dbContextParameter)
        {
            writer.Line();
            writer.Open($"static partial void ForEachDbContext({dbContextParameter} visitor)");
            foreach (var dbContext in model.DbContexts)
            {
                writer.Line($"visitor.Visit<{dbContext}>();");
            }

            writer.Close();
        }

        if (model.ConverterParameter is { } converterParameter)
        {
            writer.Line();
            writer.Open($"static partial void ForEachConverter({converterParameter} visitor)");
            foreach (var primitive in model.Primitives)
            {
                writer.Line(
                    primitive.IsGuidStrongId
                        ? $"visitor.VisitGuidStrongId<{primitive.Type}, LaunchPadPrimitivesValueConverters.{ConverterName(primitive.Type)}>();"
                        : $"visitor.Visit<{primitive.Type}, {primitive.Value}, LaunchPadPrimitivesValueConverters.{ConverterName(primitive.Type)}>();"
                );
            }

            writer.Close();
        }

        if (model.JsonParameter is { } jsonParameter)
        {
            writer.Line();
            writer.Open($"static partial void ForEachJsonConverter({jsonParameter} visitor)");
            foreach (var entry in model.JsonConverters)
            {
                writer.Line($"visitor.Visit<{entry.Type}, {entry.Converter}>();");
            }

            writer.Close();
        }

        writer.Close();
        if (model.ConverterParameter is not null)
        {
            writer.Line();
            writer.Line("/// <summary>A value converter per domain primitive: an expression tree can't call a static abstract member, so each names its type.</summary>");
            writer.Line($"[{Names.GeneratedCode}, global::Microsoft.CodeAnalysis.Embedded, global::System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]");
            writer.Open("internal static class LaunchPadPrimitivesValueConverters");
            foreach (var primitive in model.Primitives)
            {
                var name = ConverterName(primitive.Type);
                writer.Line(
                    $"public sealed class {name}() : global::Microsoft.EntityFrameworkCore.Storage.ValueConversion.ValueConverter<{primitive.Type}, {primitive.Value}>(value => value.Value, value => {primitive.Type}.Create(value), LaunchPadPrimitivesEntityFramework.Hints({primitive.Type}.Description));"
                );
            }

            writer.Close();
        }

        writer.Close();
        return writer.ToString();
    }

    private static string WriteDapper(RegistryModel model)
    {
        var writer = new SourceWriter();
        writer.Line("// <auto-generated/>");
        writer.Line("#nullable enable");
        writer.Open("namespace Rocket.Surgery.LaunchPad.Primitives.Generated");
        writer.Line("/// <summary>Registers a Dapper type handler for every domain primitive the assembly declares or references, when it loads.</summary>");
        writer.Line($"[{Names.GeneratedCode}, global::Microsoft.CodeAnalysis.Embedded, global::System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]");
        writer.Open("internal static class LaunchPadPrimitivesDapper");
        writer.Line("[global::System.Runtime.CompilerServices.ModuleInitializer]");
        writer.Open("internal static void Register()");
        foreach (var primitive in model.Primitives)
        {
            if (primitive.MemberClasses.Length == 0)
            {
                writer.Line($"global::Dapper.SqlMapper.AddTypeHandler(new DomainPrimitiveTypeHandler<{primitive.Type}, {primitive.Value}>());");
                continue;
            }

            // Dapper looks a handler up by a value's runtime type when a parameter's type isn't known (DynamicParameters, an object-typed
            // property), and a closed smart enum's member is an instance of its own class: the smart enum's handler handles each of them too.
            // A list parameter never uses a handler, so its items must be passed as their values.
            writer.Open();
            writer.Line($"var handler = new DomainPrimitiveTypeHandler<{primitive.Type}, {primitive.Value}>();");
            writer.Line("global::Dapper.SqlMapper.AddTypeHandler(handler);");
            foreach (var memberClass in primitive.MemberClasses)
            {
                writer.Line($"global::Dapper.SqlMapper.AddTypeHandler(typeof({memberClass}), handler);");
            }

            writer.Close();
        }

        writer.Close();
        writer.Close();
        writer.Line();
        writer.Line("/// <summary>Stores a domain primitive as its value, and reads it back through its rules.</summary>");
        writer.Line($"[{Names.GeneratedCode}, global::Microsoft.CodeAnalysis.Embedded, global::System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]");
        writer.Line("internal sealed class DomainPrimitiveTypeHandler<TPrimitive, TValue> : global::Dapper.SqlMapper.TypeHandler<TPrimitive>");
        writer.Line($"    where TPrimitive : {Names.Primitives}.IDomainPrimitive<TPrimitive, TValue>");
        writer.Line("    where TValue : notnull");
        writer.Open();
        writer.Line("public override void SetValue(global::System.Data.IDbDataParameter parameter, TPrimitive? value) =>");
        writer.Line("    parameter.Value = value is null || value.IsDefault ? global::System.DBNull.Value : value.Value;");
        writer.Line();
        writer.Open("public override TPrimitive? Parse(object value)");
        writer.Line("if (value is null or global::System.DBNull) return default;");
        writer.Line("var typed = value switch");
        writer.Open();
        writer.Line("TValue same => same,");
        writer.Line("string text when typeof(TValue) == typeof(global::System.Guid) => (TValue)(object)global::System.Guid.Parse(text),");
        writer.Line("byte[] bytes when typeof(TValue) == typeof(global::System.Guid) => (TValue)(object)new global::System.Guid(bytes),");
        writer.Line("global::System.DateTime date when typeof(TValue) == typeof(global::System.DateOnly) => (TValue)(object)global::System.DateOnly.FromDateTime(date),");
        writer.Line("global::System.DateTime time when typeof(TValue) == typeof(global::System.TimeOnly) => (TValue)(object)global::System.TimeOnly.FromDateTime(time),");
        writer.Line("global::System.TimeSpan span when typeof(TValue) == typeof(global::System.TimeOnly) => (TValue)(object)global::System.TimeOnly.FromTimeSpan(span),");
        // A provider that stores dates and times as text (SQLite) reads them back as strings.
        writer.Line("string text when typeof(TValue) == typeof(global::System.DateOnly) => (TValue)(object)global::System.DateOnly.Parse(text, global::System.Globalization.CultureInfo.InvariantCulture),");
        writer.Line("string text when typeof(TValue) == typeof(global::System.TimeOnly) => (TValue)(object)global::System.TimeOnly.Parse(text, global::System.Globalization.CultureInfo.InvariantCulture),");
        writer.Line("global::System.DateTime moment when typeof(TValue) == typeof(global::System.DateTimeOffset) => (TValue)(object)new global::System.DateTimeOffset(global::System.DateTime.SpecifyKind(moment, global::System.DateTimeKind.Utc)),");
        writer.Line("string text when typeof(TValue) == typeof(global::System.DateTimeOffset) => (TValue)(object)global::System.DateTimeOffset.Parse(text, global::System.Globalization.CultureInfo.InvariantCulture),");
        writer.Line("global::System.IConvertible convertible => (TValue)convertible.ToType(typeof(TValue), global::System.Globalization.CultureInfo.InvariantCulture),");
        writer.Line("_ => throw new global::System.Data.DataException($\"A {value.GetType()} can't be read as a {typeof(TPrimitive).Name}.\"),");
        writer.Close(";");
        writer.Line($"return TPrimitive.TryCreate(typed, out var result, out var error) ? result : throw new global::System.Data.DataException($\"[{{error.Code}}] {{error.Message}}\");");
        writer.Close();
        writer.Close();
        writer.Close();
        return writer.ToString();
    }

    private static string WriteInstrumentation(RegistryModel model)
    {
        var writer = new SourceWriter();
        writer.Line("// <auto-generated/>");
        writer.Line("#nullable enable");
        if (model.HasMetrics)
        {
            writer.Open("namespace OpenTelemetry.Metrics");
            writer.Line("/// <summary>The metrics of Rocket.Surgery.LaunchPad.Primitives.</summary>");
            writer.Line($"[{Names.GeneratedCode}, global::Microsoft.CodeAnalysis.Embedded, global::System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]");
            writer.Open("internal static class LaunchPadPrimitivesMeterProviderBuilderExtensions");
            writer.Line("/// <summary>Collects the validation and creation counters of domain primitives.</summary>");
            writer.Line("public static global::OpenTelemetry.Metrics.MeterProviderBuilder AddLaunchPadPrimitivesInstrumentation(this global::OpenTelemetry.Metrics.MeterProviderBuilder builder) =>");
            writer.Line($"    builder.AddMeter({Names.Instrumentation}.Name);");
            writer.Close();
            writer.Close();
        }

        if (model.HasTracing)
        {
            writer.Open("namespace OpenTelemetry.Trace");
            writer.Line("/// <summary>The traces of Rocket.Surgery.LaunchPad.Primitives.</summary>");
            writer.Line($"[{Names.GeneratedCode}, global::Microsoft.CodeAnalysis.Embedded, global::System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]");
            writer.Open("internal static class LaunchPadPrimitivesTracerProviderBuilderExtensions");
            writer.Line("/// <summary>Adds an event to the current activity for every value a domain primitive rejects.</summary>");
            writer.Line("public static global::OpenTelemetry.Trace.TracerProviderBuilder AddLaunchPadPrimitivesInstrumentation(this global::OpenTelemetry.Trace.TracerProviderBuilder builder) =>");
            writer.Line($"    builder.AddSource({Names.Instrumentation}.Name);");
            writer.Close();
            writer.Close();
        }

        return writer.ToString();
    }
}
