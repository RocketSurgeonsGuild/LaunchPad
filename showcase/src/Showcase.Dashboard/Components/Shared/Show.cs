using System.Globalization;

using NodaTime;

namespace Showcase.Dashboard.Components.Shared;

/// <summary>How the pages write times: in UTC, as the services keep them.</summary>
internal static class Show
{
    public static string Time(DateTimeOffset? time) => time is { } value ? value.UtcDateTime.ToString("MMM d, HH:mm:ss", CultureInfo.InvariantCulture) : "";

    public static string Time(OffsetDateTime? time) => time is { } value ? Time(value.ToDateTimeOffset()) : "";
}
