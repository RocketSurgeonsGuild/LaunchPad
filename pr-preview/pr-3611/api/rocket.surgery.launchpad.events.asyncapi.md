# Rocket.Surgery.LaunchPad.Events.AsyncApi

- Package: `Rocket.Surgery.LaunchPad.Events.AsyncApi`
- Version: `2.0.1-pr.1553`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/tree/Branch.pull-3611-merge.Sha.805e986a9051b50fd497dce7c4cf899c09035ad4/eventing/src/Events.AsyncApi)
- NuGet: [Rocket.Surgery.LaunchPad.Events.AsyncApi](https://www.nuget.org/packages/Rocket.Surgery.LaunchPad.Events.AsyncApi)

## Namespaces

### Rocket.Surgery.LaunchPad.Events.AsyncApi

- [BuildTimeDocuments](/LaunchPad/pr-preview/pr-3611/api/rocket.surgery.launchpad.events.asyncapi/buildtimedocuments.md) -- `class` `static` -- Lets the build write the AsyncAPI documents beside the OpenAPI ones ( `Microsoft.Extensions.ApiDescription.Server`).
- [LaunchPadAsyncApiServiceCollectionExtensions](/LaunchPad/pr-preview/pr-3611/api/rocket.surgery.launchpad.events.asyncapi/launchpadasyncapiservicecollectionextensions.md) -- `class` `static` -- Registers the AsyncAPI documents of an application's event hosts.

### Rocket.Surgery.LaunchPad.Events.AsyncApi.Joints

- [AsyncApiJoint](/LaunchPad/pr-preview/pr-3611/api/rocket.surgery.launchpad.events.asyncapi/asyncapijoint.md) -- `class` `sealed` -- Serves an AsyncAPI document for each audience and version of the events the application's event hosts list, at `/asyncapi/{documentName}.json`, and lists them in the viewer of `Rocket.Surgery.LaunchPad.Scalar` as `{documentName} events`. Implements the `Joints.IServiceJoint` and the `Joints.IHostCreatedJoint`1`
- [DocumentBuildJoint](/LaunchPad/pr-preview/pr-3611/api/rocket.surgery.launchpad.events.asyncapi/documentbuildjoint.md) -- `class` `sealed` -- Ends a worker service at the moment its host is built while the build writes its documents ( `Events.DocumentBuild`), so nothing of it runs then: none of its hosted services, whoever they are of, and nothing its program does after `ConfigureDovetail()`. Its documents need the services of the host only. Implements the `Joints.IHostCreatedJoint`1`
