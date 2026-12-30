using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

// Stand-ins for Microsoft.Identity.Web's [RequiredScope], by its names, as the generators know it by the interface it implements. They work as
// its own do: the attribute is metadata of the endpoint, and a requirement added to the default policy reads it. So a scope is checked only
// where the default policy is.
namespace Microsoft.Identity.Web
{
    internal interface IAuthRequiredScopeMetadata
    {
        IEnumerable<string>? AcceptedScope { get; }
    }

    internal static class RequiredScopeExtensions
    {
        public static IServiceCollection AddRequiredScopeAuthorization(this IServiceCollection services) =>
            services.AddSingleton<IAuthorizationHandler, ScopeAuthorizationHandler>()
                    .PostConfigure<AuthorizationOptions>(
                         options => options.DefaultPolicy = new AuthorizationPolicyBuilder(options.DefaultPolicy).AddRequirements(new ScopeAuthorizationRequirement()).Build()
                     );
    }

    internal sealed class ScopeAuthorizationRequirement : IAuthorizationRequirement;

    internal sealed class ScopeAuthorizationHandler : AuthorizationHandler<ScopeAuthorizationRequirement>
    {
        protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, ScopeAuthorizationRequirement requirement)
        {
            var scopes = ( context.Resource as HttpContext )?.GetEndpoint()?.Metadata.GetMetadata<IAuthRequiredScopeMetadata>()?.AcceptedScope;
            if (scopes is null || context.User.FindAll("scp").Any(claim => scopes.Contains(claim.Value))) context.Succeed(requirement);
            return Task.CompletedTask;
        }
    }
}

namespace Microsoft.Identity.Web.Resource
{
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
    internal sealed class RequiredScopeAttribute(params string[] acceptedScopes) : Attribute, IAuthRequiredScopeMetadata
    {
        public IEnumerable<string>? AcceptedScope { get; } = acceptedScopes;
    }
}
