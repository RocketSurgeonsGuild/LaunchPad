using Joinery.Dovetail;

namespace Rocket.Surgery.LaunchPad.Testing;

/// <summary>
///     The context a test registers one joint against: it has no other joints.
/// </summary>
internal static class JointContext
{
    /// <summary>
    ///     Creates a context.
    /// </summary>
    /// <param name="configure">What an application has added to it before the joint runs.</param>
    /// <returns>The context.</returns>
    public static async Task<IDovetailContext> Create(Action<IDovetailContext>? configure = null)
    {
        var context = await DovetailContext.FromAsync(DovetailContextBuilder.Create([], new Dictionary<object, object>(), []));
        configure?.Invoke(context);
        return context;
    }
}
