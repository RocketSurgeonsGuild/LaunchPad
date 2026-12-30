using Microsoft.AspNetCore.Authorization;

namespace Rocket.Surgery.LaunchPad.Authorization;

/// <summary>
///     What a request says about who may send it, read from the attributes of its type, its base classes and the classes around it.
/// </summary>
/// <param name="Rules">The rules, all of which must pass.</param>
/// <param name="IsOpen">Whether the request itself says <see cref="AllowAnonymousRequestAttribute" />.</param>
/// <param name="Foreign">An authorization attribute that isn't LaunchPad's. Nothing here would ask it, so the request is refused.</param>
/// <param name="Misplaced">An authorization attribute of a class around the request. It looks like a rule of the request and isn't one, so the request is refused.</param>
internal sealed record AccessRules(IReadOnlyList<AccessRuleAttribute> Rules, bool IsOpen, string? Foreign, string? Misplaced)
{
    /// <summary>
    ///     The rules of a request, read once for each type.
    /// </summary>
    public static AccessRules Of<TRequest>() => Cache<TRequest>.Rules;

    /// <summary>
    ///     Reads the rules of a request. It throws where an attribute does, such as for a blank scope.
    /// </summary>
    public static AccessRules Read(Type request)
    {
        var rules = new List<AccessRuleAttribute>();
        var open = false;
        string? foreign = null;
        // Each class on its own, and not with "inherit": an attribute of the application's own may say that it isn't inherited.
        for (var type = request; type is not null; type = type.BaseType)
        {
            foreach (var attribute in type.GetCustomAttributes(false))
            {
                switch (attribute)
                {
                    case AccessRuleAttribute rule:
                        rules.Add(rule);
                        break;
                    case AllowAnonymousRequestAttribute:
                        open |= type == request;
                        break;
                    case IAuthorizeData or IAuthorizationRequirementData or IAllowAnonymous:
                        foreign ??= attribute.GetType().Name;
                        break;
                    default:
                        break;
                }
            }
        }

        string? misplaced = null;
        for (var around = request.DeclaringType; around is not null; around = around.DeclaringType)
        {
            misplaced ??= around.GetCustomAttributes(false)
                                .FirstOrDefault(it => it is AccessRuleAttribute or AllowAnonymousRequestAttribute or IAuthorizeData or IAuthorizationRequirementData or IAllowAnonymous)
                               ?.GetType()
                                .Name;
        }

        return new(rules, open, foreign, misplaced);
    }

    private static class Cache<TRequest>
    {
        // Not a static initializer: what an attribute's constructor throws would come once, and a TypeInitializationException ever after.
        public static AccessRules Rules => field ??= Read(typeof(TRequest));
    }
}
