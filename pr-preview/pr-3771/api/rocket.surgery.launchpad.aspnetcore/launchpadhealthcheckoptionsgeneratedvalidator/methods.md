# LaunchPadHealthCheckOptionsGeneratedValidator Methods

- Package: [Rocket.Surgery.LaunchPad.AspNetCore](/LaunchPad/pr-preview/pr-3771/api/rocket.surgery.launchpad.aspnetcore.md)
- Type: [LaunchPadHealthCheckOptionsGeneratedValidator](/LaunchPad/pr-preview/pr-3771/api/rocket.surgery.launchpad.aspnetcore/launchpadhealthcheckoptionsgeneratedvalidator.md)
- Kind: `Methods`
- Members: `6`

Validates a [LaunchPadHealthCheckOptions](/LaunchPad/pr-preview/pr-3771/api/rocket.surgery.launchpad.aspnetcore/launchpadhealthcheckoptions.md): every rule declared for it, by the attributes of its members and by the functions and classes that validate it, and the rules of what it derives from.

<a id="ensureport"></a>
<a id="ensureport-int-validationsink"></a>

## EnsurePort(int?, ValidationSink)

- Name: `EnsurePort(int?, ValidationSink)`
- Modifiers: `static`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3771-merge.Sha.3049fb5fcfb63a5da48c818479d0127537a014ee/foundation/src/AspNetCore/obj/Release/net11.0/Rocket.Surgery.LaunchPad.Analyzers/Rocket.Surgery.LaunchPad.Analyzers.Validation.ValidatorGenerator/Rocket.Surgery.LaunchPad.AspNetCore.HealthChecks.LaunchPadHealthCheckOptions.Validator.5f4a97fe.g.cs#L117-L123)

The rules of [LaunchPadHealthCheckOptions.Port](/LaunchPad/pr-preview/pr-3771/api/rocket.surgery.launchpad.aspnetcore/launchpadhealthcheckoptions/properties.md#port).

```csharp
public sealed class LaunchPadHealthCheckOptionsGeneratedValidator
{
    public static void EnsurePort(
        int? value,
        ref ValidationSink sink)
    {
        // ...
    }
}
```

## Parameters

- `value` (`int?`)
- `sink` (`ValidationSink`)

<a id="tryvalidatemember"></a>
<a id="tryvalidatemember-launchpadhealthcheckoptions-string-validationresult"></a>

## TryValidateMember(LaunchPadHealthCheckOptions, string, ValidationResult)

- Name: `TryValidateMember(LaunchPadHealthCheckOptions, string, ValidationResult)`
- Returns: `bool`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3771-merge.Sha.3049fb5fcfb63a5da48c818479d0127537a014ee/foundation/src/AspNetCore/obj/Release/net11.0/Rocket.Surgery.LaunchPad.Analyzers/Rocket.Surgery.LaunchPad.Analyzers.Validation.ValidatorGenerator/Rocket.Surgery.LaunchPad.AspNetCore.HealthChecks.LaunchPadHealthCheckOptions.Validator.5f4a97fe.g.cs#L55-L65)

Validates one member, if none of its rules waits.

```csharp
public sealed class LaunchPadHealthCheckOptionsGeneratedValidator
{
    public bool TryValidateMember(
        LaunchPadHealthCheckOptions value,
        string member,
        out ValidationResult result)
    {
        // ...
    }
}
```

## Parameters

- `value` ([LaunchPadHealthCheckOptions](/LaunchPad/pr-preview/pr-3771/api/rocket.surgery.launchpad.aspnetcore/launchpadhealthcheckoptions.md))
  The value the member is of.
- `member` (`string`)
  The member's name.
- `result` (`ValidationResult`)
  The failures of the member's rules, when the method returns `true`.

## Returns

`bool` -- `false` when a rule of the member is asynchronous: validate it with `IValidateMembers`1.ValidateMemberAsync`.

<a id="validate"></a>
<a id="validate-launchpadhealthcheckoptions"></a>

## Validate(LaunchPadHealthCheckOptions)

- Name: `Validate(LaunchPadHealthCheckOptions)`
- Returns: `ValidationResult`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3771-merge.Sha.3049fb5fcfb63a5da48c818479d0127537a014ee/foundation/src/AspNetCore/obj/Release/net11.0/Rocket.Surgery.LaunchPad.Analyzers/Rocket.Surgery.LaunchPad.Analyzers.Validation.ValidatorGenerator/Rocket.Surgery.LaunchPad.AspNetCore.HealthChecks.LaunchPadHealthCheckOptions.Validator.5f4a97fe.g.cs#L46-L49)

Validates a value without waiting: none of the type's rules waits.

```csharp
public sealed class LaunchPadHealthCheckOptionsGeneratedValidator
{
    public ValidationResult Validate(
        LaunchPadHealthCheckOptions value)
    {
        // ...
    }
}
```

## Parameters

- `value` ([LaunchPadHealthCheckOptions](/LaunchPad/pr-preview/pr-3771/api/rocket.surgery.launchpad.aspnetcore/launchpadhealthcheckoptions.md))
  The value.

## Returns

`ValidationResult` -- The rules the value did not meet.

<a id="validateasync"></a>
<a id="validateasync-launchpadhealthcheckoptions-cancellationtoken"></a>

## ValidateAsync(LaunchPadHealthCheckOptions, CancellationToken)

- Name: `ValidateAsync(LaunchPadHealthCheckOptions, CancellationToken)`
- Returns: `ValueTask<ValidationResult>`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3771-merge.Sha.3049fb5fcfb63a5da48c818479d0127537a014ee/foundation/src/AspNetCore/obj/Release/net11.0/Rocket.Surgery.LaunchPad.Analyzers/Rocket.Surgery.LaunchPad.Analyzers.Validation.ValidatorGenerator/Rocket.Surgery.LaunchPad.AspNetCore.HealthChecks.LaunchPadHealthCheckOptions.Validator.5f4a97fe.g.cs#L26-L36)

Validates a value.

```csharp
public sealed class LaunchPadHealthCheckOptionsGeneratedValidator
{
    public ValueTask<ValidationResult> ValidateAsync(
        LaunchPadHealthCheckOptions value,
        CancellationToken cancellationToken = default(CancellationToken))
    {
        // ...
    }
}
```

## Parameters

- `value` ([LaunchPadHealthCheckOptions](/LaunchPad/pr-preview/pr-3771/api/rocket.surgery.launchpad.aspnetcore/launchpadhealthcheckoptions.md))
  The value.
- `cancellationToken` (`CancellationToken`) `optional`
  A token that cancels the rules that wait.

## Returns

`ValueTask<ValidationResult>` -- The rules the value did not meet.

<a id="validatedeclared"></a>
<a id="validatedeclared-launchpadhealthcheckoptions-validationsink"></a>

## ValidateDeclared(LaunchPadHealthCheckOptions, ValidationSink)

- Name: `ValidateDeclared(LaunchPadHealthCheckOptions, ValidationSink)`
- Modifiers: `static`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3771-merge.Sha.3049fb5fcfb63a5da48c818479d0127537a014ee/foundation/src/AspNetCore/obj/Release/net11.0/Rocket.Surgery.LaunchPad.Analyzers/Rocket.Surgery.LaunchPad.Analyzers.Validation.ValidatorGenerator/Rocket.Surgery.LaunchPad.AspNetCore.HealthChecks.LaunchPadHealthCheckOptions.Validator.5f4a97fe.g.cs#L107-L108)

Checks the rules declared for [LaunchPadHealthCheckOptions](/LaunchPad/pr-preview/pr-3771/api/rocket.surgery.launchpad.aspnetcore/launchpadhealthcheckoptions.md) itself, and no others: the validator of a type that derives from it calls this.

```csharp
public sealed class LaunchPadHealthCheckOptionsGeneratedValidator
{
    public static void ValidateDeclared(
        LaunchPadHealthCheckOptions value,
        ref ValidationSink sink)
    {
        // ...
    }
}
```

## Parameters

- `value` ([LaunchPadHealthCheckOptions](/LaunchPad/pr-preview/pr-3771/api/rocket.surgery.launchpad.aspnetcore/launchpadhealthcheckoptions.md))
  The value.
- `sink` (`ValidationSink`)
  Where the failures go.

<a id="validatememberasync"></a>
<a id="validatememberasync-launchpadhealthcheckoptions-string-cancellationtoken"></a>

## ValidateMemberAsync(LaunchPadHealthCheckOptions, string, CancellationToken)

- Name: `ValidateMemberAsync(LaunchPadHealthCheckOptions, string, CancellationToken)`
- Returns: `ValueTask<ValidationResult>`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3771-merge.Sha.3049fb5fcfb63a5da48c818479d0127537a014ee/foundation/src/AspNetCore/obj/Release/net11.0/Rocket.Surgery.LaunchPad.Analyzers/Rocket.Surgery.LaunchPad.Analyzers.Validation.ValidatorGenerator/Rocket.Surgery.LaunchPad.AspNetCore.HealthChecks.LaunchPadHealthCheckOptions.Validator.5f4a97fe.g.cs#L71-L72)

Validates one member.

```csharp
public sealed class LaunchPadHealthCheckOptionsGeneratedValidator
{
    public ValueTask<ValidationResult> ValidateMemberAsync(
        LaunchPadHealthCheckOptions value,
        string member,
        CancellationToken cancellationToken = default(CancellationToken))
    {
        // ...
    }
}
```

## Parameters

- `value` ([LaunchPadHealthCheckOptions](/LaunchPad/pr-preview/pr-3771/api/rocket.surgery.launchpad.aspnetcore/launchpadhealthcheckoptions.md))
  The value the member is of.
- `member` (`string`)
  The member's name.
- `cancellationToken` (`CancellationToken`) `optional`
  The cancellation token.

## Returns

`ValueTask<ValidationResult>` -- The failures of the member's rules.
