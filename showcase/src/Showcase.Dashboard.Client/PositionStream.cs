using System.Net.ServerSentEvents;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Serialization;

using Microsoft.AspNetCore.Components.WebAssembly.Http;

using Showcase.Dashboard.Client.Telemetry;

namespace Showcase.Dashboard.Client;

/// <summary>The JSON of the page: the position, through a generated context and not through reflection, which trimming would break.</summary>
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web, UseStringEnumConverter = true)]
[JsonSerializable(typeof(RocketPosition))]
internal sealed partial class ClientJsonContext : JsonSerializerContext;

/// <summary>
///     The positions of whatever is in flight, from the dashboard's <c>/bff/telemetry</c>: server-sent events, which the dashboard reads
///     from the control room as the user who is signed in and hands on.
/// </summary>
public sealed class PositionStream(HttpClient dashboard)
{
    /// <summary>The name of the position event in the stream, which is its name in the control room's AsyncAPI document.</summary>
    private const string PositionEvent = "control-room.rocket-position";

    /// <summary>Reads until it is cancelled. A stream that ends is opened again.</summary>
    /// <param name="state">Told what the stream is doing, for the page to show.</param>
    public async IAsyncEnumerable<RocketPosition> ReadAsync(Action<string> state, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            await using var positions = OpenAsync(state, cancellationToken).GetAsyncEnumerator(cancellationToken);
            while (true)
            {
                try
                {
                    if (!await positions.MoveNextAsync()) break;
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    yield break;
                }
                catch (Exception exception) when (exception is HttpRequestException or IOException or JsonException or OperationCanceledException)
                {
                    break;
                }

                yield return positions.Current;
            }

            state("Reconnecting");
            await Task.Delay(TimeSpan.FromSeconds(2), cancellationToken).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        }
    }

    private async IAsyncEnumerable<RocketPosition> OpenAsync(Action<string> state, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "bff/telemetry");
        request.Headers.Accept.Add(new("text/event-stream"));
        // In a browser a response is read whole unless the request says otherwise, and this one has no end.
        request.SetBrowserResponseStreamingEnabled(true);
        using var response = await dashboard.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            // 401 when the sign-in has ended: the page says so, and a reload signs in again.
            state(response.StatusCode == System.Net.HttpStatusCode.Unauthorized ? "Signed out. Reload the page to sign in again." : $"The dashboard answered {(int)response.StatusCode}");
            yield break;
        }

        state("Connected");
        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        await foreach (var item in SseParser.Create(stream).EnumerateAsync(cancellationToken))
        {
            if (item.EventType == PositionEvent && JsonSerializer.Deserialize(item.Data, ClientJsonContext.Default.RocketPosition) is { } position) yield return position;
        }
    }
}
