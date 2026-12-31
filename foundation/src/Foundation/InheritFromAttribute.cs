using System.Diagnostics;

namespace Rocket.Surgery.LaunchPad.Foundation;

/// <summary>
///     Copies the members of another class, record, struct or interface onto this partial class or record, and writes a <c>With</c> method that
///     takes their values from one.
/// </summary>
/// <remarks>
///     <para>
///         A type of the same project is copied as it is written: properties, fields, events and methods, with their comments and initial values.
///         Constructors, operators and nested types are not copied, nor are the properties a positional record declares by its parameters. Of a type from
///         another assembly the public properties and fields that can be set are copied; LPAD0002 names the public members that are not.
///     </para>
///     <para>
///         <c>With</c> sets what the other type has, its base classes included, and this type can set. A record changes a copy of itself. A class makes a
///         new one and keeps its own values, so an abstract class, or one without a constructor that can be called without arguments, has no
///         <c>With</c>.
///     </para>
/// </remarks>
[AttributeUsage(AttributeTargets.Class, Inherited = false, AllowMultiple = true)]
[PublicAPI]
[Conditional("CodeGeneration")]
public sealed class InheritFromAttribute : Attribute
{
    /// <summary>Copies the members of a type.</summary>
    /// <param name="classToCopy">The type to copy from, with its type arguments if it is generic.</param>
#pragma warning disable IDE0290 // Only the generator reads the parameter, and the compiler warns of an unread one of a primary constructor.
    public InheritFromAttribute(Type classToCopy) { }
#pragma warning restore IDE0290

    /// <summary>The names of the members to leave out, of the copy and of <c>With</c>.</summary>
    public string[] Exclude { get; init; } = [];
}

/// <summary>
///     Copies the members of another class, record, struct or interface onto this partial class or record, and writes a <c>With</c> method that
///     takes their values from one.
/// </summary>
/// <remarks>
///     <para>
///         A type of the same project is copied as it is written: properties, fields, events and methods, with their comments and initial values.
///         Constructors, operators and nested types are not copied, nor are the properties a positional record declares by its parameters. Of a type from
///         another assembly the public properties and fields that can be set are copied; LPAD0002 names the public members that are not.
///     </para>
///     <para>
///         <c>With</c> sets what the other type has, its base classes included, and this type can set. A record changes a copy of itself. A class makes a
///         new one and keeps its own values, so an abstract class, or one without a constructor that can be called without arguments, has no
///         <c>With</c>.
///     </para>
/// </remarks>
/// <typeparam name="T">The type to copy from.</typeparam>
[AttributeUsage(AttributeTargets.Class, Inherited = false, AllowMultiple = true)]
[PublicAPI]
[Conditional("CodeGeneration")]
public sealed class InheritFromAttribute<T> : Attribute where T : notnull
{
    /// <summary>Copies the members of <typeparamref name="T" />.</summary>
    public InheritFromAttribute() { }

    /// <summary>The names of the members to leave out, of the copy and of <c>With</c>.</summary>
    public string[] Exclude { get; init; } = [];
}
