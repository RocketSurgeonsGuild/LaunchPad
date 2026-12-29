using Grpc.Core;

using Microsoft.AspNetCore.Http.Json;
using Microsoft.Extensions.Options;

using Rocket.Surgery.LaunchPad.Foundation;

namespace Rocket.Surgery.LaunchPad.Grpc;

/// <summary>Answers a caller who isn't signed in, with the status and the <c>case</c> trailer of the <see cref="Unauthorized" /> case of a union response.</summary>
internal class NotAuthenticatedInterceptor(IOptions<JsonOptions> options) : ProblemDetailsInterceptor<NotAuthenticatedException>(StatusCode.Unauthenticated, options.Value.SerializerOptions)
{
    /// <inheritdoc />
    protected override Metadata CustomizeMetadata(Metadata metadata)
    {
        if (metadata.Get("case") is null) metadata.Add("case", nameof(Unauthorized));
        return metadata;
    }
}
