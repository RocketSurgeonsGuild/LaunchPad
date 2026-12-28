# Rocket.Surgery.LaunchPad.AsyncApi

- Package: `Rocket.Surgery.LaunchPad.AsyncApi`
- Version: `2.0.1-pr.1446`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/tree/Branch.pull-3555-merge.Sha.83cbb9f72095e33fe232d89dd36db672dbd16ab2/src/AsyncApi)
- NuGet: [Rocket.Surgery.LaunchPad.AsyncApi](https://www.nuget.org/packages/Rocket.Surgery.LaunchPad.AsyncApi)

## Namespaces

### Rocket.Surgery.LaunchPad.AspNetCore.AsyncApi

- [BuildTimeDocuments](/LaunchPad/pr-preview/pr-3555/api/rocket.surgery.launchpad.asyncapi/buildtimedocuments.md) -- `class` `static` -- Lets the build write the AsyncAPI documents beside the OpenAPI ones ( `Microsoft.Extensions.ApiDescription.Server`).
- [LaunchPadAsyncApiServiceCollectionExtensions](/LaunchPad/pr-preview/pr-3555/api/rocket.surgery.launchpad.asyncapi/launchpadasyncapiservicecollectionextensions.md) -- `class` `static` -- Registers the AsyncAPI documents of an application's event hosts.

### Rocket.Surgery.LaunchPad.AspNetCore.Joints

- [AsyncApiJoint](/LaunchPad/pr-preview/pr-3555/api/rocket.surgery.launchpad.asyncapi/asyncapijoint.md) -- `class` -- Serves an AsyncAPI document for each audience and version of the events the application's event hosts list, at `/asyncapi/{documentName}.json`, and lists them in the viewer of `Rocket.Surgery.LaunchPad.Scalar` as `{documentName} events`. Implements the `Joints.IServiceJoint` and the `Joints.IHostCreatedJoint`1`
