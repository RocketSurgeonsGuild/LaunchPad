using System.ComponentModel;

using Keryx;

namespace Rocket.Surgery.LaunchPad.Authorization;

/// <summary>
///     The requests the package sends itself when the host starts, to see that <see cref="AuthorizationCheck" /> is in the application's
///     pipelines. Only the check answers them; a handler that runs says so. Keryx composes requests with a response, without one and streams
///     separately, so there is one of each.
/// </summary>
/// <remarks>
///     All are structs, and what they answer is <c>int?</c>: a constraint someone adds to the check later, such as <c>where TResponse :
///     notnull</c>, takes it out of their pipelines, and the application doesn't start.
/// </remarks>
[PublicAPI]
[EditorBrowsable(EditorBrowsableState.Never)]
public static partial class AuthorizationProbes
{
    /// <summary>A request with a response.</summary>
    public static partial class WithResponse
    {
        /// <summary>The request.</summary>
        [AllowAnonymousRequest]
        public readonly struct Request : IRequest<int?>, IAuthorizationProbe
        {
            internal Request(ProbeResult result) => Result = result;
            internal ProbeResult? Result { get; }
            ProbeResult? IAuthorizationProbe.Result => Result;
        }

        private static int? Handle(Request request)
        {
            request.Result?.Handled();
            return 1;
        }
    }

    /// <summary>A request with no response.</summary>
    public static partial class WithoutResponse
    {
        /// <summary>The request.</summary>
        [AllowAnonymousRequest]
        public readonly struct Request : IRequest, IAuthorizationProbe
        {
            internal Request(ProbeResult result) => Result = result;
            internal ProbeResult? Result { get; }
            ProbeResult? IAuthorizationProbe.Result => Result;
        }

        private static void Handle(Request request) => request.Result?.Handled();
    }

    /// <summary>A stream request.</summary>
    public static partial class Streamed
    {
        /// <summary>The request.</summary>
        [AllowAnonymousRequest]
        public readonly struct Request : IStreamRequest<int?>, IAuthorizationProbe
        {
            internal Request(ProbeResult result) => Result = result;
            internal ProbeResult? Result { get; }
            ProbeResult? IAuthorizationProbe.Result => Result;
        }

        private static async IAsyncEnumerable<int?> Handle(Request request)
        {
            request.Result?.Handled();
            await Task.CompletedTask.ConfigureAwait(false);
            yield return 1;
        }
    }
}

/// <summary>
///     What a probe came back with.
/// </summary>
internal sealed class ProbeResult
{
    private volatile bool _checked;
    private volatile bool _handled;

    public bool OnlyChecked => _checked && !_handled;

    public void Checked() => _checked = true;
    public void Handled() => _handled = true;
}

/// <summary>
///     Marks a request of the self test. It is internal, and the check never runs the handler of one, so it opens nothing.
/// </summary>
internal interface IAuthorizationProbe
{
    ProbeResult? Result { get; }
}
