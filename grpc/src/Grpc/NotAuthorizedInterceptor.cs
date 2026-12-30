using Grpc.Core;

using Microsoft.AspNetCore.Http.Json;
using Microsoft.Extensions.Options;

using Rocket.Surgery.LaunchPad.Foundation;

namespace Rocket.Surgery.LaunchPad.Grpc;

/// <summary>Answers a caller who may not do this, with the status and the <c>case</c> trailer of the <see cref="Forbidden" /> case of a union response.</summary>
internal class NotAuthorizedInterceptor(IOptions<JsonOptions> options) : ProblemDetailsInterceptor<NotAuthorizedException>(StatusCode.PermissionDenied, options.Value.SerializerOptions)
{
    /// <inheritdoc />
    protected override Metadata CustomizeMetadata(Metadata metadata)
    {
        if (metadata.Get("case") is null) metadata.Add("case", nameof(Forbidden));
        return metadata;
    }
}
