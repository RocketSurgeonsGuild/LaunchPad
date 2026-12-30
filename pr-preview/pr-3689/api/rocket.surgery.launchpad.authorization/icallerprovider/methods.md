# ICallerProvider Methods

- Package: [Rocket.Surgery.LaunchPad.Authorization](/LaunchPad/pr-preview/pr-3689/api/rocket.surgery.launchpad.authorization.md)
- Type: [ICallerProvider](/LaunchPad/pr-preview/pr-3689/api/rocket.surgery.launchpad.authorization/icallerprovider.md)
- Kind: `Methods`
- Members: `1`

Says who the caller of its service scope is. LaunchPad asks it for every request that is sent in the scope, open ones too, and remembers nothing, so a caller that changes within the scope is seen.

<a id="getcallerasync"></a>
<a id="getcallerasync-cancellationtoken"></a>

## GetCallerAsync(CancellationToken)

- Name: `GetCallerAsync(CancellationToken)`
- Modifiers: `abstract`
- Returns: `ValueTask<ClaimsPrincipal?>`

Who the caller is now.

```csharp
public interface ICallerProvider
{
    public abstract ValueTask<ClaimsPrincipal?> GetCallerAsync(
        CancellationToken cancellationToken)
    {
        // ...
    }
}
```

## Parameters

- `cancellationToken` (`CancellationToken`)
  Cancels the question.

## Returns

`ValueTask<ClaimsPrincipal?>` -- The caller, or null when there is none. One without an authenticated identity counts as none.
