using Microsoft.CodeAnalysis;

namespace Rocket.Surgery.LaunchPad.Generation;

/// <summary>The types an assembly declares.</summary>
internal static class AssemblyTypes
{
    /// <summary>Every type of an assembly, a nested one after the type around it.</summary>
    public static IEnumerable<INamedTypeSymbol> Of(IAssemblySymbol assembly, CancellationToken cancellationToken) => In(assembly.GlobalNamespace, cancellationToken);

    /// <summary>Every type in a namespace or a type, a nested one after the type around it.</summary>
    public static IEnumerable<INamedTypeSymbol> In(INamespaceOrTypeSymbol container, CancellationToken cancellationToken)
    {
        // Without recursion, as each level of nested iterators would hand on every type again.
        var containers = new Stack<INamespaceOrTypeSymbol>();
        containers.Push(container);
        while (containers.Count > 0)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var current = containers.Pop();
            if (current is INamedTypeSymbol type && !ReferenceEquals(current, container)) yield return type;

            var members = current is INamespaceSymbol @namespace ? [.. @namespace.GetMembers()] : current.GetTypeMembers().ToArray<INamespaceOrTypeSymbol>();
            for (var i = members.Length - 1; i >= 0; i--) containers.Push(members[i]);
        }
    }

    /// <summary>Whether an assembly references another one, by its name.</summary>
    public static bool References(this IAssemblySymbol assembly, string name) =>
        assembly.Modules.Any(module => module.ReferencedAssemblies.Any(reference => reference.Name == name));
}
