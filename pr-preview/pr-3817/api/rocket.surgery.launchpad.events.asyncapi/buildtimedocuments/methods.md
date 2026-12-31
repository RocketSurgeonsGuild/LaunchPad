# BuildTimeDocuments Methods

- Package: [Rocket.Surgery.LaunchPad.Events.AsyncApi](/LaunchPad/pr-preview/pr-3817/api/rocket.surgery.launchpad.events.asyncapi.md)
- Type: [BuildTimeDocuments](/LaunchPad/pr-preview/pr-3817/api/rocket.surgery.launchpad.events.asyncapi/buildtimedocuments.md)
- Kind: `Methods`
- Members: `1`

Lets the build write the AsyncAPI documents beside the OpenAPI ones ( `Microsoft.Extensions.ApiDescription.Server`).

<a id="initialize"></a>
<a id="initialize-assembly"></a>

## Initialize(Assembly)

- Name: `Initialize(Assembly)`
- Modifiers: `static`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3817-merge.Sha.e526c222144fe421a3d44e3dd280067deae6d215/eventing/src/Events.AsyncApi/BuildTimeDocuments.cs#L37-L45)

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
