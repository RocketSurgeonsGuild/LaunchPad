namespace Sample.Core;

/// <summary>What a caller may do, as the access rules of the requests name it.</summary>
[PublicAPI]
public static class Scopes
{
    /// <summary>Read rockets.</summary>
    public const string ReadRockets = "rockets:read";

    /// <summary>Create, change and delete rockets.</summary>
    public const string WriteRockets = "rockets:write";

    /// <summary>Read launch records.</summary>
    public const string ReadLaunchRecords = "launch-records:read";

    /// <summary>Create, change and delete launch records.</summary>
    public const string WriteLaunchRecords = "launch-records:write";

    /// <summary>All of them.</summary>
    public static IReadOnlyList<string> All { get; } = [ReadRockets, WriteRockets, ReadLaunchRecords, WriteLaunchRecords];
}
