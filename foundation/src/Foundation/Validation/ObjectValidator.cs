namespace Rocket.Surgery.LaunchPad.Validation;

/// <summary>
///     Validates a value whose type is known only at run time, with the validator registered for that type: what a form component has when
///     all it is given is the model. The registration the generator writes adds one for every validated type, so finding it takes no
///     reflection.
/// </summary>
[PublicAPI]
public abstract class ObjectValidator
{
    /// <summary>
    ///     The type validated.
    /// </summary>
    public abstract Type Type { get; }

    /// <summary>
    ///     Validates a value.
    /// </summary>
    /// <param name="services">Where the type's validator is found: the services of the scope the value is validated in.</param>
    /// <param name="value">The value, of <see cref="Type" />.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The rules the value did not meet.</returns>
    public abstract ValueTask<ValidationResult> ValidateAsync(IServiceProvider services, object value, CancellationToken cancellationToken = default);

    /// <summary>
    ///     Validates one member of a value, if none of its rules waits.
    /// </summary>
    /// <param name="services">Where the type's validator is found.</param>
    /// <param name="value">The value, of <see cref="Type" />.</param>
    /// <param name="member">The member's name.</param>
    /// <param name="result">The failures of the member's rules, when the method returns <see langword="true" />.</param>
    /// <returns><see langword="false" /> when a rule of the member is asynchronous.</returns>
    public abstract bool TryValidateMember(IServiceProvider services, object value, string member, out ValidationResult result);

    /// <summary>
    ///     Validates one member of a value.
    /// </summary>
    /// <param name="services">Where the type's validator is found.</param>
    /// <param name="value">The value, of <see cref="Type" />.</param>
    /// <param name="member">The member's name.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The failures of the member's rules.</returns>
    public abstract ValueTask<ValidationResult> ValidateMemberAsync(IServiceProvider services, object value, string member, CancellationToken cancellationToken = default);

    /// <summary>
    ///     The fields of a value and of the objects in it.
    /// </summary>
    /// <param name="services">Where the type's validator is found.</param>
    /// <param name="value">The value, of <see cref="Type" />.</param>
    /// <returns>The fields, which find the objects in the value when one is first asked for.</returns>
    public ValidatedFields Fields(IServiceProvider services, object value)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(value);
        return new(this, services, value);
    }

    /// <summary>
    ///     Adds the objects in a value that are validated with it (<see cref="IValidateMembers{T}.FindNested" />).
    /// </summary>
    /// <param name="services">Where the type's validator is found.</param>
    /// <param name="value">The value, of <see cref="Type" />.</param>
    /// <param name="fields">Where to add them.</param>
    protected internal virtual void FindNested(IServiceProvider services, object value, ValidatedFields fields) { }
}

/// <summary>
///     The <see cref="ObjectValidator" /> of a <typeparamref name="T" />: it asks the services for the type's
///     <see cref="IValidator{T}" /> and <see cref="IValidateMembers{T}" />.
/// </summary>
/// <typeparam name="T">The type validated.</typeparam>
[PublicAPI]
public sealed class ObjectValidator<T> : ObjectValidator
{
    /// <inheritdoc />
    public override Type Type => typeof(T);

    /// <inheritdoc />
    public override ValueTask<ValidationResult> ValidateAsync(IServiceProvider services, object value, CancellationToken cancellationToken = default) =>
        Get<IValidator<T>>(services).ValidateAsync((T)value, cancellationToken);

    /// <inheritdoc />
    public override bool TryValidateMember(IServiceProvider services, object value, string member, out ValidationResult result) =>
        Get<IValidateMembers<T>>(services).TryValidateMember((T)value, member, out result);

    /// <inheritdoc />
    public override ValueTask<ValidationResult> ValidateMemberAsync(IServiceProvider services, object value, string member, CancellationToken cancellationToken = default) =>
        Get<IValidateMembers<T>>(services).ValidateMemberAsync((T)value, member, cancellationToken);

    /// <inheritdoc />
    protected internal override void FindNested(IServiceProvider services, object value, ValidatedFields fields) =>
        Get<IValidateMembers<T>>(services).FindNested((T)value, fields);

    private static TService Get<TService>(IServiceProvider services) where TService : class
    {
        ArgumentNullException.ThrowIfNull(services);
        return services.GetService(typeof(TService)) as TService
         ?? throw new InvalidOperationException($"No {typeof(TService)} is registered: call the Add...Validators method of the assembly that declares the rules of {typeof(T)}.");
    }
}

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
        for (var current = type; current is not null; current = current.BaseType)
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
