# ValidationOpenApiSchemaTransformer Constructors

- Package: [Rocket.Surgery.LaunchPad.Validation.AspNetCore](/LaunchPad/api/rocket.surgery.launchpad.validation.aspnetcore.md)
- Type: [ValidationOpenApiSchemaTransformer](/LaunchPad/api/rocket.surgery.launchpad.validation.aspnetcore/validationopenapischematransformer.md)
- Kind: `Constructors`
- Members: `1`

Describes the rules of a type's members in its OpenAPI schema: required members, lengths, ranges, patterns, e-mail addresses and URLs. It also marks the members of the problem details LaunchPad writes as required: the type and title, and the errors of a validation problem.

<a id="constructor"></a>
<a id="constructor-ienumerable-validationmanifest"></a>

## ValidationOpenApiSchemaTransformer(IEnumerable<ValidationManifest>)

- Name: `Constructor(IEnumerable<ValidationManifest>)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.be8e9a7878d5fc35aa35b2f6d7f202854aa8975b/foundation/src/Validation.AspNetCore/OpenApi/ValidationOpenApiSchemaTransformer.cs#L27-L29)

Describes the rules of a type's members in its OpenAPI schema: required members, lengths, ranges, patterns, e-mail addresses and URLs. It also marks the members of the problem details LaunchPad writes as required: the type and title, and the errors of a validation problem.

```csharp
public sealed class ValidationOpenApiSchemaTransformer
{
    public ValidationOpenApiSchemaTransformer(
        IEnumerable<ValidationManifest> manifests)
    {
        // ...
    }
}
```

## Parameters

- `manifests` (`IEnumerable<ValidationManifest>`)
  The manifests of the validated types, which the generated registrations add to the services.

## Remarks

The rules come from the `Validation.ValidationManifest` the generator writes for every validated type, whichever way they were declared: attributes, a `Validate` function, a base class, an interface, `[InheritFrom]`. A schema property is matched to its member through the member System.Text.Json serializes it from. Rules a schema can't state ( `Must`, a comparison with another member, a rule under a condition, a warning, a pattern ECMA-262 can't express) are left out.
