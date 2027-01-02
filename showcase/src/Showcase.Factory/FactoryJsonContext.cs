using System.Text.Json.Serialization;

using Showcase.Factory.Operations;

using ZiggyCreatures.Caching.Fusion.Internals.Distributed;

namespace Showcase.Factory;

/// <summary>
///     What FusionCache keeps in Valkey: the value in its envelope. gRPC writes its messages with protobuf-net, so nothing else of the factory
///     is JSON, and nothing is serialized through reflection.
/// </summary>
[JsonSerializable(typeof(FusionCacheDistributedEntry<GetPartsInventory.Response>))]
internal sealed partial class FactoryJsonContext : JsonSerializerContext;
