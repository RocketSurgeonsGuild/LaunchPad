namespace Showcase.Factory;

/// <summary>What a caller of the factory may do, as the access rules of its requests name it.</summary>
public static class Scopes
{
    /// <summary>See the parts and the orders.</summary>
    public const string Read = "factory:read";

    /// <summary>Order boosters and payloads.</summary>
    public const string Order = "factory:order";

    /// <summary>Restock the parts.</summary>
    public const string Supply = "factory:supply";

    /// <summary>Move the assembly line on. Only the factory's own background service has it.</summary>
    public const string Assemble = "factory:assemble";
}
