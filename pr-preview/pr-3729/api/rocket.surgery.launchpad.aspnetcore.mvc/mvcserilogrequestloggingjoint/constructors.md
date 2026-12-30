# MvcSerilogRequestLoggingJoint Constructors

- Package: [Rocket.Surgery.LaunchPad.AspNetCore.Mvc](/LaunchPad/pr-preview/pr-3729/api/rocket.surgery.launchpad.aspnetcore.mvc.md)
- Type: [MvcSerilogRequestLoggingJoint](/LaunchPad/pr-preview/pr-3729/api/rocket.surgery.launchpad.aspnetcore.mvc/mvcserilogrequestloggingjoint.md)
- Kind: `Constructors`
- Members: `1`

Adds the MVC and Razor Pages filters that add the action and the page handler to the request's log event, in the diagnostic context `Joints.SerilogRequestLoggingJoint` registers. Implements the `Joints.IServiceJoint`

<a id="constructor"></a>

## MvcSerilogRequestLoggingJoint

- Name: `Constructor`

```csharp
public sealed class MvcSerilogRequestLoggingJoint
{
    public MvcSerilogRequestLoggingJoint()
    {
        // ...
    }
}
```
