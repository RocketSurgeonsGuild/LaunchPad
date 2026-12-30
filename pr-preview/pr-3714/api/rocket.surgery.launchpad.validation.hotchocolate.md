# Rocket.Surgery.LaunchPad.Validation.HotChocolate

- Package: `Rocket.Surgery.LaunchPad.Validation.HotChocolate`
- Version: `2.0.1-pr.1585`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/tree/Branch.pull-3714-merge.Sha.f38d105e57c5ef4cb5b4f8eec76f97ddd0625c76/hotchocolate/src/Validation.HotChocolate)
- NuGet: [Rocket.Surgery.LaunchPad.Validation.HotChocolate](https://www.nuget.org/packages/Rocket.Surgery.LaunchPad.Validation.HotChocolate)

## Namespaces

### Rocket.Surgery.LaunchPad.HotChocolate.Joints

- [ValidationHotChocolateJoint](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.validation.hotchocolate/validationhotchocolatejoint.md) -- `class` -- Reports each failure of a request LaunchPad's validators rejected as a GraphQL `VALIDATION` error, and sends the warnings of a request that was accepted ( `Validation.ValidationNotices`) as an extension of its result. Implements the `Joints.IServiceJoint`

### Rocket.Surgery.LaunchPad.HotChocolate.Validation

- [ValidationErrorFilter](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.validation.hotchocolate/validationerrorfilter.md) -- `class` `sealed` -- Reports each failure of a request LaunchPad's validators rejected as a `VALIDATION` error, with the path of the member, the rule's code, its severity and the values of the message's placeholders as extensions. The warnings and information that came with the errors are reported the same way, with their own severity.
- [ValidationNoticesMiddleware](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.validation.hotchocolate/validationnoticesmiddleware.md) -- `class` `static` -- Sends the warnings and information the validators of a request gathered ( `Validation.ValidationNotices`) with its result, as the [ValidationNoticesMiddleware.ExtensionName](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.validation.hotchocolate/validationnoticesmiddleware/fields.md#extensionname) extension: a list of the failures, each with its path, code, message, severity and placeholder values.
