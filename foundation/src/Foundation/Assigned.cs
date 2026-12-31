namespace Rocket.Surgery.LaunchPad.Foundation;
#pragma warning disable CA2225

/// <summary>
///     The Assigned type is used to differentiate between not set and set input values.
/// </summary>
/// <remarks>
///     <see langword="null" /> is the same as one that has nothing assigned: they are equal, from both sides. It is not equal to one that was
///     assigned <see langword="null" />, which has a value.
/// </remarks>
[PublicAPI]
public sealed class Assigned<T> : IEquatable<Assigned<T>>
{
    /// <summary>
    ///     Operator call through to Equals
    /// </summary>
    /// <param name="left">The left parameter</param>
    /// <param name="right">The right parameter</param>
    /// <returns>
    ///     <c>true</c> if both <see cref="Assigned{T}" /> values are equal.
    /// </returns>
    public static bool operator ==(Assigned<T>? left, Assigned<T>? right) => left is null ? right is not { HasValue: true } : left.Equals(right);

    /// <summary>
    ///     Operator call through to Equals
    /// </summary>
    /// <param name="left">The left parameter</param>
    /// <param name="right">The right parameter</param>
    /// <returns>
    ///     <c>true</c> if both <see cref="Assigned{T}" /> values are not equal.
    /// </returns>
    public static bool operator !=(Assigned<T>? left, Assigned<T>? right) => !( left == right );

    /// <summary>
    ///     Implicitly creates a new <see cref="Assigned{T}" /> from
    ///     the given value.
    /// </summary>
    /// <param name="value">The value.</param>
    public static implicit operator Assigned<T>(T value) => new(value);

    /// <summary>
    ///     Implicitly gets the Assigned value, which is the default of <typeparamref name="T" /> for <see langword="null" />.
    /// </summary>
    public static implicit operator T?(Assigned<T>? assigned) => assigned is null ? default : assigned.Value;

    /// <summary>
    ///     Creates an empty Assigned that provides a default value.
    /// </summary>
    /// <param name="defaultValue">The default value.</param>
    [SuppressMessage("Design", "CA1000:Do not declare static members on generic types", Justification = "Assigned<T>.Empty() reads as what it is")]
    public static Assigned<T> Empty(T? defaultValue = default) => new(defaultValue, false);

    /// <summary>
    ///     Initializes a new instance of the <see cref="Assigned{T}" /> struct.
    /// </summary>
    /// <param name="value">The actual value.</param>
    public Assigned(T? value)
    {
        Value = value;
        HasValue = true;
    }

    private Assigned(T? value, bool hasValue)
    {
        Value = value;
        HasValue = hasValue;
    }

    /// <summary>
    ///     The name value.
    /// </summary>
    [MaybeNull]
    public T? Value { get; }

    /// <summary>
    ///    <c>true</c> if the Assigned was explicitly set.
    /// </summary>
    public bool HasValue { get; }

    /// <summary>
    ///     Provides the name string.
    /// </summary>
    /// <returns>The name string value</returns>
    public override string ToString() => HasValue ? Value?.ToString() ?? "null" : "unspecified";

    /// <summary>
    ///     Compares this <see cref="Assigned{T}" /> value to another value.
    /// </summary>
    /// <param name="obj">
    ///     The second <see cref="Assigned{T}" /> for comparison.
    /// </param>
    /// <returns>
    ///     <c>true</c> if both <see cref="Assigned{T}" /> values are equal.
    /// </returns>
    public override bool Equals(object? obj) => obj is null ? !HasValue : obj is Assigned<T> n && Equals(n);

    /// <summary>
    ///     Serves as a hash function for a <see cref="Assigned{T}" /> object.
    /// </summary>
    /// <returns>
    ///     A hash code for this instance that is suitable for use in hashing
    ///     algorithms and data structures such as a hash table.
    /// </returns>
    public override int GetHashCode() => HasValue ? Value?.GetHashCode() ?? 0 : 0;

    /// <summary>
    ///     Compares this <see cref="Assigned{T}" /> value to another value.
    /// </summary>
    /// <param name="other">
    ///     The second <see cref="Assigned{T}" /> for comparison.
    /// </param>
    /// <returns>
    ///     <c>true</c> if both <see cref="Assigned{T}" /> values are equal.
    /// </returns>
    public bool Equals(Assigned<T>? other) =>
        // nothing assigned is equal to null, and to another that has nothing assigned, whatever its default is
        other is null ? !HasValue : HasValue == other.HasValue && ( !HasValue || Equals(Value, other.Value) );
}
