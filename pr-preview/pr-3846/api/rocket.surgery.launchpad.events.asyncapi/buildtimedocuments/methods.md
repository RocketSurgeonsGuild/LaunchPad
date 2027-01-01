# BuildTimeDocuments Methods

- Package: [Rocket.Surgery.LaunchPad.Events.AsyncApi](/LaunchPad/pr-preview/pr-3846/api/rocket.surgery.launchpad.events.asyncapi.md)
- Type: [BuildTimeDocuments](/LaunchPad/pr-preview/pr-3846/api/rocket.surgery.launchpad.events.asyncapi/buildtimedocuments.md)
- Kind: `Methods`
- Members: `1`

Lets the build write the AsyncAPI documents beside the OpenAPI ones ( `Microsoft.Extensions.ApiDescription.Server`).

<a id="initialize"></a>
<a id="initialize-assembly"></a>

## Initialize(Assembly)

- Name: `Initialize(Assembly)`
- Modifiers: `static`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3846-merge.Sha.906542b2df2a8c222f2bd6b7a65fd8c6bdbb213e/eventing/src/Events.AsyncApi/BuildTimeDocuments.cs#L37-L45)

Called by the module initializer this package writes into an application, before anything else runs. While the build writes the documents, it loads the assembly whose document provider knows both kinds; in every other run it does nothing.

```csharp
public static class BuildTimeDocuments
{
    public static void Initialize(
        Assembly application)
    {
        // ...
    }
}
```

## Parameters

- `application` (`Assembly`)
  The application's assembly.

## Remarks

The build's tool runs the application and asks the first loaded assembly that has a document provider for the documents. That order, the one of `AppDomain.GetAssemblies`, is documented nowhere. Were it to change, the build would write the OpenAPI documents only.
