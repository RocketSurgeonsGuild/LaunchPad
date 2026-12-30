using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;

using Rocket.Surgery.LaunchPad.Foundation;

namespace Rocket.Surgery.LaunchPad.AspNetCore.Mvc.Filters;

/// <summary>
///     Answers an action that throws because the caller isn't signed in, as the <see cref="Unauthorized" /> case of a union response is answered.
/// </summary>
internal class NotAuthenticatedExceptionFilter
    (ProblemDetailsFactory problemDetailsFactory) : ProblemDetailsExceptionFilter<NotAuthenticatedException>(StatusCodes.Status401Unauthorized, problemDetailsFactory)
{
    /// <inheritdoc />
    protected override ProblemDetails CustomizeProblemDetails(ProblemDetails problemDetails)
    {
        problemDetails.Extensions.TryAdd("case", nameof(Unauthorized));
        return problemDetails;
    }
}
