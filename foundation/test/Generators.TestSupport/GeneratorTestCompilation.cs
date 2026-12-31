using Rocket.Surgery.Extensions.Testing.SourceGenerators;

namespace Generators.TestSupport;

/// <summary><see cref="CompilerDiagnostics" /> for the tests that run their generators with the package's <see cref="GeneratorTestContextBuilder" />.</summary>
public static class GeneratorTestCompilation
{
    /// <summary>
    ///     What every such test starts from, instead of <see cref="GeneratorTestContextBuilder.Create" />, which reads the core library of .NET into
    ///     memory again each time: a suite with hundreds of cases then needs more than the 16 GB a runner of CI has. A builder never changes, so all
    ///     tests share its references.
    /// </summary>
    public static GeneratorTestContextBuilder Builder { get; } = GeneratorTestContextBuilder.Create();

    /// <summary>
    ///     Runs the generators, and fails for a compiler error or warning in the project or in what they wrote whose ID is not
    ///     <paramref name="expected" />. A test about wrong input names what the compiler says about it.
    /// </summary>
    /// <exception cref="InvalidOperationException">The compiler reports something else than expected.</exception>
    public static async Task<GeneratorTestResults> CompileAsync(this GeneratorTestContextBuilder builder, CancellationToken cancellationToken, params string[] expected)
    {
        var result = await builder.Build().GenerateAsync(cancellationToken);
        CompilerDiagnostics.AssertCompiles(result.InputCompilation, result.FinalCompilation, expected, cancellationToken);
        return result;
    }
}
