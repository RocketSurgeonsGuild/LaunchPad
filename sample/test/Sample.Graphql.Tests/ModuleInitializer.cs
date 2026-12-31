using System.Runtime.CompilerServices;
using System.Text.Json;

using NetTopologySuite.Geometries;
using NetTopologySuite.IO;

using Rocket.Surgery.LaunchPad.Testing;

namespace Sample.Graphql.Tests;

public static class ModuleInitializer
{
    [ModuleInitializer]
    public static void Init()
    {
        SnapshotDefaults.Apply();
        VerifierSettings.AddExtraSettings(settings => settings.Converters.Add(new GeometryConverter()));
        VerifierSettings.AddExtraSettings(settings => settings.Converters.Add(new CoordinateConverter()));
        VerifierSettings.AddExtraSettings(settings => settings.Converters.Add(new JsonElementConverter()));
        VerifierSettings.IgnoreMember<IOperationResult>(z => z.DataInfo);
        VerifierSettings.IgnoreMember<IOperationResult>(z => z.DataFactory);
    }

    private class GeometryConverter : WriteOnlyJsonConverter
    {
        public GeometryConverter() => _writer = new();

        public override bool CanConvert(Type type) => typeof(Geometry).IsAssignableFrom(type);

        public override void Write(VerifyJsonWriter writer, object value) => writer.WriteValue(_writer.Write((Geometry)value));

        private readonly WKTWriter _writer;
    }

    // the GeoJSON positions: a Coordinate points back at itself through CoordinateValue
    private class CoordinateConverter : WriteOnlyJsonConverter<Coordinate>
    {
        public override void Write(VerifyJsonWriter writer, Coordinate value) => writer.WriteValue(value.ToString());
    }

    // the Coordinates scalar, positions of arbitrary depth
    private class JsonElementConverter : WriteOnlyJsonConverter<JsonElement>
    {
        public override void Write(VerifyJsonWriter writer, JsonElement value) => writer.WriteValue(value.GetRawText());
    }
}
