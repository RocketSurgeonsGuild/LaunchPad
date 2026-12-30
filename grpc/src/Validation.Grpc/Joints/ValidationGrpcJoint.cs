using Grpc.AspNetCore.Server;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

using Rocket.Surgery.LaunchPad.Grpc.Validation;
using Rocket.Surgery.LaunchPad.Validation;

namespace Rocket.Surgery.LaunchPad.Grpc.Joints;

/// <summary>
///     Turns a <see cref="ValidationFailedException" /> into an <see cref="global::Grpc.Core.StatusCode.InvalidArgument" /> status with the
///     failures in a trailer, and sends the warnings of a call that succeeded in a trailer too.
///     Implements the <see cref="IServiceJoint" />
/// </summary>
/// <remarks>
///     Runs after the <see cref="GrpcJoint" />, so its interceptor is added after, and so runs inside, the exception interceptors that joint adds:
///     the failure is already an <see cref="global::Grpc.Core.RpcException" /> when they see it.
/// </remarks>
/// <seealso cref="IServiceJoint" />
/// <seealso cref="GrpcJoint" />
[PublicAPI]
[DovetailExport]
[AfterJoint<GrpcJoint>]
[DovetailCategory(DovetailCategory.Application)]
public sealed class ValidationGrpcJoint : IServiceJoint
{
    /// <inheritdoc />
    public void Register(IDovetailContext context, IServiceCollection services)
    {
        services.TryAddScoped(static _ => ValidationNotices.Current ?? new ValidationNotices());
        services.Configure<GrpcServiceOptions>(options => options.Interceptors.Add<ValidationInterceptor>());
    }
}
