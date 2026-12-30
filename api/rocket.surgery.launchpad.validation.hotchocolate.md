# Rocket.Surgery.LaunchPad.Validation.HotChocolate

- Package: `Rocket.Surgery.LaunchPad.Validation.HotChocolate`
- Version: `2.0.1-beta.684`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/tree/Branch.main.Sha.be8e9a7878d5fc35aa35b2f6d7f202854aa8975b/hotchocolate/src/Validation.HotChocolate)
- NuGet: [Rocket.Surgery.LaunchPad.Validation.HotChocolate](https://www.nuget.org/packages/Rocket.Surgery.LaunchPad.Validation.HotChocolate)

## Namespaces

### Rocket.Surgery.LaunchPad.HotChocolate.Joints

- [ValidationHotChocolateJoint](/LaunchPad/api/rocket.surgery.launchpad.validation.hotchocolate/validationhotchocolatejoint.md) -- `class` -- Reports each failure of a request LaunchPad's validators rejected as a GraphQL `VALIDATION` error, and sends the warnings of a request that was accepted ( `Validation.ValidationNotices`) as an extension of its result. Implements the `Joints.IServiceJoint`

### Rocket.Surgery.LaunchPad.HotChocolate.Validation

- [ValidationErrorFilter](/LaunchPad/api/rocket.surgery.launchpad.validation.hotchocolate/validationerrorfilter.md) -- `class` `sealed` -- Reports each failure of a request LaunchPad's validators rejected as a `VALIDATION` error, with the path of the member, the rule's code, its severity and the values of the message's placeholders as extensions. The warnings and information that came with the errors are reported the same way, with their own severity.
- [ValidationNoticesMiddleware](/LaunchPad/api/rocket.surgery.launchpad.validation.hotchocolate/validationnoticesmiddleware.md) -- `class` `static` -- Sends the warnings and information the validators of a request gathered ( `Validation.ValidationNotices`) with its result, as the [ValidationNoticesMiddleware.ExtensionName](/LaunchPad/api/rocket.surgery.launchpad.validation.hotchocolate/validationnoticesmiddleware/fields.md#extensionname) extension: a list of the failures, each with its path, code, message, severity and placeholder values.
