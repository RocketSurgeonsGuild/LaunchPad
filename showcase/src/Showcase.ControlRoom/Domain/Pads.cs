using NetTopologySuite.Geometries;

namespace Showcase.ControlRoom.Domain;

/// <summary>A launch pad: where it is, and which way its rockets go.</summary>
/// <param name="Name">The name the launch site plans with.</param>
/// <param name="Site">The place it belongs to.</param>
/// <param name="Location">Where it is: X is the longitude and Y the latitude, in degrees.</param>
/// <param name="HeadingDegrees">The direction of its launches, clockwise from north.</param>
public sealed record Pad(string Name, string Site, Point Location, double HeadingDegrees);

/// <summary>The pads the launch site has. It plans with these names.</summary>
public static class Pads
{
    public static IReadOnlyList<Pad> All { get; } =
    [
        new("39A", "Kennedy Space Center", At(28.6083, -80.6041), 90),
        new("40", "Cape Canaveral", At(28.5620, -80.5772), 90),
        new("4E", "Vandenberg", At(34.6321, -120.6107), 180),
    ];

    /// <summary>The pad of that name, or the first one: a flight is followed even when the launch site has a pad the control room doesn't know.</summary>
    public static Pad Find(string name) => All.FirstOrDefault(pad => pad.Name == name) ?? All[0];

    private static Point At(double latitude, double longitude) => new(longitude, latitude) { SRID = 4326 };
}
