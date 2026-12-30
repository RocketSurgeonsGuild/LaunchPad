using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;

using Rocket.Surgery.LaunchPad.Foundation;

namespace Rocket.Surgery.LaunchPad.AspNetCore.Mvc.Filters;

/// <summary>
///     Answers an action that throws because the caller may not do this, as the <see cref="Forbidden" /> case of a union response is answered.
/// </summary>
internal class NotAuthorizedExceptionFilter
    (ProblemDetailsFactory problemDetailsFactory) : ProblemDetailsExceptionFilter<NotAuthorizedException>(StatusCodes.Status403Forbidden, problemDetailsFactory)
{
    /// <inheritdoc />
    protected override ProblemDetails CustomizeProblemDetails(ProblemDetails problemDetails)
    {
        problemDetails.Extensions.TryAdd("case", nameof(Forbidden));
        return problemDetails;
    }
}
