---
title: Validation
description: LaunchPad's validation, part of Rocket.Surgery.LaunchPad.Foundation, writes one validator for each type at build time, from rule attributes, DataAnnotations and Validate functions, with no reflection and no expression trees.
---

LaunchPad has its own validation, in `Rocket.Surgery.LaunchPad.Foundation` (namespace `Rocket.Surgery.LaunchPad.Validation`). You
declare **rules** for a type, and a source generator writes one **validator** for it at build time: straight-line code, with no
reflection and no expression trees, so it works under trimming and native AOT. Every project that references Foundation has it. Set
`LaunchPadEnableValidation` to `false` in a project to turn it off there: no validator is written, and a type that still has rules is an error (LPAD7001).

:::caution[In progress]
LaunchPad's validation is being built ([#3374](https://github.com/RocketSurgeonsGuild/LaunchPad/issues/3374)). The samples validate
with it, and a request sent through Keryx is validated before its handler runs (see
[validating requests](../../guides/api-generators/#validation)).
:::

## Declaring rules

Rules come from three places, and the generator merges them into the one validator of the type.

**Attributes** on the members of a type that says `[Validate]`, from `Rocket.Surgery.LaunchPad.Validation.Rules`:

```csharp
using Rocket.Surgery.LaunchPad.Validation.Rules;

[Validate]
public sealed record CreateRocket
{
    [NotEmpty, MaxLength(30)]
    public string Name { get; init; } = "";

    [InclusiveBetween(1, 33)]
    public int Engines { get; init; }

    [ValidateNested]
    public IReadOnlyList<Stage> Stages { get; init; } = [];
}
```

The `System.ComponentModel.DataAnnotations` attributes the generator knows (`[Required]`, `[StringLength]`, `[Range]`,
`[RegularExpression]`, `[EmailAddress]` and others) are compiled the same way. A custom `ValidationAttribute` never runs: the
generator reports it and points at `[Must]` or a function.

Attributes are rules only on a type that says `[Validate]`, or that derives from a class that does. The attributes of any other
type are not read, so an Entity Framework entity keeps the `[StringLength]` that describes its column, and a generated API client its
`[Required]`, with nothing to mark:

```csharp
public class RocketEntity
{
    [StringLength(30)]
    public string SerialNumber { get; set; } = "";
}
```

An analyzer warns (LPAD3002) where a type that doesn't say `[Validate]` has one of LaunchPad's own rule attributes, and its fix adds
the attribute. A function or a class validator needs no `[Validate]` on the type it declares rules for.

**A function validator**: a static `Validate` method in any partial type. Its first parameter is the builder, and the others are
services the rules need:

```csharp
public static partial class CreateRocketRules
{
    private static void Validate(IValidationBuilder<CreateRocket> v, ICatalog catalog)
    {
        v.Ensure(x => x.Name).Must(name => !catalog.IsTaken(name)).WithCode("NameTaken").WithMessage("{Name} is taken");
        v.Ensure(x => x.Engines).GreaterThan(8).When(x => x.Stages.Count > 1);
    }
}
```

The body never runs. The generator reads it at build time and writes each chain as a method of the type that contains it, so a
`Validate` body may only call the builder.

**A class validator**: a partial class that implements `IValidatorDefinition<T>`, whose dependencies are its constructor's.

A member is validated with its own type's validator only where you say so, with `[ValidateNested]` or `.ValidateNested()`. An
analyzer warns about a member whose type has rules and that says neither that nor `[SkipValidation]`.

## Using a validator

The generator writes `Add{AssemblyName}Validators()` for each assembly. It registers the assembly's validators and those of the
assemblies it references.

```csharp
services.AddMyAppValidators();

public sealed class RocketService(IValidator<CreateRocket> validator)
{
    public async Task Create(CreateRocket request, CancellationToken cancellationToken)
    {
        ( await validator.ValidateAsync(request, cancellationToken) ).ThrowIfInvalid();
        // ...
    }
}
```

| You inject            | It gives                                                      |
| --------------------- | ------------------------------------------------------------- |
| `IValidator<T>`       | `ValidateAsync(value, cancellationToken)`.                    |
| `IValidateMembers<T>` | One member at a time, which a form does when a field changes. |

Validation is asynchronous, because a rule may wait (`MustAsync`). The validator of a type none of whose rules waits answers at
once, with a completed `ValueTask`.

A failure carries the path of the member (`Stages[2].Thrust`), a code that stays the same whatever the message says (`MaxLength`),
the message, a severity and the values of the message's placeholders. Only an error makes a result invalid: a rule declared as a
warning (`Severity = ValidationSeverity.Warning`) is reported and does not reject the value.

## Rules from other types

- A rule declared for a **base class** or an **interface** applies to every type that derives from or implements it, in the same
  assembly or in one that references it.
- `[InheritFrom<T>]` and `v.Include<T>()` bring `T`'s rules for the members the type takes from it. A `Validate` function can name
  those members too, to add rules of its own.
- The view model of a `[Mutable<T>]` type is validated as the `T` it makes, and one field at a time with `T`'s rules.
- An application can add rules to a type a library declares. Its validator runs the library's rules and then its own.

## Transports

The package of each transport answers a rejected request in its own shape, so an application with that transport has nothing to add; only forms
have an integration package, which the [LaunchPad SDK](../launchpad-sdk/) adds to a Blazor project unless `LaunchPadEnableValidation` is `false`. Each turns a `ValidationFailedException` into the answer an `UnprocessableEntity` case gets
(over HTTP without the `case`), so a client reads one form of failure, and sends the warnings of a request with its answer, whether the request was accepted or rejected.

| Package                                      | A rejected request                                                   | Warnings                                           |
| -------------------------------------------- | -------------------------------------------------------------------- | -------------------------------------------------- |
| `Rocket.Surgery.LaunchPad.AspNetCore`        | 422 problem details, with the failures of each path in `errors`      | the `Validation-Notices` header                    |
| `Rocket.Surgery.LaunchPad.Grpc`              | `InvalidArgument`, with the failures in `validation-failures-bin`    | the `validation-notices-bin` trailer               |
| `Rocket.Surgery.LaunchPad.HotChocolate`      | one `BAD_USER_INPUT` error, with the failures in `extensions.errors` | the `validationNotices` extension                  |
| `Rocket.Surgery.LaunchPad.Validation.Blazor` | the `LaunchPadValidator` component shows them in the form            | the form's notices, which `ValidationNotice` shows |

### Limits

`ValidationLimits` bounds what validating a request costs and how much an answer says of what is wrong with it. The defaults suit most
applications; change them with `services.Configure<ValidationLimits>(limits => limits.MaxFailures = 20)`.

| Limit             | Default    | What it limits                                                                            |
| ----------------- | ---------- | ----------------------------------------------------------------------------------------- |
| `MaxFailures`     | 100        | the failures of a result, warnings and information included, and the notices of an answer |
| `MaxPatternTime`  | 2 seconds  | the time of all the patterns of one request together                                      |
| `MaxNoticesSize`  | 1024 bytes | the `Validation-Notices` header, and the `validation-notices-bin` trailer                 |
| `MaxFailuresSize` | 4096 bytes | gRPC's `validation-failures-bin` trailer                                                  |
| `MaxDetailSize`   | 1024 bytes | the detail of gRPC's status                                                               |

The application doesn't start with a value that makes no sense: a limit of zero or less, or a size that is not between 256 bytes and 64 KiB.
The sizes are of what is sent, so after base 64 or percent-encoding. With the defaults the three of gRPC stay together below the 8 KB many clients
and proxies take.

- **A list that is cut says so.** Its last entry has the code `MoreFailures`, no path, and the message "There are more failures than are
  listed here". It is there over HTTP (in `errors`, under the empty path), gRPC and GraphQL, among the notices, and in the summary of a Blazor
  form. An `IValidationMessageProvider` can replace the message where a result was cut for the number of its failures. A header or trailer that is
  cut for its size has it in English, so a client goes by the code.
- **An entry is never cut in half.** One that doesn't fit is left out, and those after it that do fit are there. Only the text of gRPC's detail is
  shortened, and ends with `...` then.
- **No limit lets an invalid request through.** Validation stops at the first failure that doesn't fit, but only once there is an error. With
  warnings alone it goes on to the last rule, and an error it finds then takes the place of a warning.
- **A pattern that takes too long has failed**: the value gets the failure of its rule, and so does each pattern that comes after it in the
  request. The time is looked at before each pattern, so the last one can take as long again. A pattern written as text (`[Matches("...")]`,
  `Matches("...")`) never has more than 2 seconds for itself, also where `MaxPatternTime` is longer.
- **A `Regex` you pass to `Matches`** with no time limit, or a longer one, runs as a copy with this limit, which a `[GeneratedRegex]` pays for with
  its generated code. One that ignores case and is not `CultureInvariant` then runs itself too, as only it knows the letters of its culture. Give it
  a `matchTimeoutMilliseconds` of its own, or `RegexOptions.NonBacktracking`, and it runs as it is.
- **A pattern your own code runs**, as in a `Must`, has only the limit you give it. `Rule.Matches` has these limits, and throws a
  `RegexMatchTimeoutException` where the time is up: an answer of `false` would let a value through that must not match.

The mediator, the transports and the form apply the limits. Code that calls an `IValidator<T>` itself uses
`limits.ValidateAsync(validator, value)` with the `IOptions<ValidationLimits>` of the application. Without it each pattern has a time limit but all
of them together have none, and outside a request a result has the default number of failures.

`Rocket.Surgery.LaunchPad.OpenApi` states the rules in the OpenAPI document: required members, lengths, ranges, patterns, e-mail
addresses and URLs.

### Patterns

A document states a pattern as an ECMA-262 (JavaScript) expression, which doesn't read every pattern as .NET does. `[Matches]`,
`[RegularExpression]` and `Matches("...")` in a function check a value the way the document says it, so `^\d+$` takes the digits 0 to 9
only and `^[a-z]+$` rejects a line feed after the letters.
[Domain primitives](../domain-primitives/#patterns-and-the-published-documents) do the same, and that page lists the differences.

A pattern ECMA-262 can't express (`(?i)^abc$`, `^\p{IsGreek}+$`, or `RegexOptions.IgnoreCase` on one with letters) is checked as .NET reads
it and left out of the document, and LPAD3113 warns about it. A rule a document never states, a warning or one with a `When`, is not
reported. The generator reports LPAD3113, so `#pragma warning disable` doesn't reach it. To keep such a pattern, pass a
`[GeneratedRegex]` member to `Matches` in a `Validate` function: no document states a `Regex` you pass, and it is used as it is.

### Blazor forms

Put `<LaunchPadValidator />` inside the `EditForm`. The whole model is validated on submit, and a field when it changes, with
`EditContext.IsValidationPending` `true` for it while a rule that waits is running.

```razor
<EditForm Model="Model" OnValidSubmit="Save">
    <LaunchPadValidator />
    <ValidationSummary />
    <ValidationNoticeSummary />

    <InputNumber @bind-Value="Model.Crew" />
    <ValidationMessage For="() => Model.Crew" />
    <ValidationNotice For="() => Model.Crew" />

    @foreach (var stage in Model.Stages)
    {
        <InputNumber @bind-Value="stage.Thrust" />
        <ValidationMessage For="() => stage.Thrust" />
    }
</EditForm>
```

- **Only an error keeps the form from being submitted.** Warnings and information are not messages of the form but its notices.
  `ValidationNotice` shows those of one field, `ValidationNoticeSummary` those of the whole form, with the CSS classes `validation-warning` and
  `validation-info`. A component of your own reads them with `editContext.GetValidationNotices()` when `OnValidationStateChanged` is raised.
- **A failure is shown at its own input**, also in a nested object (`Pilot.Name`) and in an item of a list (`Stages[1].Thrust`, `Tags[0]`), and
  goes away when that input is put right. This works for the members the model's rules validate with `[ValidateNested]`, `[ValidateWith<T>]` or
  `EnsureEach`, and for a view model in a `[Mutable<T>]` view model. The failure is in the summary only where Blazor can't tell the inputs apart
  (a nested struct, an item of an `ImmutableArray`), and for a collection inside an item whose `EnsureEach` rules are those of a base class.
- **What is submitted is what was validated.** Where something changes while the rules of a submit run, they run again, and where the validator
  goes away meanwhile the form isn't submitted.

The design and the decisions behind it are in
[`docs/design/validation.md`](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/main/docs/design/validation.md) and
[ADR-0013](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/main/docs/adr/0013-launchpad-owns-validation.md).

## Diagnostics

[Validation](../../diagnostics/validation/) has every diagnostic from LPAD3001 to LPAD3113, with what is wrong and how to fix it.
