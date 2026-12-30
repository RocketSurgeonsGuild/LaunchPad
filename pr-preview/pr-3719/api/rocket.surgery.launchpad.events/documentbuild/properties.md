# DocumentBuild Properties

- Package: [Rocket.Surgery.LaunchPad.Events](/LaunchPad/pr-preview/pr-3719/api/rocket.surgery.launchpad.events.md)
- Type: [DocumentBuild](/LaunchPad/pr-preview/pr-3719/api/rocket.surgery.launchpad.events/documentbuild.md)
- Kind: `Properties`
- Members: `1`

Tells a build that runs the application to write its OpenAPI and AsyncAPI documents ( `Microsoft.Extensions.ApiDescription.Server`) from the application itself.

<a id="isrunning"></a>

## IsRunning

- Name: `IsRunning`
- Modifiers: `static` `get`
- Returns: `bool`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3719-merge.Sha.d3fea9372b964d45066415e88b2e4ad8ddd801dc/eventing/src/Events/DocumentBuild.cs#L32)

Whether this process is a build that writes the application's documents.

```csharp
public static bool IsRunning { get; }
```
