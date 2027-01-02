# Spec: LaunchPad validation

Status: in progress, tracked by [#3374](https://github.com/RocketSurgeonsGuild/LaunchPad/issues/3374). The runtime (`foundation/src/Foundation/Validation`) exists, and the generator (`foundation/src/Analyzers/Validation`) writes validators from attribute rules, function validators and class validators; base classes, interfaces, `[InheritFrom]`, `[Mutable]`, composition across assemblies and the integrations are not built yet. "As built" at the end lists where the code differs from this document. The decision is [ADR-0013](../adr/0013-launchpad-owns-validation.md).

## Objective

LaunchPad owns validation. It is part of `Rocket.Surgery.LaunchPad.Foundation`, whose analyzer assembly writes one validator per validated type at build time (it was designed as a package of its own, `Rocket.Surgery.LaunchPad.Validation`; see "As built"). It replaces ZeroAlloc.Validation everywhere in this repository.

Why: ZeroAlloc.Validation is attribute-only, its generator can't compose with `[Mutable]` and `[InheritFrom]`, and LaunchPad controls neither its output nor its vocabulary.

The rules of a type come from several places, and the generator merges all of them into one generated validator:

1. LaunchPad rule attributes on the type's members (a full set, one per fluent rule).
2. `System.ComponentModel.DataAnnotations` attributes, compiled to inline checks.
3. Function validators: `static void Validate(IValidationBuilder<T> v, ...dependencies)`.
4. Class validators: a class with constructor-injected dependencies that implements `Validate(IValidationBuilder<T> v)`.
5. The rules of `T`'s base classes and interfaces.
6. The rules carried over by `[InheritFrom<TSource>]` and `[Mutable<TTarget>]`.

Nothing is interpreted at run time: no reflection, no expression trees, no rule objects. The `Validate` bodies are a build-time DSL; the generator reads them and they never execute.

### Out of scope

- FluentValidation API compatibility, or a migration shim from it.
- A runtime rule engine, or rules defined at run time.
- Arbitrary C# statements in a `Validate` body.
- A separate repository.

## Decisions and assumptions

Items marked _(decided)_ were settled in the interview. The rest are proposals; correct any of them.

1. **Names** _(decided)_. Authoring: `IValidationBuilder<T>`, whose `Ensure` returns an `IMemberRules<T, TMember>`, and `IValidatorDefinition<T>` (the class shape). Consuming: `IValidator<T>`, which is asynchronous; there is no synchronous interface (see "As built"). Result: `ValidationResult` holding `ValidationFailure`s.
2. **A failure carries** _(decided)_ `Path` (`Stages[2].Thrust`), `Code` (stable, the rule's name by default, e.g. `MaxLength`), `Message`, `Severity` (`Error`, `Warning`, `Info`) and the values of the message's placeholders. Only `Error` makes a result invalid. Warnings and info travel to clients on every transport, on successful responses too: each integration defines its shape for them (problem details and GraphQL extensions, gRPC trailers).
   **Messages** _(decided)_: each rule has a default English template compiled in. At run time an optional `IValidationMessageProvider`, keyed by code, can replace any message (an `IStringLocalizer` adapter is the expected use), and transports send the code and placeholder values so a client can localise for itself.
3. **Merge order**: the rules of the base classes, the farthest first, then of the interfaces, then the type's own, member by member in the order the members first have a rule; for one member, its attributes, then the rules carried by `[InheritFrom]` and `Include`, then the type's functions and classes in a stable order (file path, then position). Every rule runs; a chain stops at its first failure only where `.StopOnFailure()` says so.
4. **Nested values are validated where asked** _(decided)_: `[ValidateNested]` on the member, or `.ValidateWith()` in a chain, validates it with its type's validator (a collection item by item) and prefixes its failures with the member's path. An analyzer warns on every member whose type has rules and that is marked neither `[ValidateNested]` nor `[SkipValidation]`, with a fix for each.
5. **Containing types are partial.** The generator writes the validator inside the type that declares the function or class, so the rewritten rules can reach its private members and the captured dependencies. A non-partial container is a build error.
6. **Dependencies** of every function and class that contributes to `T` become constructor parameters of the generated validator, resolved from DI. A `CancellationToken` parameter is the call's token, not a dependency. Dependencies travel with carried rules _(decided)_: a type that inherits a rule that needs a service takes that service too, and one that inherits an async rule is async-only.
7. **Attribute name overlap** _(decided)_. LaunchPad's `[MaxLength]`, `[MinLength]`, `[Range]`, `[EmailAddress]` and others share names with DataAnnotations (and `[MaxLength]`, `[Regex]`, `[Trim]` with Primitives' rule attributes, which are `internal` and generated into each project). The LaunchPad attributes live in `Rocket.Surgery.LaunchPad.Validation.Rules`, a namespace of their own that a file imports deliberately, and an analyzer reports the ambiguous case with a fix. A member typed as a domain primitive is valid by construction; its Primitives rules are not repeated.
8. **Integrations stay packages** _(decided)_, renamed from `Rocket.Surgery.LaunchPad.ZeroAlloc.*` to `Rocket.Surgery.LaunchPad.Validation.{AspNetCore,Blazor,Grpc,HotChocolate}` ([ADR-0002](../adr/0002-package-per-integration.md)). Amended 2027-01-01: only `Validation.Blazor` is a package; the other three are part of `Rocket.Surgery.LaunchPad.AspNetCore`, `.Grpc` and `.HotChocolate` ([ADR-0013](../adr/0013-launchpad-owns-validation.md)).
9. **Diagnostics** are `LPAD3001` and up (analyzers) and `LPAD3101` and up (generator).

## Authoring

```csharp
using Rocket.Surgery.LaunchPad.Validation;
using Rocket.Surgery.LaunchPad.Validation.Rules;

public static partial class CreateRocket
{
    public readonly partial record struct Request
    {
        [NotEmpty, MinLength(10), MaxLength(30)]
        public string SerialNumber { get; init; }

        [IsInEnum]
        public RocketType Type { get; init; }

        public ImmutableArray<Stage> Stages { get; init; }
        public Crew? Crew { get; init; }
    }

    // A function validator: the builder first, then whatever it needs injected.
    private static void Validate(IValidationBuilder<Request> v, IRocketCatalog catalog)
    {
        v.Ensure(x => x.Crew).NotNull().When(x => x.Type == RocketType.Crewed);

        v.EnsureEach(x => x.Stages, stage => stage.Ensure(x => x.Thrust).GreaterThan(0));

        v.Ensure(x => x.SerialNumber)
           .MustAsync((serial, ct) => catalog.IsFree(serial, ct))
           .WithCode("SerialNumberTaken")
           .WithMessage("{Name} '{Value}' is already in use");
    }
}

// A class validator: dependencies in the constructor.
internal partial class RequestValidator(TimeProvider time) : IValidatorDefinition<CreateLaunchRecord.Request>
{
    public void Validate(IValidationBuilder<CreateLaunchRecord.Request> v) =>
        v.Ensure(x => x.ScheduledLaunchDate).GreaterThan(_ => time.GetUtcNow());
}

// Rules for everything that implements an interface, or derives from a base class.
internal static partial class AuditRules
{
    private static void Validate(IValidationBuilder<IHasOwner> v) => v.Ensure(x => x.OwnerId).NotDefault();
}
```

### The builder vocabulary

| Call                                                                                      | Meaning                                                                                                                                                      |
| ----------------------------------------------------------------------------------------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------ |
| `v.Ensure(x => x.Member)`                                                                 | Starts a chain of rules for one member. `v.Ensure(x => x)` starts one for the whole value (cross-member rules).                                              |
| `v.EnsureEach(x => x.Items, item => ...)`                                                 | Rules for each item of a collection; the callback gets a builder of the item type. Simple items take rules directly: `v.EnsureEach(x => x.Tags).NotEmpty()`. |
| `.NotNull()`, `.NotEmpty()`, `.NotDefault()`, `.MaxLength(n)`, `.GreaterThan(...)`, ...   | Built-in rules. Each has an attribute of the same name. A comparison takes a constant or a lambda over the model.                                            |
| `.Must(predicate)`, `.MustAsync(predicate)`                                               | A custom rule: a lambda or a method group, over the member's value or over `(model, value)`.                                                                 |
| `.When(x => ...)`, `.Unless(x => ...)`                                                    | The chain's rules so far apply only under the condition.                                                                                                     |
| `v.When(x => ..., v => { ... })`                                                          | A group of chains under one condition.                                                                                                                       |
| `.WithMessage(template)`, `.WithCode(code)`, `.WithSeverity(severity)`, `.WithName(name)` | Change the preceding rule's failure. Templates take `{Name}`, `{Value}` and the rule's own placeholders, with format specifiers.                             |
| `.StopOnFailure()`                                                                        | The chain stops at its first failing rule.                                                                                                                   |
| `.ValidateNested()`, `.ValidateWith<TValidator>()`                                        | Validates the member with the validator of its type, or with a named one.                                                                                    |
| `v.Include<TOther>()`                                                                     | Applies the rules of another type whose members `T` shares by name and type.                                                                                 |

A rule is checked by a static method that returns `bool` (the built-in ones are on `Rule`) and carries its code and message in a `[RuleDefaults]`. The extension method of `IMemberRules<T, TMember>` that declares it, and the attribute of the same name, each carry a `[ValidationRule(typeof(Rule), nameof(Rule.MaxLength))]` that names it; the generator writes a call to the method, with the member's value and then the arguments. That is how an application or library adds to the vocabulary: its own method, extension method and attribute (derived from `RuleAttribute`).

### What a `Validate` body may contain

Only builder calls, as expression statements or an expression body. Lambdas may read the model, the member's value, the function's parameters and the class's fields, and may call any method. Anything else (locals, `if`, loops, `await` outside a `MustAsync` lambda) is a build error that names the statement.

### Discovery

Function and class validators are found by shape, as Keryx finds handlers. Attribute rules are read only from a type that says `[Validate]`.

- A method named `Validate` that returns `void` and whose first parameter is `IValidationBuilder<T>`, in any partial type.
- A partial class that implements `IValidatorDefinition<T>`.
- A type with rule attributes on its members and nothing else.

Several functions and classes for the same `T` merge. A function or class for a base class or interface applies to every type that derives from or implements it.

## What is generated

Each assembly generates only for the rules it declares; it never re-emits another assembly's. For each `T` an assembly has rules for:

- A sealed validator class for those rules, implementing `IValidator<T>`. When no rule waits, its `ValidateAsync` completes synchronously.
- One static **rule method** per member (and one for the whole-value rules), holding that member's checks as straight-line code. The validator calls them in merge order.
- A **rule manifest**: attributes on the validator that list, per member, the rule method, the members and dependencies it reads, whether it is async, and each built-in rule's kind and arguments.
- `AddLaunchPadValidators()` for the assembly, and an `IValidateOptions<T>` adapter where the project references `Microsoft.Extensions.Options`.

**Composition at registration.** When several assemblies have rules for the same `T` (its own, a library's, the application's), the registration generated in the outermost assembly composes them: it reads the manifests of its references and registers one `IValidator<T>` that runs each assembly's validator once, in reference order and then its own. A library's own `AddLaunchPadValidators()` composes what that library can see, so it works alone; the application's replaces it.

The manifest is what makes the rest work from metadata, with no source to read:

- **`[InheritFrom<TSource>]`**: the inheriting type's validator calls `TSource`'s rule methods for each copied member with its own values, in the same assembly or from a reference. A rule that reads an excluded member is dropped with a warning. The inheriting type's own attributes, functions and classes add to them.
- **Base classes and interfaces**: the same, for the members they declare.
- **`[Mutable<TTarget>]`**: the view model's validator validates the whole value as `TTarget` (as today, through `ToImmutable()`), and adds a per-member entry point that calls `TTarget`'s rule methods for one member, which is what a Blazor field needs. A member with only synchronous rules validates synchronously; one with async rules validates asynchronously and the Blazor integration shows the field as pending until it finishes. Submit awaits the whole validator. No rule is skipped. The generator recognises `[Mutable]` and `[InheritFrom]` by name and derives their members with the same code the generators that write them use (`foundation/src/Analyzers/Members/GeneratedMembers.cs`).
- **OpenAPI**: the API generators read the built-in rules' kinds and arguments from the manifest instead of ZeroAlloc's attributes (`foundation/src/Analyzers/Hosts/Operations/SchemaRules.cs`).

### Synchronous use of an async validator

_(superseded)_ The first design had a synchronous `IValidate<T>` beside the asynchronous interface, with a build error (LPAD3002) and a code fix where a type with an asynchronous rule was validated synchronously, and an error (LPAD3113) on an asynchronous rule added to a type its own assembly validated synchronously. Both went with the synchronous interface: see "As built".

DataAnnotations: the attributes the generator knows (`[Required]`, `[StringLength]`, `[MaxLength]`, `[MinLength]`, `[Length]`, `[Range]`, `[RegularExpression]`, `[EmailAddress]`, `[Url]`, `[Phone]`, `[CreditCard]`, `[Compare]`, `[AllowedValues]`, `[DeniedValues]`, `[Base64String]`) become the same inline checks as their LaunchPad equivalents, and `ErrorMessage` becomes the message. Nothing else from DataAnnotations runs _(decided)_: a custom `ValidationAttribute`, `IValidatableObject`, `[CustomValidation]`, `[MetadataType]` and `[Range(typeof(T), string, string)]` are each a build diagnostic that points at `[Must]` or a `Validate` function.

## As built

Where the code so far differs from the text above:

- **The generated validator** is `{Type}GeneratedValidator`, a class of its own beside the type: `{Type}Validator` is the name an application gives its class validator. A nested type's has the names of the types around it, `{Outer}_{Type}GeneratedValidator`, and an underscore in a name is `_0`, so that `A_B` (`A_0BGeneratedValidator`) and `B` in `A` (`A_BGeneratedValidator`) have different ones.
- **The rules of a function or a class validator** are written into the type that contains it, as `Validate{Type}_{Member}` methods, in a file that repeats the usings of the file they come from. The names are written as in a validator's name, with `_0` for an underscore. A second function of one type for the same type, or for another type of the same name, has its methods numbered (`ValidateRocket_2`), in the order of the functions. Each lambda is copied as a local function, so it reads the function's dependencies and the type's private members by the names it was written with.
- **A private `Validate` function is never called**, so the compiler and formatters would take it for unused (`dotnet format` deletes it under IDE0051). The rule methods written from it name it (`DeclaredBy = nameof(Validate)`), which makes it used.
- **A chain is about one member** (`x => x.Member`) or the whole value (`x => x`); a path through another member (`x => x.Engine.Name`) is an error. Rules for the members of a member go in that member's type, or in `EnsureEach` for a collection.
- **Lifetimes**: a validator that takes services, or that validates a member with the member's validator, is scoped; the others are singletons. Only a singleton none of whose rules waits is an `IValidateOptions<T>`.
- **`ValidateNested` in a chain** can't be under a condition.
- **A validator holds only the rules declared for its type** in its assembly. Each has a rule method for every member with rules (`Ensure{Member}`, and `Ensure_Value` for the rules about the whole value), which checks that member's attributes, then the rules it carries, then calls the rule methods of the functions and classes; `ValidateDeclared` runs them all, and `Validate` runs the `ValidateDeclared` of every validator of what the type is, then its own. A rule method is static unless it takes a service, a class validator or the validator of the member. These methods, with their `[GeneratedRule]`, are the rule manifest: the generator reads them from a referenced assembly's validators, which it finds by the name of the type (`{Type}GeneratedValidator`, in the assembly that declares the type) and by `[assembly: ContributedValidator]`.
- **Base classes and interfaces.** A type's validator calls the validator of each base class and each interface that has rules, in this compilation or a referenced assembly. A type with no rules of its own gets a validator when something it derives from has one. An interface, or an abstract class, with rules has a validator too (`IValidator<IHasName>`). The attributes of a base class's members are read into the validator of the first type down the chain that has a validator: a base class this compilation can't write one for (a generic one, one of an assembly that doesn't run the generator) has its attributes read by each type that derives from it.
- **`[InheritFrom]` and `Include<TOther>()`** carry rules member by member: the rule method of a copied member calls the rule method `TOther`'s validator has for it. Where that method takes services, the validator takes `TOther`'s validator, which the registration adds; where it waits, the type is asynchronous only. A member's rules are not carried when they read the whole `TOther` (a `Must((x, value) => ...)`, a `When`), compare it with a member that was not copied, or the member's type differs: LPAD3112, a warning, says which. The generator works out which members `[InheritFrom]` copies with the code that copies them (`foundation/src/Analyzers/Members/GeneratedMembers.cs`). `Include` takes the members the two types share by name and type. Rules both bring run once.
- **A function may name the members `[InheritFrom]` and `[Mutable]` write.** One generator can't see what another writes, so where a function names something one of their types doesn't declare, it is read with a copy of the compilation that has the parts those generators write (`foundation/src/Analyzers/Members/GeneratedParts.cs`, which asks the generators themselves for the text). Everything that reads a compilation shares that copy, the operation hosts included, and it is not made where nothing needs it.
- **`[Mutable<T>]`**: the view model's validator validates the whole value as `T` (`ToImmutable()`, with the `IValidator<T>` its constructor is given, which it awaits), then the view model's own rules.
- **`IValidateMembers<T>`** is the per-member entry point, and every generated validator is one, not only a view model's: `TryValidateMember(value, member, out result)` checks the rules of one member, from every validator of what the type is, and returns `false` when one of them waits; `ValidateMemberAsync` checks them either way. A view model checks the rules `T` and its base classes and interfaces have for the member with the view model's value, without making a `T`; a rule that reads the whole `T` is left to the validation of the whole view model.
- **Rules for a type of another assembly.** A `Validate` function may declare rules for any class, struct, record or interface the compilation can reach. For a type another assembly declares, the validator is `{Type}In{Assembly}GeneratedValidator`, in the type's namespace; it runs the validators the referenced assemblies have for the type, then its own rules, and the registration replaces what is registered for the type with it (`RemoveAll`, then add), so the rules of each assembly run once. `[assembly: ContributedValidator]` tells the assemblies that reference this one about it.
- **String rules** (`EmailAddress`, `Url`, `Matches`) are declared for `IEquatable<string>`, and the length rules for `IEnumerable`, so the rules after them still see a `string` member as `string` and a `string?` one as `string?`. `IMemberRules<T, out TMember>` is covariant, so a rule an application declares for a base type applies to the members of derived ones.
- **In the mediator pipeline.** A request sent through Keryx is validated before its handler by Foundation's `LaunchPadValidatorBehavior` template, which answers a request with errors with the `UnprocessableEntity` case of its response; `LaunchPadValidatorsJoint` registers the validators. A stream request, a request with no response and a notification have no response to answer with ([ADR-0014](../adr/0014-a-stream-reports-a-failure-by-throwing.md)): an invalid request without a response, or whose response has no case for the failures (LPAD1045), throws `ValidationFailedException`, an invalid stream throws when its first item is requested, and `LaunchPadNotificationValidatorBehavior` throws for an invalid notification before its handlers run. The integration packages translate that exception into their transport's error shape.
- **`[Validate]` opts a type in.** The rule attributes of a type's members (LaunchPad's and the `System.ComponentModel.DataAnnotations` ones) are rules only where the type says `[Validate]`, or derives from a class that does; otherwise they are not read, the type gets no validator from them and it counts as having no rules where another type has a member of it. An Entity Framework entity and a generated API client keep their attributes that way, with nothing to mark. LPAD3002 warns where a type that doesn't say `[Validate]` has one of LaunchPad's own rule attributes, which mean nothing but a rule, and its fix adds the attribute. A `Validate` function or a class validator declares rules for a type whether or not it says `[Validate]`, and `[Mutable]` and `[InheritFrom]` carry the rules of the type they copy without it; rules the copying type adds itself need it.
- **Part of Foundation.** There is no `Rocket.Surgery.LaunchPad.Validation` package and no analyzer package of its own: the runtime is in Foundation and the generator in LaunchPad's one analyzer assembly, so every project that references Foundation runs it. `LaunchPadEnableValidation=false` turns validation off in a project. The SDK adds the integration packages without the project asking.
- **ZeroAlloc.Validation is removed** (phase 6). Nothing references it: the `Rocket.Surgery.LaunchPad.ZeroAlloc.*` packages, the SDK's detection of the library, Foundation's `LaunchPadValidationBehavior` and `LaunchPadMutableValidatorsJoint` templates and the validator `[Mutable]` wrote are gone, and `SchemaRules` reads LaunchPad's attributes only. `LaunchPadHealthCheckOptions` says `[Validate]`, and `HealthChecksJoint` registers the validator the analyzer writes for it, which is the options' `IValidateOptions`.
- **One interface, asynchronous.** `IValidator<T>` has `ValidateAsync` and nothing else; the synchronous `IValidate<T>` and the LPAD3002 (with its fix) and LPAD3113 it had are gone; both IDs now report something else. The class shape that declares rules is `IValidatorDefinition<T>`. A validator none of whose rules waits writes `ValidateAsync` without a state machine: it returns a completed `ValueTask`, a cancelled one if the token already is, and a faulted one if a rule throws. A member validated with its own validator, and the whole value of a `[Mutable]` view model, go through the `IValidator<T>` registered for the type, so a type that has either always awaits. `IValidateMembers<T>.TryValidateMember` still answers at once for a member whose rules don't wait.
- **Registration** is `Add{AssemblyName}Validators()`, public, one per assembly, and it calls the same method of each referenced assembly. Each validator is registered as the type's `IValidator<T>` and its `IValidateMembers<T>`. An `internal AddLaunchPadValidators()` in every assembly would be ambiguous in any project that sees another's internals (`InternalsVisibleTo`), which this repository's tests do.
- **Options**: there is no adapter. Each validator of a class implements `IValidateOptions<T>` itself and is registered as one, so an options class with rules is validated wherever it is used.
- **Nested validators** are given to the validator's constructor, as the `IValidator<T>` registered for the member's type, so what is given is the composed validator the application registered. A validator can't be given one that is made with it: for a type with a member of its own type, or two types that validate each other, the generator finds the cycle (through the validators of this compilation, and the constructors of those of referenced assemblies) and that validator alone is asked of an `IServiceProvider` when it is first used. The same holds for the validator of the type a `[Mutable]` view model is of, and for one that can't be named in a public constructor.
- **A pattern in an attribute** (`[Matches]`, `[RegularExpression]`) is an interpreted `Regex` held by the validator: the regular expression generator can't see what another generator writes. A `Validate` function can pass a `[GeneratedRegex]` member.
- **A pattern is checked the way it is published** ([#3544](https://github.com/RocketSurgeonsGuild/LaunchPad/issues/3544)). A schema's `pattern` is an ECMA-262 expression, so the generator reads the .NET one (`foundation/src/Shared/Patterns`), writes its ECMA-262 form in the rule manifest and builds a `Regex` that matches the same values. `RegexOptions.ECMAScript` doesn't do that: `$` still matches before a last line feed and `\p{IsGreek}` is still accepted. A pattern ECMA-262 can't express is checked as .NET reads it, left out of the manifest's rule, and reported (LPAD3113, a warning). A `Regex` a function passes is the application's own, and was never published.
- **DataAnnotations** compiled so far: `[Required]`, `[StringLength]`, `[MaxLength]`, `[MinLength]`, `[Length]`, `[Range]` of numbers, `[RegularExpression]`, `[EmailAddress]`, `[Url]` and `[Compare]`. `[Phone]`, `[CreditCard]`, `[Base64String]`, `[AllowedValues]` and `[DeniedValues]` are reported (LPAD3104, a warning) until they have rules of their own.
- **`[Must]`** names a method of the validated type, static or not, that takes the member's value and returns `bool`; it must be public or internal, because the validator is a class of its own. An asynchronous one is an error: declare it with `MustAsync` in a function.
- **Generic types** with rules are an error (LPAD3101) for now.
- **LPAD3001** looks only at types that have rules themselves: a type with no rules and a member whose type has them is not reported.

- **A rejected value is an exception at the transport**: `ValidationFailedException`, which carries the result and which `ValidationResult.ThrowIfInvalid()` throws. Each transport's package (`Rocket.Surgery.LaunchPad.AspNetCore`, `.Grpc`, `.HotChocolate`; for forms the integration package `Validation.Blazor`) turns it into its transport's error shape, as the ZeroAlloc packages did with that library's exception; none validates by itself. What throws it for a request is the mediator pipeline, which is not written: it waits for the mediator switch (phase 5, still open).
- **Failures on the wire** carry `path`, `code`, `message` and `arguments`, the values of the message's placeholders as text (a number or a date in its invariant form, so a JSON context needs no entry for each type). Over HTTP: `errors` by path, each failure with its `code`, `message` and `arguments` but not the value the client sent (a rule that compares two members names the other one, in its message too), in the form of the `UnprocessableEntity` and `Invalid` cases; a thrown failure is a 422 `ValidationFailedProblemDetails`, which has the same `errors`. Over gRPC: `InvalidArgument`, the name of the case in the `case` trailer, the errors in the status detail and as a JSON array in the `validation-failures-bin` trailer (a path is not a valid metadata key, and a message need not be ASCII). In GraphQL: one `BAD_USER_INPUT` error with the name of the case in `extensions.case` and the same object as HTTP's in `extensions.errors`. `ValidationErrors` writes the forms of gRPC and GraphQL, for a case and for a thrown failure alike.
- **GraphQL keeps one error for a rejected request**, with the failures in `extensions.errors`, and not a `VALIDATION` error for each failure. A field that is rejected is one error, as for every other case of a union. `errors` is the object a client of HTTP reads, so one parser reads both, and a client doesn't have to find out which of several errors are about one field. And `extensions.case` tells `Invalid` from `UnprocessableEntity`, which a list of `VALIDATION` errors has no place for.
- **Warnings are never among the failures.** Whether a request is accepted or rejected, and whatever its operation answers with, they are among the notices of the answer.
- **Limits** (`ValidationLimits`) are kept in two places. `Begin()` puts them, with the time the request's patterns have left, in an `AsyncLocal`
  that the sinks and `Rule.MatchesInTime` read, so the signatures of the rule methods didn't change; the outermost one counts, and what outlives it
  (the events of a GraphQL subscription) has none until it begins its own. `Rule.MatchesInTime` is the check of the rule and answers `false` when the
  time is up. `Rule.Matches` is for an application's code, which may negate the answer, and throws. `ValidationNotices` holds the ones a transport cuts its header and trailers to, as the code
  generated for a union case is static and has no services. The HTTP middleware doesn't call `Begin()`: a WebSocket is one HTTP request, and a
  Blazor circuit or a SignalR connection would use up its time.
- **A cut list ends with an entry** (`MoreFailures`) and not with a flag beside it: the same thing then says so in an object by path, a JSON
  array in a header, the text of a status and a form, and whoever shows every message shows that one too. The sink looks for one failure more
  than fits before it says so, so a list of exactly the limit is not called cut.
- **The warnings of a request** go through `ValidationNotices`: whatever validates a request adds what did not reject it (the validator behaviors do, and a transport adds those of a `ValidationFailedException`), and the transport sends it. A transport begins the notices before the request is handled and they are ambient from there (an `AsyncLocal`), registered scoped as the ones of the request being handled: a GraphQL resolver runs in a scope of its own, and a scoped service alone would never reach the response. They travel as the `Validation-Notices` response header over HTTP (a JSON array), the `validation-notices-bin` trailer over gRPC, and the `validationNotices` extension of a GraphQL result. Once an HTTP response has begun its notices are complete and take no more: the calls of a SignalR hub and the work of a Blazor circuit run in the request that opened the connection, and would fill its list until it closes. A GraphQL batch of variables runs its sets side by side in one request, so the first result has the notices of all; a deferred result and the events of a subscription have none.
- **OpenAPI at run time** reads `ValidationManifest`, the rules of each validated type as data: the generator writes one as the validator's `Manifest` (with the rules of what the type derives from) and the registration adds it. `ValidationOpenApiSchemaTransformer`, in `Rocket.Surgery.LaunchPad.OpenApi`, states the rules of a schema property from the member System.Text.Json serializes it from, whichever way the rule was declared. In the manifest a rule under a condition, a warning, and a rule about a member of a collection's item start with `when` and are left out; a rule about the items of a collection starts with `each` and goes to the `items` schema.
- **OpenAPI at build time** (the API generators, `SchemaRules`) reads LaunchPad's rule attributes from the request's members. It can't read the manifest of a type in the same compilation, which another generator writes, so the rules of a `Validate` function reach the document only through the transformer above.
- **Blazor** uses the asynchronous form validation .NET 11 added: `LaunchPadValidator` validates a field that changes with `IValidateMembers<T>`, at once when its rules are synchronous and otherwise as `EditContext.RegisterAsyncFieldValidator`, so `IsValidationPending` is the pending state and a later change cancels an earlier one; `EditContext.ValidateAsync` awaits the whole model, and the obsolete `Validate` throws, as the form does for any asynchronous validator. The validator is found by the model's run-time type through `ObjectValidators`, which the generated registrations fill in, with no reflection. Blazor knows an input by the object that has the member and the member's name, so a failure's path has to lead back to an object: the generated `IValidateMembers<T>.FindNested` hands the objects a validator validates, each with its validator, to `ValidatedFields`, which finds the object of a path and the rules of an input. No expression is compiled and nothing is found by reflection. Only errors go into the form's message store, as Blazor doesn't submit a form that has a message. Warnings and information are kept beside it (`GetValidationNotices`), and `ValidationNotice` and `ValidationNoticeSummary` show them.

## Tech stack

- .NET 11, C# 15, `$(LaunchPadTargetFrameworks)`; the analyzer package targets `netstandard2.0`.
- Roslyn incremental generators; the generated code and the manifest are the only contract between assemblies.
- No dependency on any other LaunchPad package. `Microsoft.Extensions.DependencyInjection.Abstractions` only.
- Tests on TUnit with Verify snapshots, as everywhere else.

## Commands

```
Build:  mise run build
Test:   dotnet run --project foundation/test/Validation.Tests
        dotnet run --project foundation/test/Validation.Analyzers.Tests
Format: hk fix
Check:  hk check
```

## Project structure

```
foundation/src/Foundation/Validation/           runtime: builder and validator interfaces, result types, rule attributes, built-in rule methods
foundation/src/Analyzers/Validation/            generator, analyzers, code fixes, in LaunchPad's one analyzer assembly (ADR-0004)
foundation/src/Analyzers/Members/GeneratedMembers.cs    the [Mutable] and [InheritFrom] member models the generators share
foundation/src/Validation.Blazor/               the integration for forms; AspNetCore, Grpc and HotChocolate answer a failure themselves
foundation/test/Validation.Tests/               behaviour of generated validators
foundation/test/Validation.Analyzers.Tests/     generator snapshots and diagnostics
docs/adr/0013-launchpad-owns-validation.md
```

## Testing strategy

- **Generator snapshots** (Verify) for each rule source alone and merged: attributes, DataAnnotations, function, class, base class, interface, `[InheritFrom]` (same assembly and referenced), `[Mutable]`.
- **Behaviour tests** that run the generated validators: every built-in rule's pass and fail cases, paths for nested values and collections, conditions, messages and placeholders, severity, sync and async entry points.
- **Diagnostics tests** for each `LPAD3xxx`, with the code fix where there is one.
- **End to end** in `sdk/test/Sdk.Tests`: a packed package, a throwaway application, and a referenced library whose rules are inherited across the assembly boundary.
- **AOT**: one of the samples `build/Samples.cs` publishes with native AOT validates a request, with no trim or AOT warnings from the package.
- The existing `test/ZeroAlloc.*.Tests` and sample tests are ported, not rewritten: they are the regression suite for the integrations.

## Plan

Each phase is one or more sub-issues of a new epic; later phases depend on earlier ones.

1. **ADR-0013 and the runtime package**: interfaces, result types, rule attributes, built-in rule methods. No generator.
2. **Generator, attributes only**: validators, rule methods, manifest and registration for LaunchPad attributes and DataAnnotations; nested values and collections.
3. **Function and class validators**: the DSL, dependencies, sync and async, the body diagnostics.
4. **Composition**: base classes and interfaces, `[InheritFrom]`, `[Mutable]` (moving the validator out of `MutableGenerator`), across assemblies.
5. **Integrations**: mediator pipeline on Keryx, ASP.NET Core problem details and OpenAPI, gRPC, HotChocolate, Blazor, options. The API generators read the manifest.
6. **Port and remove**: samples, `LaunchPadHealthCheckOptions`, the SDK's detection targets, docs site, `AGENTS.md`, `GLOSSARY.md`, the readme; ZeroAlloc.Validation and its packages leave `Directory.Packages.props`.

Phases 2 to 4 can't run in parallel (one generator); the integrations of phase 5 can, once phase 4's manifest is stable. The mediator part of phase 5 waits for the Keryx switch to land.

## Boundaries

- **Always**: generated code only, no reflection or expression trees; every rule has an attribute and a fluent form with the same name; a new diagnostic for every construct the generator refuses; update `AGENTS.md` and the glossary in the pull request that makes them untrue.
- **Ask first**: adding, renaming or removing a package (each needs its ticket); a dependency beyond `Microsoft.Extensions.DependencyInjection.Abstractions`; touching mediator code while the Keryx switch is in flight; changing `[Mutable]` or `[InheritFrom]` behaviour beyond validation.
- **Never**: a runtime fallback that interprets rules; a `Version` in a `.csproj`; editing `plans/dovetail-migration.md`.

## Success criteria

- No project, sample or test references `ZeroAlloc.Validation`, `ZeroAlloc.Validation.Inject`, `ZeroAlloc.Validation.Options` or `ZeroAlloc.Mediator.Validation`, and no source mentions them.
- A type with attributes, a function validator, a class validator, an interface's rules and `[InheritFrom]` from a referenced assembly gets one validator whose failures cover all five, proven by a test.
- Every validator is an `IValidator<T>`, validated with `ValidateAsync`. One with only synchronous rules completes synchronously, proven by a test.
- A `[Mutable<T>]` view model validates one field without building `T` (synchronously when the field's rules are, otherwise asynchronously), and its whole value with `T`'s rules.
- Rules for one type declared in a library and in the application both run, once each, through the one validator the application registers.
- Requests are validated before their handler over HTTP, gRPC and GraphQL, and each answers its transport's error shape with the failures, their codes and placeholder values; a warning reaches the client on a successful response over each; the OpenAPI document states the same lengths, ranges, patterns and required members it does today.
- Options classes are validated at startup with no reflection.
- An application replaces a built-in rule's message through `IValidationMessageProvider` without changing a rule.
- A native AOT sample publishes with no warnings from validation and rejects an invalid request.
- `mise run build` passes on CI.

## Open questions

None from the interview. Still unreviewed among the assumptions: the merge order (3), partial containing types (5) and the diagnostic ID ranges (9).
