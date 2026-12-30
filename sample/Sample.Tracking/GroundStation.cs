namespace Sample.Tracking;

/// <summary>A ground station, which follows the rockets of one pad.</summary>
/// <param name="Name">The name of the station.</param>
/// <param name="Horizon">How long a rocket flies before the station can see it.</param>
internal sealed record GroundStation(string Name, TimeSpan Horizon)
{
    private static readonly Dictionary<string, GroundStation> _byPad = new(StringComparer.OrdinalIgnoreCase)
    {
        ["39A"] = new("Merritt Island", TimeSpan.Zero),
        ["4E"] = new("Dongara", TimeSpan.FromSeconds(5)),
    };

    public static GroundStation? ForPad(string pad) => _byPad.GetValueOrDefault(pad);
}
