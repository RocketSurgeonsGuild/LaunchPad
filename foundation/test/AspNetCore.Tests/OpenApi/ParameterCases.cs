using System.ComponentModel;
using System.Globalization;
using System.Numerics;
using System.Reflection;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ApplicationParts;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Primitives;

namespace AspNetCore.Tests.OpenApi;

/// <summary>One type of a parameter, which Minimal API endpoints and the actions of a controller read from everywhere a parameter comes from.</summary>
public abstract record ParameterCase(string Name, string Sample, string? MinimalApi, string? Controller)
{
    private const string Number = "integer";
    private const string Plain = "string(None|InOrbit|Landed)";

    // A type, what a request sends for it, and how a document describes it: for a Minimal API endpoint, and for an action where that differs.
    // No context declares the ones marked with a star.
    public static IReadOnlyList<ParameterCase> All { get; } =
    [
        new ParameterCase<Orbit>("Enum*", "InOrbit", Plain),
        new ParameterCase<Orbit?>("NullableEnum*", "InOrbit", Plain),
        new ParameterCase<Stages>("Flags*", "First,Second", "string"),
        new ParameterCase<Small>("ByteEnum*", "B", "string(A|B)"),
        new ParameterCase<Renamed>("RenamedEnum*", "InOrbit", "string(InOrbit)"),
        new ParameterCase<Orbit[]>("EnumArray*", "InOrbit", $"[{Plain}]"),
        new ParameterCase<Orbit?[]>("NullableEnumArray*", "InOrbit", "[string?(None|InOrbit|Landed|null)]"),
        new ParameterCase<string>("String", "x", "string"),
        new ParameterCase<bool>("Boolean", "true", "boolean"),
        new ParameterCase<bool?>("NullableBoolean*", "true", "boolean"),
        new ParameterCase<char>("Char", "x", "string:char"),
        new ParameterCase<char?>("NullableChar*", "x", "string:char"),
        new ParameterCase<byte>("Byte", "1", $"{Number}:uint8"),
        new ParameterCase<sbyte>("SByte*", "1", Number),
        new ParameterCase<short>("Int16", "1", $"{Number}:int16"),
        new ParameterCase<ushort>("UInt16*", "1", $"{Number}:uint16"),
        new ParameterCase<ushort?>("NullableUInt16*", "1", $"{Number}:uint16"),
        new ParameterCase<int>("Int32", "1", $"{Number}:int32"),
        new ParameterCase<uint>("UInt32*", "1", $"{Number}:uint32"),
        new ParameterCase<long>("Int64", "1", $"{Number}:int64"),
        new ParameterCase<long?>("NullableInt64*", "1", $"{Number}:int64"),
        new ParameterCase<ulong>("UInt64*", "1", $"{Number}:uint64"),
        new ParameterCase<Int128>("Int128*", "1", Number, "string"),
        new ParameterCase<UInt128>("UInt128*", "1", Number, "string"),
        new ParameterCase<BigInteger>("BigInteger*", "1", Number, "string"),
        new ParameterCase<Half>("Half*", "1.5", "number", "string"),
        new ParameterCase<double>("Double", "1.5", "number:double"),
        new ParameterCase<decimal?>("NullableDecimal*", "1.5", "number:double"),
        new ParameterCase<Guid>("Guid", Id, "string:uuid"),
        new ParameterCase<Guid?>("NullableGuid*", Id, "string:uuid"),
        new ParameterCase<DateTimeOffset?>("NullableDateTimeOffset*", "2026-01-02T03:04:05Z", "string:date-time"),
        new ParameterCase<DateOnly>("DateOnly", "2026-01-02", "string:date"),
        new ParameterCase<DateOnly?>("NullableDateOnly*", "2026-01-02", "string:date"),
        new ParameterCase<TimeOnly?>("NullableTimeOnly*", "10:11", "string:time"),
        new ParameterCase<Version>("Version*", "1.2", "string"),
        new ParameterCase<RocketNumber>("TryParse*", "1", "string"),
        new ParameterCase<RocketNumber?>("NullableTryParse*", "1", "string"),
        new ParameterCase<RocketName>("Parsable*", "x", "string"),
        new ParameterCase<RocketStage>("ExplicitlyParsable*", "1", "string"),
        new ParameterCase<RocketStage?>("NullableExplicitlyParsable*", "1", "string"),
        new ParameterCase<RocketStage[]>("ExplicitlyParsableArray*", "1", "[string]"),
        new ParameterCase<string[]>("StringArray", "x", "[string]"),
        new ParameterCase<int[]>("Int32Array", "1", $"[{Number}:int32]"),
        new ParameterCase<int?[]>("NullableInt32Array*", "1", $"[{Number}?:int32]"),
        new ParameterCase<ushort[]>("UInt16Array*", "1", $"[{Number}:uint16]"),
        new ParameterCase<Guid[]>("GuidArray*", Id, "[string:uuid]"),
        new ParameterCase<DateOnly[]>("DateOnlyArray*", "2026-01-02", "[string:date]"),
        new ParameterCase<RocketNumber[]>("TryParseArray*", "1", "[string]"),
        new ParameterCase<byte[]>("Bytes*", "1", $"[{Number}:uint8]", "string:byte") { ControllerSample = "AQID" },
        // MVC can't bind it
        new ParameterCase<StringValues>("StringValues*", "x", "[string]", null),
        // Minimal APIs bind no other collection than an array, and read the rest from the body
        new ParameterCase<List<Orbit>>("EnumList*", "InOrbit", null, $"[{Plain}]"),
        new ParameterCase<List<Guid>>("GuidList*", Id, null, "[string:uuid]"),
        new ParameterCase<IEnumerable<Guid>>("GuidEnumerable*", Id, null, "[string:uuid]"),
        new ParameterCase<IList<int>>("Int32IList*", "1", null, $"[{Number}:int32]"),
        new ParameterCase<IReadOnlyList<ushort>>("UInt16ReadOnlyList*", "1", null, $"[{Number}:uint16]"),
        new ParameterCase<IReadOnlyCollection<int>>("Int32ReadOnlyCollection*", "1", null, $"[{Number}:int32]"),
        new ParameterCase<HashSet<int>>("Int32HashSet*", "1", null, $"[{Number}:int32]"),
        new ParameterCase<List<RocketName>>("ParsableList*", "x", null, "[string]"),
        new ParameterCase<CultureInfo>("TypeConverter*", "en-US", null, "string"),
        new ParameterCase<Converted>("EnumTypeConverter*", "InOrbit", "string(InOrbit)", "string") { ControllerSample = "in-orbit" },
    ];

    private const string Id = "0f8fad5b-d9cb-469f-a165-70867728950e";

    /// <summary>What a request to an action sends, where it isn't what one to a Minimal API endpoint does.</summary>
    public string ControllerSample { get; init; } = Sample;

    /// <summary>The case's name in a path.</summary>
    public string Path => Name.TrimEnd('*');

    public abstract Type ControllerType { get; }

    public abstract void Map(IEndpointRouteBuilder endpoints);

    public static string Text(object? value) =>
        value switch
        {
            null => "null",
            string text => text,
            System.Collections.IEnumerable items => $"[{string.Join(",", items.Cast<object>().Select(Text))}]",
            IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture),
            _ => value.ToString()!,
        };

    public enum Orbit { None, InOrbit, Landed = 5 }

    [Flags]
    public enum Stages { None = 0, First = 1, Second = 2 }

    public enum Small : byte { A, B }

    // A name for JSON only: a parameter is parsed by the name in C#.
    public enum Renamed
    {
        [System.Text.Json.Serialization.JsonStringEnumMemberName("orbiting")] InOrbit,
    }

    // MVC converts it with the converter, a Minimal API endpoint by its name.
    [TypeConverter(typeof(ConvertedConverter))]
    public enum Converted { InOrbit }

    public sealed class ConvertedConverter() : EnumConverter(typeof(Converted))
    {
        public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value) =>
            value is "in-orbit" ? Converted.InOrbit : throw new FormatException();
    }

    public readonly record struct RocketNumber(int Value)
    {
        public static bool TryParse(string? text, out RocketNumber number)
        {
            var parsed = int.TryParse(text, CultureInfo.InvariantCulture, out var value);
            number = new(value);
            return parsed;
        }

        public override string ToString() => Value.ToString(CultureInfo.InvariantCulture);
    }

    // As bool and char: only the interface has its TryParse.
    public readonly record struct RocketStage(int Value) : IParsable<RocketStage>
    {
        static RocketStage IParsable<RocketStage>.Parse(string s, IFormatProvider? provider) => new(int.Parse(s, provider));

        static bool IParsable<RocketStage>.TryParse(string? s, IFormatProvider? provider, out RocketStage result)
        {
            var parsed = int.TryParse(s, provider, out var value);
            result = new(value);
            return parsed;
        }

        public override string ToString() => Value.ToString(CultureInfo.InvariantCulture);
    }

    public sealed record RocketName(string Value) : IParsable<RocketName>
    {
        public static RocketName Parse(string s, IFormatProvider? provider) => new(s);

        public static bool TryParse(string? s, IFormatProvider? provider, [MaybeNullWhen(false)] out RocketName result)
        {
            result = s is { } ? new(s) : null;
            return result is { };
        }

        public override string ToString() => Value;
    }
}

public sealed record ParameterCase<T>(string Name, string Sample, string? MinimalApi, string? Controller) : ParameterCase(Name, Sample, MinimalApi, Controller)
{
    public ParameterCase(string name, string sample, string both) : this(name, sample, both, both) { }

    public override Type ControllerType => typeof(ParametersController<T>);

    public override void Map(IEndpointRouteBuilder endpoints)
    {
        Add(endpoints.MapGet($"/minimal/query/{Path}", ([FromQuery] T value) => Text(value)), "minimal-query");
        Add(endpoints.MapGet($"/minimal/inferred/{Path}", (T value) => Text(value)), "minimal-inferred");
        Add(endpoints.MapGet($"/minimal/header/{Path}", ([FromHeader] T value) => Text(value)), "minimal-header");
        Add(endpoints.MapPost($"/minimal/form/{Path}", ([FromForm] T value) => Text(value)).DisableAntiforgery(), "minimal-form");
        Add(endpoints.MapGet($"/minimal/members/{Path}", ([AsParameters] Members members) => Text(members.Value)), "minimal-members");
        // Only a value comes from a route.
        if (!typeof(T).IsArray && typeof(T) != typeof(StringValues)) Add(endpoints.MapGet($"/minimal/route/{Path}/{{value}}", ([FromRoute] T value) => Text(value)), "minimal-route");

        static void Add(RouteHandlerBuilder endpoint, string document) => endpoint.WithGroupName(document);
    }

    public struct Members
    {
        [FromQuery] public T Value { get; set; }
    }
}

/// <summary>The actions of a type, at the path of its case (<see cref="ParameterControllers" />).</summary>
[ApiController]
public class ParametersController<T> : ControllerBase
{
    [HttpGet("mvc/query/[controller]"), ApiExplorerSettings(GroupName = "mvc-query")]
    public ActionResult Query([FromQuery] T value) => Content(ParameterCase.Text(value));

    [HttpGet("mvc/route/[controller]/{value}"), ApiExplorerSettings(GroupName = "mvc-route")]
    public ActionResult Path([FromRoute] T value) => Content(ParameterCase.Text(value));

    [HttpGet("mvc/header/[controller]"), ApiExplorerSettings(GroupName = "mvc-header")]
    public ActionResult Header([FromHeader] T value) => Content(ParameterCase.Text(value));

    [HttpPost("mvc/form/[controller]"), ApiExplorerSettings(GroupName = "mvc-form")]
    public ActionResult Form([FromForm] T value) => Content(ParameterCase.Text(value));
}

/// <summary>Adds a <see cref="ParametersController{T}" /> for each case an action binds, and names it after the case.</summary>
public sealed class ParameterControllers : IApplicationFeatureProvider<ControllerFeature>, Microsoft.AspNetCore.Mvc.ApplicationModels.IControllerModelConvention
{
    private static readonly Dictionary<Type, string> Names = ParameterCase.All.Where(z => z.Controller is { }).ToDictionary(z => z.ControllerType, z => z.Path);

    public void PopulateFeature(IEnumerable<ApplicationPart> parts, ControllerFeature feature)
    {
        foreach (var controller in Names.Keys) feature.Controllers.Add(controller.GetTypeInfo());
    }

    public void Apply(Microsoft.AspNetCore.Mvc.ApplicationModels.ControllerModel controller)
    {
        if (Names.TryGetValue(controller.ControllerType, out var name)) controller.ControllerName = name;
    }
}
