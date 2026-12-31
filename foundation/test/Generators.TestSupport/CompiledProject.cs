using System.Reflection;
using System.Runtime.Loader;

using Microsoft.CodeAnalysis;

namespace Generators.TestSupport;

/// <summary>
///     A compilation of a test as an assembly: for another compilation to reference, or to run.
/// </summary>
public static class CompiledProject
{
    /// <summary>
    ///     Compiles it.
    /// </summary>
    /// <param name="compilation">The compilation.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The assembly.</returns>
    /// <exception cref="InvalidOperationException">It doesn't compile.</exception>
    public static byte[] ToImage(this Compilation compilation, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(compilation);
        using var stream = new MemoryStream();
        var result = compilation.Emit(stream, cancellationToken: cancellationToken);
        return result.Success
            ? stream.ToArray()
            : throw new InvalidOperationException(
                $"{compilation.AssemblyName} does not compile:\n{string.Join('\n', result.Diagnostics.Where(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error))}"
            );
    }

    /// <summary>
    ///     Compiles it for another compilation to reference, which then reads its metadata as it does that of a referenced project.
    /// </summary>
    /// <param name="compilation">The compilation.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The reference.</returns>
    /// <exception cref="InvalidOperationException">It doesn't compile.</exception>
    public static MetadataReference ToAssemblyReference(this Compilation compilation, CancellationToken cancellationToken = default) =>
        MetadataReference.CreateFromImage(compilation.ToImage(cancellationToken));
}

/// <summary>
///     Where a test loads what it compiled. The assemblies are unloaded with it.
/// </summary>
public sealed class CompiledAssemblies() : AssemblyLoadContext(isCollectible: true), IDisposable
{
    /// <summary>
    ///     Compiles and loads a compilation.
    /// </summary>
    /// <param name="compilation">The compilation.</param>
    /// <returns>The assembly.</returns>
    /// <exception cref="InvalidOperationException">It doesn't compile.</exception>
    public Assembly Load(Compilation compilation)
    {
        using var image = new MemoryStream(compilation.ToImage());
        return LoadFromStream(image);
    }

    /// <inheritdoc />
    public void Dispose() => Unload();

    /// <inheritdoc />
    protected override Assembly? Load(AssemblyName assemblyName) => null;
}
