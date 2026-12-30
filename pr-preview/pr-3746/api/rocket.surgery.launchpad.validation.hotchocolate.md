# Rocket.Surgery.LaunchPad.Validation.HotChocolate

- Package: `Rocket.Surgery.LaunchPad.Validation.HotChocolate`
- Version: `2.0.1-pr.1675`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/tree/Branch.pull-3746-merge.Sha.b975b031372f088d538cec22a66da674441b38e5/hotchocolate/src/Validation.HotChocolate)
- NuGet: [Rocket.Surgery.LaunchPad.Validation.HotChocolate](https://www.nuget.org/packages/Rocket.Surgery.LaunchPad.Validation.HotChocolate)

## Namespaces

### Rocket.Surgery.LaunchPad.Validation.HotChocolate

- [ValidationErrorFilter](/LaunchPad/pr-preview/pr-3746/api/rocket.surgery.launchpad.validation.hotchocolate/validationerrorfilter.md) -- `class` `sealed` -- Reports a request LaunchPad's validators rejected as the generated fields report the `Foundation.UnprocessableEntity` case of a union: one `BAD_USER_INPUT` error with the name of the case in `extensions.case` and every failure in `extensions.errors`, by the path of its member. The warnings and information that came with the errors go to the `Validation.ValidationNotices`.
- [ValidationNoticesMiddleware](/LaunchPad/pr-preview/pr-3746/api/rocket.surgery.launchpad.validation.hotchocolate/validationnoticesmiddleware.md) -- `class` `static` -- Sends the warnings and information the validators of a request gathered ( `Validation.ValidationNotices`) with its result, as the [ValidationNoticesMiddleware.ExtensionName](/LaunchPad/pr-preview/pr-3746/api/rocket.surgery.launchpad.validation.hotchocolate/validationnoticesmiddleware/fields.md#extensionname) extension: a list of the failures, each with its path, code, message, severity and placeholder values. A batch of variables has the notices of all its sets in its first result. The parts of a deferred result and the events of a subscription have none.

### Rocket.Surgery.LaunchPad.Validation.HotChocolate.Joints

- [ValidationHotChocolateJoint](/LaunchPad/pr-preview/pr-3746/api/rocket.surgery.launchpad.validation.hotchocolate/validationhotchocolatejoint.md) -- `class` `sealed` -- Reports a request LaunchPad's validators rejected as one GraphQL error with all of its failures, and sends the warnings of a request, accepted or not ( `Validation.ValidationNotices`), as an extension of its result. Implements the `Joints.IServiceJoint`
