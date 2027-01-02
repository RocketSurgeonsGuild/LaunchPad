namespace Rocket.Surgery.LaunchPad.Validation;

/// <summary>
///     Finds the <see cref="ObjectValidator" /> of a type among those registered.
/// </summary>
/// <param name="validators">Every registered <see cref="ObjectValidator" />.</param>
[PublicAPI]
public sealed class ObjectValidators(IEnumerable<ObjectValidator> validators)
{
    private readonly Dictionary<Type, ObjectValidator> _byType = Index(validators);

    /// <summary>
    ///     Finds the validator of a type: its own, or that of the nearest base class that has one.
    /// </summary>
    /// <param name="type">The type of the value to validate.</param>
    /// <returns>The validator, or <see langword="null" /> when neither the type nor a base class has rules.</returns>
    public ObjectValidator? Find(Type type)
    {
        for (var current = type; current is { }; current = current.BaseType)
        {
            if (_byType.TryGetValue(current, out var validator)) return validator;
        }

        return null;
    }

    private static Dictionary<Type, ObjectValidator> Index(IEnumerable<ObjectValidator> validators)
    {
        ArgumentNullException.ThrowIfNull(validators);
        var byType = new Dictionary<Type, ObjectValidator>();
        foreach (var validator in validators)
        {
            byType[validator.Type] = validator;
        }

        return byType;
    }
}
