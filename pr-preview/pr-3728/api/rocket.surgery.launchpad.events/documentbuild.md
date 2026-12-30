# DocumentBuild

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Events](/LaunchPad/pr-preview/pr-3728/api/rocket.surgery.launchpad.events.md)
- Version: `2.0.1-pr.1753`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3728-merge.Sha.d40025fabd5301ae769ae9dfe277ffd93fba6b0f/eventing/src/Events/DocumentBuild.cs)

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

- [IsRunning](/LaunchPad/pr-preview/pr-3728/api/rocket.surgery.launchpad.events/documentbuild/properties.md#isrunning) : `bool` `static` `get` -- Whether this process is a build that writes the application's documents.
