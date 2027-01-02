namespace Showcase.LaunchSite;

/// <summary>What a caller of the launch site may do, as the access rules of its requests name it.</summary>
public static class Scopes
{
    /// <summary>See the inventory and the launches.</summary>
    public const string Read = "launch-site:read";

    /// <summary>Plan, change and cancel launches.</summary>
    public const string Plan = "launch-site:plan";
}
