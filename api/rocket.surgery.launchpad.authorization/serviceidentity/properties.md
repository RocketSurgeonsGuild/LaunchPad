# ServiceIdentity Properties

- Package: [Rocket.Surgery.LaunchPad.Authorization](/LaunchPad/api/rocket.surgery.launchpad.authorization.md)
- Type: [ServiceIdentity](/LaunchPad/api/rocket.surgery.launchpad.authorization/serviceidentity.md)
- Kind: `Properties`
- Members: `3`

Who background work is: a name and the scopes it has. Open a service scope with one, and the requests sent in that scope are the service's.

<a id="claims"></a>

## Claims

- Name: `Claims`
- Modifiers: `get; init`
- Returns: `IReadOnlyList<Claim>`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.825fcb52bee50537c7a0aacb38b069ce43cd4e6c/foundation/src/Authorization/ServiceIdentity.cs)

What else a policy can ask it for. There is nothing by default.

```csharp
public IReadOnlyList<Claim> Claims { get; init; }
```

## Exceptions

- `ArgumentException` -- One of them is a scope claim: the scopes are [ServiceIdentity.Scopes](/LaunchPad/api/rocket.surgery.launchpad.authorization/serviceidentity/properties.md#scopes).

<a id="name"></a>

## Name

- Name: `Name`
- Modifiers: `get`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.825fcb52bee50537c7a0aacb38b069ce43cd4e6c/foundation/src/Authorization/ServiceIdentity.cs#L45)

The name of the service.

```csharp
public string Name { get; }
```

<a id="scopes"></a>

## Scopes

- Name: `Scopes`
- Modifiers: `get`
- Returns: `IReadOnlyList<string>`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.825fcb52bee50537c7a0aacb38b069ce43cd4e6c/foundation/src/Authorization/ServiceIdentity.cs#L50)

The scopes it has. A role among its [ServiceIdentity.Claims](/LaunchPad/api/rocket.surgery.launchpad.authorization/serviceidentity/properties.md#claims) adds none.

```csharp
public IReadOnlyList<string> Scopes { get; }
```
