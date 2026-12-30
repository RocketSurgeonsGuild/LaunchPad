using System.Globalization;
using System.Reflection;
using System.Text.Json.Serialization.Metadata;

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

using Rocket.Surgery.LaunchPad.Validation;

namespace Rocket.Surgery.LaunchPad.OpenApi;

/// <summary>
///     Describes the rules of a type's members in its OpenAPI schema: required members, lengths, ranges, patterns, e-mail addresses and
///     URLs. It also marks the members of the problem details LaunchPad writes as required: the type and title, and the errors of a
///     validation problem.
/// </summary>
/// <remarks>
///     The rules come from the <see cref="ValidationManifest" /> the generator writes for every validated type, whichever way they were
///     declared: attributes, a <c>Validate</c> function, a base class, an interface, <c>[InheritFrom]</c>. A schema property is matched
///     to its member through the member System.Text.Json serializes it from. Rules a schema can't state (<c>Must</c>, a comparison with
///     another member, a rule under a condition, a warning, a pattern ECMA-262 can't express) are left out.
/// </remarks>
/// <param name="manifests">The manifests of the validated types, which the generated registrations add to the services.</param>
[PublicAPI]
public sealed class ValidationOpenApiSchemaTransformer(IEnumerable<ValidationManifest> manifests) : IOpenApiSchemaTransformer
{
    private readonly Dictionary<Type, ValidationManifest> _manifests = Index(manifests);

    /// <inheritdoc />
    public Task TransformAsync(OpenApiSchema schema, OpenApiSchemaTransformerContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(schema);
        ArgumentNullException.ThrowIfNull(context);
        // Microsoft.OpenApi leaves the properties of a schema that has none (a scalar, an array) null.
        if (schema.Properties is not { Count: > 0 } properties) return Task.CompletedTask;

        RequireProblemDetailsMembers(schema, context.JsonTypeInfo);
        if (!_manifests.TryGetValue(context.JsonTypeInfo.Type, out var manifest)) return Task.CompletedTask;

        foreach (var jsonProperty in context.JsonTypeInfo.Properties)
        {
            if (jsonProperty.AttributeProvider is not MemberInfo member) continue;
            if (!properties.TryGetValue(jsonProperty.Name, out var value) || value is not OpenApiSchema property) continue;
            foreach (var validated in manifest.Members)
            {
                if (validated.Name != member.Name) continue;
                // ASP.NET Core copies the pattern of a [RegularExpression] as it is: one that ECMA-262 can't express, which its rule leaves out, goes.
                if (validated.Rules.Any(static z => z is { Name: "Matches", ForEachItem: false, Arguments.Count: 0 })) property.Pattern = null;
                foreach (var rule in validated.Rules)
                {
                    if (rule.IsConditional) continue;
                    if (!rule.ForEachItem)
                    {
                        Apply(schema, jsonProperty.Name, property, rule);
                    }
                    else if (property.Items is OpenApiSchema items)
                    {
                        Apply(null, jsonProperty.Name, items, rule);
                    }
                }
            }
        }

        return Task.CompletedTask;
    }

    private static Dictionary<Type, ValidationManifest> Index(IEnumerable<ValidationManifest> manifests)
    {
        ArgumentNullException.ThrowIfNull(manifests);
        var byType = new Dictionary<Type, ValidationManifest>();
        foreach (var manifest in manifests)
        {
            // The last one registered for a type is that of the assembly that composes the others.
            byType[manifest.Type] = manifest;
        }

        return byType;
    }

    private static void Apply(OpenApiSchema? schema, string name, OpenApiSchema property, ValidatedRule rule)
    {
        var isArray = property.Type is { } type && type.HasFlag(JsonSchemaType.Array);
        var isString = property.Type is { } stringType && stringType.HasFlag(JsonSchemaType.String);
        switch (rule.Name)
        {
            case "NotNull":
                Require(schema, name);
                break;
            case "NotEmpty":
                Require(schema, name);
                if (isArray) property.MinItems ??= 1;
                else if (isString) property.MinLength ??= 1;
                break;
            case "MinLength" when rule.TryGetNumber(0, out var minimum):
                SetMinimumLength(property, isArray, (int)minimum);
                break;
            case "MaxLength" when rule.TryGetNumber(0, out var maximum):
                SetMaximumLength(property, isArray, (int)maximum);
                break;
            case "Length" when rule.TryGetNumber(0, out var shortest) && rule.TryGetNumber(1, out var longest):
                SetMinimumLength(property, isArray, (int)shortest);
                SetMaximumLength(property, isArray, (int)longest);
                break;
            case "InclusiveBetween" when rule.TryGetNumber(0, out var from) && rule.TryGetNumber(1, out var to):
                property.Minimum = Number(from);
                property.Maximum = Number(to);
                break;
            case "ExclusiveBetween" when rule.TryGetNumber(0, out var above) && rule.TryGetNumber(1, out var below):
                property.ExclusiveMinimum = Number(above);
                property.ExclusiveMaximum = Number(below);
                break;
            case "GreaterThanOrEqualTo" when rule.TryGetNumber(0, out var atLeast):
                property.Minimum = Number(atLeast);
                break;
            case "GreaterThan" when rule.TryGetNumber(0, out var moreThan):
                property.ExclusiveMinimum = Number(moreThan);
                break;
            case "LessThanOrEqualTo" when rule.TryGetNumber(0, out var atMost):
                property.Maximum = Number(atMost);
                break;
            case "LessThan" when rule.TryGetNumber(0, out var lessThan):
                property.ExclusiveMaximum = Number(lessThan);
                break;
            case "Matches" when rule.TryGetText(0, out var pattern):
                property.Pattern = pattern;
                break;
            case "EmailAddress":
                property.Format = "email";
                break;
            case "Url":
                property.Format = "uri";
                break;
            default:
                break;
        }
    }

    // The problem details LaunchPad writes always have a type and a title, and the validation ones their errors.
    private static void RequireProblemDetailsMembers(OpenApiSchema schema, JsonTypeInfo typeInfo)
    {
        if (!typeof(ProblemDetails).IsAssignableFrom(typeInfo.Type)) return;
        RequireIfPresent(schema, "type");
        RequireIfPresent(schema, "title");
        // ASP.NET Core's and those of Rocket.Surgery.LaunchPad.Validation.AspNetCore, which this package doesn't reference: both always have them.
        // One that is left out where it is empty can't be required.
        if (typeInfo.Properties.Any(static z => z is { Name: "errors", IsGetNullable: false, ShouldSerialize: null })) RequireIfPresent(schema, "errors");
    }

    private static void RequireIfPresent(OpenApiSchema schema, string name)
    {
        if (schema.Properties?.ContainsKey(name) == true) Require(schema, name);
    }

    // The schema of a collection's items has no members to require.
    private static void Require(OpenApiSchema? schema, string name)
    {
        if (schema is null) return;
        schema.Required ??= new HashSet<string>(StringComparer.Ordinal);
        schema.Required.Add(name);
    }

    private static void SetMinimumLength(OpenApiSchema property, bool isArray, int value)
    {
        if (value <= 0) return;
        if (isArray) property.MinItems = value;
        else property.MinLength = value;
    }

    private static void SetMaximumLength(OpenApiSchema property, bool isArray, int value)
    {
        if (value is <= 0 or int.MaxValue) return;
        if (isArray) property.MaxItems = value;
        else property.MaxLength = value;
    }

    // OpenAPI 3.1 (JSON Schema): exclusiveMinimum and exclusiveMaximum are numbers, not flags.
    private static string Number(double value) => value.ToString("R", CultureInfo.InvariantCulture);
}
