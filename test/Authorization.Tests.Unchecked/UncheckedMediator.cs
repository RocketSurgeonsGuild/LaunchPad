using Keryx;

using Microsoft.Extensions.DependencyInjection;

using Rocket.Surgery.LaunchPad.Authorization;

[assembly: ExcludeBehavior(typeof(AuthorizationCheck))]

namespace Authorization.Tests.Unchecked;

/// <summary>The mediator Keryx writes for this project, whose pipelines don't have the check.</summary>
public static class UncheckedMediator
{
    public static IServiceCollection AddUncheckedMediator(this IServiceCollection services) => services.AddKeryx();
}
