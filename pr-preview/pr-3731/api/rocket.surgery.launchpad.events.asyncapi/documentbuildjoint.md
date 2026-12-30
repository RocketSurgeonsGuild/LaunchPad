# DocumentBuildJoint

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Events.AsyncApi](/LaunchPad/pr-preview/pr-3731/api/rocket.surgery.launchpad.events.asyncapi.md)
- Version: `2.0.1-pr.1767`
- Namespace: `Rocket.Surgery.LaunchPad.Events.AsyncApi.Joints`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3731-merge.Sha.f4e782c4b4a1ab20aa69ee31d54109701bad61f9/eventing/src/Events.AsyncApi/Joints/DocumentBuildJoint.cs)
- Implements: `IDovetailJoint`, `IHostCreatedJoint<IHost>`

Ends a worker service at the moment its host is built while the build writes its documents ( `Events.DocumentBuild`), so nothing of it runs then: none of its hosted services, whoever they are of, and nothing its program does after `ConfigureDovetail()`. Its documents need the services of the host only. Implements the `Joints.IHostCreatedJoint`1`

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events.AsyncApi.Joints;

public sealed class DocumentBuildJoint
    : Joinery.Dovetail.Infrastructure.IDovetailJoint,
      Joinery.Dovetail.Joints.IHostCreatedJoint<Microsoft.Extensions.Hosting.IHost>
{
    // ...
}
```

## Remarks

The build's tool writes the documents once the application has started, or has ended without an error, and `Hosting.HostAbortedException` is no error to it: it is how .NET's tools end an application they need the host of only.

A web application goes on, as its endpoints are mapped after its host is built, and so does a program that builds another host after the one the tool asks.

## Constructors

- [DocumentBuildJoint](/LaunchPad/pr-preview/pr-3731/api/rocket.surgery.launchpad.events.asyncapi/documentbuildjoint/constructors.md#constructor)

## Properties

- [Priority](/LaunchPad/pr-preview/pr-3731/api/rocket.surgery.launchpad.events.asyncapi/documentbuildjoint/properties.md#priority) : `int` `get` -- Runs before every joint that doesn't say when it runs: those may use what the build doesn't have.

## Methods

- [Register(IDovetailContext, IHost)](/LaunchPad/pr-preview/pr-3731/api/rocket.surgery.launchpad.events.asyncapi/documentbuildjoint/methods.md#register-idovetailcontext-ihost) -- Register the HostCreated part.

## See Also

- `Joints.IHostCreatedJoint`1`
