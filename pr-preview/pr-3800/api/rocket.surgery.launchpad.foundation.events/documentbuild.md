# DocumentBuild

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/pr-preview/pr-3800/api/rocket.surgery.launchpad.foundation.events.md)
- Version: `2.0.1-pr.1686`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3800-merge.Sha.79069aa145b9dfd492e76a9009400011f17b10a1/eventing/src/Foundation.Events/DocumentBuild.cs)

Tells a build that runs the application to write its OpenAPI and AsyncAPI documents ( `Microsoft.Extensions.ApiDescription.Server`) from the application itself.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events;

public static class DocumentBuild
{
    // ...
}
```

## Remarks

That build runs the application's code where there is no database, no broker and no settings of either. Nothing LaunchPad starts for events runs then, and a worker service isn't started at all. A web application is, with its hosted services: one that can't do without what the build doesn't have asks here first.

Nothing else decides it, as an application taken for its build would receive and send nothing. The answer is the program the process was started with, which no setting, environment variable or argument changes: Microsoft's tool, by its name and the key it is signed with. An application that starts itself is that program, whatever it is called.

## Properties

- [IsRunning](/LaunchPad/pr-preview/pr-3800/api/rocket.surgery.launchpad.foundation.events/documentbuild/properties.md#isrunning) : `bool` `static` `get` -- Whether this process is a build that writes the application's documents.
