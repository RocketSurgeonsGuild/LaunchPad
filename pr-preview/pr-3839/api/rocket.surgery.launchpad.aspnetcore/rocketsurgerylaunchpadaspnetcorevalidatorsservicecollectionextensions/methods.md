# RocketSurgeryLaunchPadAspNetCoreValidatorsServiceCollectionExtensions Methods

- Package: [Rocket.Surgery.LaunchPad.AspNetCore](/LaunchPad/pr-preview/pr-3839/api/rocket.surgery.launchpad.aspnetcore.md)
- Type: [RocketSurgeryLaunchPadAspNetCoreValidatorsServiceCollectionExtensions](/LaunchPad/pr-preview/pr-3839/api/rocket.surgery.launchpad.aspnetcore/rocketsurgerylaunchpadaspnetcorevalidatorsservicecollectionextensions.md)
- Kind: `Methods`
- Members: `1`

Registers the validators of Rocket.Surgery.LaunchPad.AspNetCore.

<a id="addrocketsurgerylaunchpadaspnetcorevalidators"></a>
<a id="addrocketsurgerylaunchpadaspnetcorevalidators-iservicecollection"></a>

## AddRocketSurgeryLaunchPadAspNetCoreValidators(IServiceCollection)

- Name: `AddRocketSurgeryLaunchPadAspNetCoreValidators(IServiceCollection)`
- Modifiers: `extension`
- Returns: `IServiceCollection`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3839-merge.Sha.6b77d1917ac0d0c07787619dbfbc1a1e39da2d2b/foundation/src/AspNetCore/obj/Release/net11.0/Rocket.Surgery.LaunchPad.Analyzers/Rocket.Surgery.LaunchPad.Analyzers.Validation.ValidatorGenerator/LaunchPadValidators.g.cs#L23-L29)

Adds the validators of Rocket.Surgery.LaunchPad.AspNetCore, and those of the assemblies it references, each as the `IValidator` of the type it validates and as its `IValidateMembers`. A validator whose rules take services is scoped; the others are singletons. Where this assembly adds rules to a type of another, its validator, which runs that assembly's too, replaces the one registered for the type.

```csharp
public static class RocketSurgeryLaunchPadAspNetCoreValidatorsServiceCollectionExtensions
{
    public static IServiceCollection AddRocketSurgeryLaunchPadAspNetCoreValidators(
        this IServiceCollection services)
    {
        // ...
    }
}
```

## Parameters

- `services` (`IServiceCollection`)
  The services.

## Returns

`IServiceCollection` -- The services.
