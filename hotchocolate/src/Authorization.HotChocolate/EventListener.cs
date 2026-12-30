using HotChocolate.Execution;
using HotChocolate.Execution.Instrumentation;

namespace Rocket.Surgery.LaunchPad.Authorization.HotChocolate;

/// <summary>
///     Says whose operation the code of a subscription's event belongs to. Hot Chocolate runs an event outside the request middleware, wherever the
///     client's connection is written, and calls this first in the method that does.
/// </summary>
internal sealed class EventListener : ExecutionDiagnosticEventListener
{
    public override IDisposable OnSubscriptionEvent(RequestContext context, ulong subscriptionId)
    {
        OperationCaller.Of(context)?.Enter();
        return EmptyScope;
    }
}
