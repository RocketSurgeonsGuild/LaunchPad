# LaunchPadRequestLoggingOptions Properties

- Package: [Rocket.Surgery.LaunchPad.AspNetCore](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.aspnetcore.md)
- Type: [LaunchPadRequestLoggingOptions](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.aspnetcore/launchpadrequestloggingoptions.md)
- Kind: `Properties`
- Members: `1`

What LaunchPad's request logging ( `UseLaunchPadRequestLogging`) adds to the event of each request.

<a id="includequerystring"></a>

## IncludeQueryString

- Name: `IncludeQueryString`
- Modifiers: `get; set`
- Returns: `bool`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3825-merge.Sha.2eb4aa6ca855bf890d6ced35911f5ed6ac3b9f27/foundation/src/AspNetCore/LaunchPadRequestLoggingOptions.cs)

Whether the event has the whole query string, as its `QueryString` property. The default is `false`.

```csharp
public bool IncludeQueryString { get; set; }
```

## Remarks

A query string can carry what doesn't belong in a log: SignalR's clients, for one, send their access token in it. Turn this on only where no client sends such a value.
