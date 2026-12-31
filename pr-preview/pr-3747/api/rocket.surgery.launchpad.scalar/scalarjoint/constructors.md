# ScalarJoint Constructors

- Package: [Rocket.Surgery.LaunchPad.Scalar](/LaunchPad/pr-preview/pr-3747/api/rocket.surgery.launchpad.scalar.md)
- Type: [ScalarJoint](/LaunchPad/pr-preview/pr-3747/api/rocket.surgery.launchpad.scalar/scalarjoint.md)
- Kind: `Constructors`
- Members: `1`

Serves the application's OpenAPI documents at `/openapi/{documentName}.json` and the Scalar viewer at `/scalar`, in every environment, with every document in the viewer: the `v1` document and one for each audience and version of the operations ( `LaunchPadOpenApiDocumentsJoint`), then each `AspNetCore.ApiDocument` another package or the application registered. Implements the `Joints.IServiceJoint` and the `Joints.IHostCreatedJoint`1`

<a id="constructor"></a>

## ScalarJoint

- Name: `Constructor`

```csharp
public sealed class ScalarJoint
{
    public ScalarJoint()
    {
        // ...
    }
}
```
