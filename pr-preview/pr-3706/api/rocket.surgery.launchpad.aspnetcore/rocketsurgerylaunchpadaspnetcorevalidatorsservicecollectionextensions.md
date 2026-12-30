# RocketSurgeryLaunchPadAspNetCoreValidatorsServiceCollectionExtensions

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.AspNetCore](/LaunchPad/pr-preview/pr-3706/api/rocket.surgery.launchpad.aspnetcore.md)
- Version: `2.0.1-pr.1572`
- Namespace: `Microsoft.Extensions.DependencyInjection`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3706-merge.Sha.0d66cbe1b8fdab53dc500ceb44e8d419e1ecfd8a/src/AspNetCore/obj/Release/net11.0/Rocket.Surgery.LaunchPad.Analyzers/Rocket.Surgery.LaunchPad.Analyzers.Validation.ValidatorGenerator/LaunchPadValidators.g.cs)

Registers the validators of Rocket.Surgery.LaunchPad.AspNetCore.

## Definition

```csharp
namespace Microsoft.Extensions.DependencyInjection;

public static class RocketSurgeryLaunchPadAspNetCoreValidatorsServiceCollectionExtensions
{
    // ...
}
```

## Methods

- [AddRocketSurgeryLaunchPadAspNetCoreValidators(IServiceCollection)](/LaunchPad/pr-preview/pr-3706/api/rocket.surgery.launchpad.aspnetcore/rocketsurgerylaunchpadaspnetcorevalidatorsservicecollectionextensions/methods.md#addrocketsurgerylaunchpadaspnetcorevalidators-iservicecollection) : `IServiceCollection` `extension` -- Adds the validators of Rocket.Surgery.LaunchPad.AspNetCore, and those of the assemblies it references, each as the `IValidator` of the type it validates and as its `IValidateMembers`. A validator whose rules take services is scoped; the others are singletons. Where this assembly adds rules to a type of another, its validator, which runs that assembly's too, replaces the one registered for the type.
