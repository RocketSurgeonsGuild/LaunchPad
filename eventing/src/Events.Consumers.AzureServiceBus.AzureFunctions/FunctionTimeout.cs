using System.Globalization;
using System.Text.Json;

using Microsoft.Extensions.Configuration;

namespace Rocket.Surgery.LaunchPad.Events.Consumers.AzureServiceBus.AzureFunctions;

/// <summary>
///     How long the host lets a function run. When one takes longer the host restarts the application, with every other function that runs in it.
/// </summary>
internal static class FunctionTimeout
{
    // What is left to settle a message in.
    private static readonly TimeSpan _settling = TimeSpan.FromSeconds(30);

    /// <summary>How long a delivery may take so that it ends before the host ends it, or <see langword="null" /> when nothing does.</summary>
    /// <param name="configuration">The application's settings, which are the host's too.</param>
    /// <param name="directory">Where the application's <c>host.json</c> is.</param>
    public static TimeSpan? MaxDuration(IConfiguration configuration, string directory)
    {
        var timeout = Read(configuration, directory);
        return timeout is null ? null : timeout.Value > _settling * 2 ? timeout.Value - _settling : timeout.Value / 2;
    }

    // As the host does: a setting comes before host.json, and without either it depends on the plan. Minus one, which the host reads as a number
    // of days, is no limit.
    private static TimeSpan? Read(IConfiguration configuration, string directory)
    {
        if (!TimeSpan.TryParse(configuration["AzureFunctionsJobHost:functionTimeout"] ?? HostJson(directory), CultureInfo.InvariantCulture, out var timeout))
        {
            timeout = TimeSpan.FromMinutes(string.Equals(configuration["WEBSITE_SKU"], "Dynamic", StringComparison.OrdinalIgnoreCase) ? 5 : 30);
        }

        return timeout > TimeSpan.Zero ? timeout : null;
    }

    private static string? HostJson(string directory)
    {
        try
        {
            using var file = File.OpenRead(Path.Combine(directory, "host.json"));
            using var json = JsonDocument.Parse(file, new() { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
            if (json.RootElement.ValueKind is not JsonValueKind.Object) return null;
            foreach (var property in json.RootElement.EnumerateObject())
            {
                if (string.Equals(property.Name, "functionTimeout", StringComparison.OrdinalIgnoreCase)) return property.Value.ToString();
            }

            return null;
        }
        // The host has said so already, if it can't read the file either.
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
        {
            return null;
        }
    }
}
