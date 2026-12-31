# LaunchPadRequestLoggingOptions Properties

- Package: [Rocket.Surgery.LaunchPad.AspNetCore](/LaunchPad/pr-preview/pr-3840/api/rocket.surgery.launchpad.aspnetcore.md)
- Type: [LaunchPadRequestLoggingOptions](/LaunchPad/pr-preview/pr-3840/api/rocket.surgery.launchpad.aspnetcore/launchpadrequestloggingoptions.md)
- Kind: `Properties`
- Members: `1`

What LaunchPad's request logging ( `UseLaunchPadRequestLogging`) adds to the event of each request.

<a id="includequerystring"></a>

## IncludeQueryString

- Name: `IncludeQueryString`
- Modifiers: `get; set`
- Returns: `bool`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3840-merge.Sha.eb774a7df4a0f4a8f41b50ef65c7b0333d7f1a99/foundation/src/AspNetCore/LaunchPadRequestLoggingOptions.cs)

Whether the event has the whole query string, as its `QueryString` property. The default is `false`.

```csharp
public bool IncludeQueryString { get; set; }
```

## Remarks

A query string can carry what doesn't belong in a log: SignalR's clients, for one, send their access token in it. Turn this on only where no client sends such a value.
