# LaunchPadRequestLoggingOptions Properties

- Package: [Rocket.Surgery.LaunchPad.AspNetCore](/LaunchPad/api/rocket.surgery.launchpad.aspnetcore.md)
- Type: [LaunchPadRequestLoggingOptions](/LaunchPad/api/rocket.surgery.launchpad.aspnetcore/launchpadrequestloggingoptions.md)
- Kind: `Properties`
- Members: `1`

What LaunchPad's request logging ( `UseLaunchPadRequestLogging`) adds to the event of each request.

<a id="includequerystring"></a>

## IncludeQueryString

- Name: `IncludeQueryString`
- Modifiers: `get; set`
- Returns: `bool`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.463e46d07500b9bdbdd83d7e5487d387306b94fe/foundation/src/AspNetCore/LaunchPadRequestLoggingOptions.cs)

Whether the event has the whole query string, as its `QueryString` property. The default is `false`.

```csharp
public bool IncludeQueryString { get; set; }
```

## Remarks

A query string can carry what doesn't belong in a log: SignalR's clients, for one, send their access token in it. Turn this on only where no client sends such a value.
