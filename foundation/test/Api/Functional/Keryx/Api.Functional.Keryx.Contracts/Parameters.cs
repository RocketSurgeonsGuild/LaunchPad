using System.Globalization;
using Keryx;
using Rocket.Surgery.LaunchPad.Api;
namespace Api.Functional.Keryx.Contracts;

// Members of types that implement IParsable<T> explicitly, as bool and char do, read from the route, the query string and the headers.
// Each operation answers with what it read. Served only by the Parameters* hosts.

/// <summary>A type of the application's own that is parsed through the interface only.</summary>
public readonly record struct Stage(int Number) : IParsable<Stage>
{
    static Stage IParsable<Stage>.Parse(string s, IFormatProvider? provider) => new(int.Parse(s, provider));

    static bool IParsable<Stage>.TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out Stage result)
    {
        var parsed = int.TryParse(s, provider, out var number);
        result = new(number);
        return parsed;
    }

    public override string ToString() => Number.ToString(CultureInfo.InvariantCulture);
}

public sealed record ParametersRead(string Values)
{
    public static ParametersRead Of(params object?[] values) => new(string.Join(" ", values.Select(Text)));

    private static string Text(object? value) =>
        value switch
        {
            null => "none",
            System.Collections.IEnumerable items => $"[{string.Join(",", items.Cast<object?>().Select(Text))}]",
            _ => value.ToString()!,
        };
}

public static partial class ReadRoute
{
    public readonly record struct Request(bool Crewed, char Pad, Stage Stage) : IRequest<ParametersRead>;

    public sealed partial class Handler
    {
        private ValueTask<ParametersRead> Handle(Request request, CancellationToken cancellationToken) => new(ParametersRead.Of(request.Crewed, request.Pad, request.Stage));
    }
}

public static partial class ReadRequiredQuery
{
    public readonly record struct Request(bool Crewed, char Pad, Stage Stage) : IRequest<ParametersRead>;

    public sealed partial class Handler
    {
        private ValueTask<ParametersRead> Handle(Request request, CancellationToken cancellationToken) => new(ParametersRead.Of(request.Crewed, request.Pad, request.Stage));
    }
}

public static partial class ReadOptionalQuery
{
    public readonly record struct Request(bool? Crewed, char? Pad, Stage? Stage) : IRequest<ParametersRead>;

    public sealed partial class Handler
    {
        private ValueTask<ParametersRead> Handle(Request request, CancellationToken cancellationToken) => new(ParametersRead.Of(request.Crewed, request.Pad, request.Stage));
    }
}

public static partial class ReadHeaders
{
    public readonly record struct Request(
        [property: ApiHeader(Name = "X-Crewed")] bool Crewed,
        [property: ApiHeader(Name = "X-Pad")] char Pad,
        [property: ApiHeader(Name = "X-Stage")] Stage? Stage
    ) : IRequest<ParametersRead>;

    public sealed partial class Handler
    {
        private ValueTask<ParametersRead> Handle(Request request, CancellationToken cancellationToken) => new(ParametersRead.Of(request.Crewed, request.Pad, request.Stage));
    }
}

public static partial class ReadArrays
{
    public readonly record struct Request(bool[] Crewed, char[] Pad, Stage[] Stage, bool?[] Docked) : IRequest<ParametersRead>;

    public sealed partial class Handler
    {
        private ValueTask<ParametersRead> Handle(Request request, CancellationToken cancellationToken) =>
            new(ParametersRead.Of(request.Crewed, request.Pad, request.Stage, request.Docked));
    }
}
