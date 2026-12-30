using Microsoft.CodeAnalysis;
using Rocket.Surgery.LaunchPad.Analyzers.Api.Core;

namespace Rocket.Surgery.LaunchPad.Analyzers;

/// <summary>What a generator read of one declaration: the model its file is written from, if it gets one, and what is wrong with it.</summary>
/// <remarks>
///     The transform of a generator runs again after every edit, so what follows it is spared only when its value stays the same. A diagnostic
///     has a position, which a line typed above the declaration changes. The model has none, and <see cref="Readings.RegisterOutputs{T}" /> gives
///     each of the two an output of its own.
/// </remarks>
internal sealed record Reading<T>(T? Model, EquatableArray<DiagnosticInfo> Diagnostics)
    where T : class, IEquatable<T>;

internal static class Readings
{
    /// <summary>A declaration that gets no file, and why.</summary>
    public static Reading<T> Refused<T>(DiagnosticInfo diagnostic)
        where T : class, IEquatable<T> =>
        new(null, new[] { diagnostic }.ToEquatableArray());

    /// <summary>Writes a file for each model, again only when that model changed, and reports the diagnostics in an output of their own.</summary>
    /// <param name="context">The generator's context.</param>
    /// <param name="readings">What was read; null for a declaration that is none of the generator's.</param>
    /// <param name="modelsStep">The tracking name of the step that yields the models.</param>
    /// <param name="write">Writes the file of a model.</param>
    public static void RegisterOutputs<T>(
        this IncrementalGeneratorInitializationContext context,
        IncrementalValuesProvider<Reading<T>?> readings,
        string modelsStep,
        Action<SourceProductionContext, T> write
    )
        where T : class, IEquatable<T>
    {
        context.RegisterSourceOutput(readings.Where(static reading => reading?.Model is { }).Select(static (reading, _) => reading!.Model!).WithTrackingName(modelsStep), write);
        // The compilation has the syntax tree of a position. It is read only for a declaration something is wrong with.
        context.RegisterSourceOutput(
            readings.Where(static reading => reading is { Diagnostics.IsEmpty: false }).Combine(context.CompilationProvider),
            static (output, pair) =>
            {
                foreach (var diagnostic in pair.Left!.Diagnostics) output.ReportDiagnostic(diagnostic.ToDiagnostic(pair.Right));
            }
        );
    }
}
