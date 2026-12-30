using Keryx;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using ProtoBuf.Grpc;
using ProtoBuf.Grpc.Configuration;

using Rocket.Surgery.LaunchPad.Api;
using Rocket.Surgery.LaunchPad.Authorization.AspNetCore;

namespace Authorization.AspNetCore.Tests;

// What LaunchPad generates. EndpointRefusalTests takes the rules off these endpoints: the mediator then refuses, and the response's case is
// answered. An endpoint has to refuse with the same answer.
[Operation<LaunchRocket.Request>(Route = "launch", Verb = "POST")]
[Operation<WhoAmI.Request>(Route = "who", Verb = "GET")]
[Operation<SendsFromItsOwnScope.Request>(Route = "own-scope", Verb = "GET")]
public static partial class CasesEndpoints;

[Operation<LaunchRocket.Request>(Route = "launch", Verb = "POST", Name = "LaunchRocketAction")]
[OperationHost(Group = "cases-controller")]
public partial class CasesController;

[Operation<LaunchRocket.Request>]
public partial class CasesService;

/// <summary>One action with the rules of a request, beside one without.</summary>
[ApiController]
[Route("guarded-controller")]
public sealed class GuardedController(ISender sender) : ControllerBase
{
    [HttpPost("launch")]
    [RequireAccessOf<LaunchRocket.Request>]
    public async Task<string> Launch(CancellationToken cancellationToken) => ( await sender.Send(new LaunchRocket.Request(), cancellationToken) ).Text();

    [HttpPost("abort")]
    [RequireAccessOf<AbortLaunch.Request>]
    public async Task<string> Abort(CancellationToken cancellationToken) => ( await sender.Send(new AbortLaunch.Request(), cancellationToken) ).Text();

    [HttpGet("beside")]
    public string Beside() => "open";
}

[Service]
public interface IGuardedService
{
    ValueTask<Launch> Launch(LaunchRocket.Request request, CallContext context = default);
    ValueTask<Launch> Abort(AbortLaunch.Request request, CallContext context = default);
    ValueTask<Launch> Beside(Ping.Request request, CallContext context = default);
}

/// <summary>One method with the rules of a request, beside one without.</summary>
public sealed class GuardedService(ISender sender) : IGuardedService
{
    [RequireAccessOf<LaunchRocket.Request>]
    public async ValueTask<Launch> Launch(LaunchRocket.Request request, CallContext context = default) => new(( await sender.Send(request, context.CancellationToken) ).Text());

    [RequireAccessOf<AbortLaunch.Request>]
    public async ValueTask<Launch> Abort(AbortLaunch.Request request, CallContext context = default) => new(( await sender.Send(request, context.CancellationToken) ).Text());

    public ValueTask<Launch> Beside(Ping.Request request, CallContext context = default) => new(new Launch("open"));
}

/// <summary>An action with the rules of a request in a controller that lets anyone in.</summary>
[ApiController]
[AllowAnonymous]
[Route("open-controller")]
public sealed class OpenController : ControllerBase
{
    [HttpPost("launch")]
    [RequireAccessOf<LaunchRocket.Request>]
    public string Launch() => "launched";
}

/// <summary>An action that says both.</summary>
[ApiController]
[Route("open-action")]
public sealed class OpenActionController : ControllerBase
{
    [HttpPost("launch")]
    [AllowAnonymous]
    [RequireAccessOf<LaunchRocket.Request>]
    public string Launch() => "launched";
}

[Service]
public interface IOpenService
{
    ValueTask<Launch> Launch(LaunchRocket.Request request, CallContext context = default);
}

/// <summary>A method that says both.</summary>
public sealed class OpenService : IOpenService
{
    [AllowAnonymous]
    [RequireAccessOf<LaunchRocket.Request>]
    public ValueTask<Launch> Launch(LaunchRocket.Request request, CallContext context = default) => new(new Launch("anyone"));
}

/// <summary>A service that lets anyone in, with a method that doesn't.</summary>
[AllowAnonymous]
public sealed class OpenServiceClass : IOpenService
{
    [RequireAccessOf<LaunchRocket.Request>]
    public ValueTask<Launch> Launch(LaunchRocket.Request request, CallContext context = default) => new(new Launch("anyone"));
}
