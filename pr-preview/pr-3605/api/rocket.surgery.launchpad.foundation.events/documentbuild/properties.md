# DocumentBuild Properties

- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/pr-preview/pr-3605/api/rocket.surgery.launchpad.foundation.events.md)
- Type: [DocumentBuild](/LaunchPad/pr-preview/pr-3605/api/rocket.surgery.launchpad.foundation.events/documentbuild.md)
- Kind: `Properties`
- Members: `1`

Tells a build that runs the application to write its OpenAPI and AsyncAPI documents ( `Microsoft.Extensions.ApiDescription.Server`) from the application itself.

<a id="isrunning"></a>

## IsRunning

- Name: `IsRunning`
- Modifiers: `static` `get`
- Returns: `bool`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3605-merge.Sha.c57c802077fb94a0b9fcc09a8f5fb0a2b0619a45/src/Foundation.Events/DocumentBuild.cs#L32)

Whether this process is a build that writes the application's documents.

```csharp
public static bool IsRunning { get; }
```
