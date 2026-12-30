# ProblemDetailsExceptionFilter<T>

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.AspNetCore.Mvc](/LaunchPad/pr-preview/pr-3615/api/rocket.surgery.launchpad.aspnetcore.mvc.md)
- Version: `2.0.1-pr.1489`
- Namespace: `Rocket.Surgery.LaunchPad.AspNetCore.Mvc.Filters`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3615-merge.Sha.d1d8f79b1862bf92b243ecbd7eeb8723ee36b1a4/src/AspNetCore.Mvc/Filters/ProblemDetailsExceptionFilter.cs)
- Implements: `IAsyncExceptionFilter`, `IExceptionFilter`, `IFilterMetadata`

An exception filter that catches the given problem details exception and uses the given status code to return the result

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.AspNetCore.Mvc.Filters;

public abstract class ProblemDetailsExceptionFilter<T>
    : Microsoft.AspNetCore.Mvc.Filters.IAsyncExceptionFilter,
      Microsoft.AspNetCore.Mvc.Filters.IExceptionFilter,
      Microsoft.AspNetCore.Mvc.Filters.IFilterMetadata
    where T : Exception, IProblemDetailsData
{
    // ...
}
```

## Remarks

Create the problem details filter

## Methods

- [OnException(ExceptionContext)](/LaunchPad/pr-preview/pr-3615/api/rocket.surgery.launchpad.aspnetcore.mvc/problemdetailsexceptionfilter-1/methods.md#onexception-exceptioncontext) -- Called after an action has thrown an `Exception`.
- [OnExceptionAsync(ExceptionContext)](/LaunchPad/pr-preview/pr-3615/api/rocket.surgery.launchpad.aspnetcore.mvc/problemdetailsexceptionfilter-1/methods.md#onexceptionasync-exceptioncontext) : `Task` -- Called after an action has thrown an `Exception`.
