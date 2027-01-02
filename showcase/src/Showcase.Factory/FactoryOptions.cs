using Rocket.Surgery.LaunchPad.Validation.Rules;

namespace Showcase.Factory;

/// <summary>How fast the factory works. The defaults are those of a demonstration: a booster in half a minute.</summary>
[Validate]
public sealed class FactoryOptions
{
    /// <summary>How long a booster takes on the assembly line.</summary>
    public TimeSpan BoosterBuildTime { get; set; } = TimeSpan.FromSeconds(30);

    /// <summary>How long a payload takes in the clean room.</summary>
    public TimeSpan PayloadBuildTime { get; set; } = TimeSpan.FromSeconds(20);

    /// <summary>How long the transport to the launch site takes.</summary>
    public TimeSpan TransitTime { get; set; } = TimeSpan.FromSeconds(10);

    /// <summary>How often the assembly line looks at its orders.</summary>
    public TimeSpan Tick { get; set; } = TimeSpan.FromSeconds(1);

    /// <summary>How often the supplier delivers parts.</summary>
    public TimeSpan SupplyEvery { get; set; } = TimeSpan.FromMinutes(1);

    /// <summary>How many engines a delivery brings. Tanks come one of each for every three engines.</summary>
    [GreaterThan(0)]
    public int EnginesPerDelivery { get; set; } = 9;

    /// <summary>The most engines the warehouse holds. A delivery that would go over it is cut.</summary>
    [GreaterThan(0)]
    public int WarehouseCapacity { get; set; } = 36;
}
