using Sample.Core.Models;

namespace Sample.BlazorServer.Shared;

/// <summary>
///     The strong IDs of the pages' route values. Blazor's router converts a route value only to the types its constraints name
///     (<c>{id:guid}</c> to a <see cref="Guid" />), never to a strong ID, so a page takes the <see cref="Guid" /> as its parameter and makes the
///     ID here.
/// </summary>
internal static class RouteIds
{
    /// <summary>The rocket a route value names.</summary>
    public static RocketId ToRocketId(this Guid value) => (RocketId)value;

    /// <summary>The launch record a route value names.</summary>
    public static LaunchRecordId ToLaunchRecordId(this Guid value) => (LaunchRecordId)value;
}
