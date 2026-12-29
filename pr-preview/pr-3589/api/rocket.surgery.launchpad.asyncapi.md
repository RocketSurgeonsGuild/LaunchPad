# Rocket.Surgery.LaunchPad.AsyncApi

- Package: `Rocket.Surgery.LaunchPad.AsyncApi`
- Version: `2.0.1-pr.1477`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/tree/Branch.pull-3589-merge.Sha.1d7865d9a2b1fdda02bf121c90437bd11e473b9b/src/AsyncApi)
- NuGet: [Rocket.Surgery.LaunchPad.AsyncApi](https://www.nuget.org/packages/Rocket.Surgery.LaunchPad.AsyncApi)

## Namespaces

### Rocket.Surgery.LaunchPad.AspNetCore.AsyncApi

- [BuildTimeDocuments](/LaunchPad/pr-preview/pr-3589/api/rocket.surgery.launchpad.asyncapi/buildtimedocuments.md) -- `class` `static` -- Lets the build write the AsyncAPI documents beside the OpenAPI ones ( `Microsoft.Extensions.ApiDescription.Server`).
- [LaunchPadAsyncApiServiceCollectionExtensions](/LaunchPad/pr-preview/pr-3589/api/rocket.surgery.launchpad.asyncapi/launchpadasyncapiservicecollectionextensions.md) -- `class` `static` -- Registers the AsyncAPI documents of an application's event hosts.

### Rocket.Surgery.LaunchPad.AspNetCore.Joints

- [AsyncApiJoint](/LaunchPad/pr-preview/pr-3589/api/rocket.surgery.launchpad.asyncapi/asyncapijoint.md) -- `class` -- Serves an AsyncAPI document for each audience and version of the events the application's event hosts list, at `/asyncapi/{documentName}.json`, and lists them in the viewer of `Rocket.Surgery.LaunchPad.Scalar` as `{documentName} events`. Implements the `Joints.IServiceJoint` and the `Joints.IHostCreatedJoint`1`
