# ProblemDetailsExceptionFilter<T> Methods

- Package: [Rocket.Surgery.LaunchPad.AspNetCore.Mvc](/LaunchPad/pr-preview/pr-3488/api/rocket.surgery.launchpad.aspnetcore.mvc.md)
- Type: [ProblemDetailsExceptionFilter<T>](/LaunchPad/pr-preview/pr-3488/api/rocket.surgery.launchpad.aspnetcore.mvc/problemdetailsexceptionfilter-1.md)
- Kind: `Methods`
- Members: `2`

An exception filter that catches the given problem details exception and uses the given status code to return the result

<a id="onexception"></a>
<a id="onexception-exceptioncontext"></a>

## OnException(ExceptionContext)

- Name: `OnException(ExceptionContext)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3488-merge.Sha.587ab7da562f67908e12cd9139270b0f8290a62b/src/AspNetCore.Mvc/Filters/ProblemDetailsExceptionFilter.cs#L32-L52)

Called after an action has thrown an `Exception`.

```csharp
public abstract class ProblemDetailsExceptionFilter<T>
{
    public void OnException(
        ExceptionContext context)
    {
        // ...
    }
}
```

## Parameters

- `context` (`ExceptionContext`)
  The `Filters.ExceptionContext`.

<a id="onexceptionasync"></a>
<a id="onexceptionasync-exceptioncontext"></a>

## OnExceptionAsync(ExceptionContext)

- Name: `OnExceptionAsync(ExceptionContext)`
- Returns: `Task`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3488-merge.Sha.587ab7da562f67908e12cd9139270b0f8290a62b/src/AspNetCore.Mvc/Filters/ProblemDetailsExceptionFilter.cs#L25-L26)

Called after an action has thrown an `Exception`.

```csharp
public abstract class ProblemDetailsExceptionFilter<T>
{
    public Task OnExceptionAsync(
        ExceptionContext context)
    {
        // ...
    }
}
```

## Parameters

- `context` (`ExceptionContext`)
  The `Filters.ExceptionContext`.

## Returns

`Task` -- A `Tasks.Task` that on completion indicates the filter has executed.
