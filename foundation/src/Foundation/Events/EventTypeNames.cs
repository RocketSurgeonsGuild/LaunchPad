using System.ComponentModel;

using Rocket.Surgery.LaunchPad.Json;

namespace Rocket.Surgery.LaunchPad.Events;

/// <summary>
///     Names the closed types of a generic event, which LaunchPad's analyzer doesn't know where the event is declared. The code it writes calls it.
/// </summary>
[PublicAPI]
[EditorBrowsable(EditorBrowsableState.Never)]
public static class EventTypeNames
{
    /// <summary>
    ///     The name of an event without a name of its own: <c>ChangedOfRocket</c> for <c>Changed&lt;Rocket&gt;</c>, as an event host lists it.
    /// </summary>
    /// <param name="type">The event's type.</param>
    /// <returns>The name.</returns>
    public static string Of(Type type)
    {
        ArgumentNullException.ThrowIfNull(type);

        if (type.IsArray) return Of(type.GetElementType()!) + "Array";
        var nesting = new List<string>();
        for (var current = type; current is { }; current = current.DeclaringType) nesting.Insert(0, WithoutArity(current.Name));
        // Of a nested type, the arguments of the types around it come first.
        var around = type.DeclaringType?.GetGenericArguments().Length ?? 0;
        return JsonTypeInfoPropertyName.Compose(nesting, type.GetGenericArguments().Skip(around).Select(Of), 0);
    }

    private static string WithoutArity(string name) => name.IndexOf('`', StringComparison.Ordinal) is >= 0 and var arity ? name[..arity] : name;
}
