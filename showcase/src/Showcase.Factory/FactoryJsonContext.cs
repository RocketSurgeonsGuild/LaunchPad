using System.Text.Json.Serialization;

using Showcase.Factory.Events;
using Showcase.Factory.Operations;

using ZiggyCreatures.Caching.Fusion.Internals.Distributed;

namespace Showcase.Factory;

/// <summary>
///     The JSON of the factory: what FusionCache keeps in Valkey, as the value in its envelope, and the events the factory sends. gRPC writes its
///     messages with protobuf-net, so nothing else is JSON, and nothing is serialized through reflection.
/// </summary>
[JsonSerializable(typeof(FusionCacheDistributedEntry<GetPartsInventory.Response>))]
// The events the factory sends
[JsonSerializable(typeof(BoosterCompleted))]
[JsonSerializable(typeof(PayloadCompleted))]
internal sealed partial class FactoryJsonContext : JsonSerializerContext;
