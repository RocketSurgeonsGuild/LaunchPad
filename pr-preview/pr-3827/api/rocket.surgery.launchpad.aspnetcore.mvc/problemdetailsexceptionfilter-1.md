# ProblemDetailsExceptionFilter<T>

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.AspNetCore.Mvc](/LaunchPad/pr-preview/pr-3827/api/rocket.surgery.launchpad.aspnetcore.mvc.md)
- Version: `2.0.1-pr.1896`
- Namespace: `Rocket.Surgery.LaunchPad.AspNetCore.Mvc.Filters`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3827-merge.Sha.bbafaa33c538f5165f8c13911dad0ec6d2c6a4fa/foundation/src/AspNetCore.Mvc/Filters/ProblemDetailsExceptionFilter.cs)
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

- [OnException(ExceptionContext)](/LaunchPad/pr-preview/pr-3827/api/rocket.surgery.launchpad.aspnetcore.mvc/problemdetailsexceptionfilter-1/methods.md#onexception-exceptioncontext) -- Called after an action has thrown an `Exception`.
- [OnExceptionAsync(ExceptionContext)](/LaunchPad/pr-preview/pr-3827/api/rocket.surgery.launchpad.aspnetcore.mvc/problemdetailsexceptionfilter-1/methods.md#onexceptionasync-exceptioncontext) : `Task` -- Called after an action has thrown an `Exception`.
