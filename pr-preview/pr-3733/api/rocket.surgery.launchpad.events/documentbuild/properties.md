# DocumentBuild Properties

- Package: [Rocket.Surgery.LaunchPad.Events](/LaunchPad/pr-preview/pr-3733/api/rocket.surgery.launchpad.events.md)
- Type: [DocumentBuild](/LaunchPad/pr-preview/pr-3733/api/rocket.surgery.launchpad.events/documentbuild.md)
- Kind: `Properties`
- Members: `1`

Tells a build that runs the application to write its OpenAPI and AsyncAPI documents ( `Microsoft.Extensions.ApiDescription.Server`) from the application itself.

<a id="isrunning"></a>

## IsRunning

- Name: `IsRunning`
- Modifiers: `static` `get`
- Returns: `bool`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3733-merge.Sha.f43dd654e4f8cb3da710f5ba1a03c1cb6fb046f8/eventing/src/Events/DocumentBuild.cs#L32)

Whether this process is a build that writes the application's documents.

```csharp
public static bool IsRunning { get; }
```
