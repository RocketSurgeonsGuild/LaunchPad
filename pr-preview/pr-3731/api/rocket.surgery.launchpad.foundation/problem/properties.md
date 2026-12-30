# Problem Properties

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3731/api/rocket.surgery.launchpad.foundation.md)
- Type: [Problem](/LaunchPad/pr-preview/pr-3731/api/rocket.surgery.launchpad.foundation/problem.md)
- Kind: `Properties`
- Members: `5`

The base of LaunchPad's standard error cases: what a handler returns, as a case of its result union, instead of throwing. Each transport turns a case into its own error shape (HTTP ProblemDetails, a gRPC status, a GraphQL error) from [IProblemDetailsData](/LaunchPad/pr-preview/pr-3731/api/rocket.surgery.launchpad.foundation/iproblemdetailsdata.md).

<a id="detail"></a>

## Detail

- Name: `Detail`
- Modifiers: `nullable` `get; init`
- Returns: `string?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3731-merge.Sha.f4e782c4b4a1ab20aa69ee31d54109701bad61f9/foundation/src/Foundation/Problems.cs)

A human-readable explanation specific to this occurrence of the problem.

```csharp
public string? Detail { get; init; }
```

<a id="instance"></a>

## Instance

- Name: `Instance`
- Modifiers: `nullable` `get; init`
- Returns: `string?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3731-merge.Sha.f4e782c4b4a1ab20aa69ee31d54109701bad61f9/foundation/src/Foundation/Problems.cs)

The instance for the request

```csharp
public string? Instance { get; init; }
```

<a id="link"></a>

## Link

- Name: `Link`
- Modifiers: `nullable` `get; init`
- Returns: `string?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3731-merge.Sha.f4e782c4b4a1ab20aa69ee31d54109701bad61f9/foundation/src/Foundation/Problems.cs)

Request Type

```csharp
public string? Link { get; init; }
```

<a id="properties"></a>

## Properties

- Name: `Properties`
- Modifiers: `get; init`
- Returns: `IDictionary<string, object?>`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3731-merge.Sha.f4e782c4b4a1ab20aa69ee31d54109701bad61f9/foundation/src/Foundation/Problems.cs)

Additional properties

```csharp
public IDictionary<string, object?> Properties { get; init; }
```

<a id="title"></a>

## Title

- Name: `Title`
- Modifiers: `nullable` `get; init`
- Returns: `string?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3731-merge.Sha.f4e782c4b4a1ab20aa69ee31d54109701bad61f9/foundation/src/Foundation/Problems.cs)

Request title

```csharp
public string? Title { get; init; }
```
