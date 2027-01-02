namespace Showcase.ControlRoom;

/// <summary>What a caller of the control room may do, as the access rules of its requests name it.</summary>
public static class Scopes
{
    /// <summary>See the flights and the mission log, and follow the rockets.</summary>
    public const string Read = "control-room:read";

    /// <summary>Launch early, hold a launch and abort a flight.</summary>
    public const string Control = "control-room:control";

    /// <summary>Move the flights on. Only the control room's own flight director has it.</summary>
    public const string Fly = "control-room:fly";
}
