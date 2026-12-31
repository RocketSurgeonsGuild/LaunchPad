namespace Repository.Tests.Names;

/// <summary>
///     What a name is used as. One text can be several: <c>Rocket.Surgery.LaunchPad.Events.AzureServiceBus</c> is a package, its assembly and a namespace.
/// </summary>
internal enum NameUse
{
    /// <summary>In a text or a list that doesn't say what it is: it has to be one of the others.</summary>
    Unknown,

    /// <summary>The ID of a package, which MSBuild adds or compares a reference with, or a message tells the reader to add.</summary>
    Package,

    /// <summary>The name of an assembly, compared with a reference of a compilation.</summary>
    Assembly,

    /// <summary>A namespace, compared with that of a symbol.</summary>
    Namespace,

    /// <summary>The metadata name of a type.</summary>
    Type,

    /// <summary>The name of a type without its namespace, which the code beside it doesn't have to say.</summary>
    ShortType,

    /// <summary>An <c>AppContext</c> switch.</summary>
    Switch,

    /// <summary>The name of a file MSBuild imports or looks for.</summary>
    File,
}

/// <summary>
///     A LaunchPad name something looks up, and where.
/// </summary>
/// <param name="Name">The name: <c>Rocket.Surgery.LaunchPad.Foundation.CursorPage`1</c>.</param>
/// <param name="Use">What it is used as.</param>
/// <param name="File">The file, relative to the root of the repository.</param>
/// <param name="Line">The line, from 1.</param>
/// <param name="Where">The code or the setting it is written in, for the message.</param>
internal sealed record NameLookup(string Name, NameUse Use, string File, int Line, string Where)
{
    /// <summary>
    ///     Whether it is written in a message or in generated code, where what it is used as doesn't matter as long as it is there.
    /// </summary>
    public bool IsText { get; init; }

    /// <summary>
    ///     The package, assembly or namespace the type has to be in, where the code says so beside the type's name.
    /// </summary>
    public string? In { get; init; }

    /// <summary>
    ///     What <see cref="In" /> is.
    /// </summary>
    public NameUse InUse { get; init; }
}
