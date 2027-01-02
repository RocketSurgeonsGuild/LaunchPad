using System.Buffers.Binary;

using ZiggyCreatures.Caching.Fusion.Internals.Distributed;
using ZiggyCreatures.Caching.Fusion.Serialization;

namespace Rocket.Surgery.LaunchPad.Foundation;

/// <summary>
///     Writes what FusionCache keeps of an idempotency entry in a distributed cache: the entry's bytes as they are, after when it was written and
///     when its time is over. It knows no other value, and needs no reflection.
/// </summary>
internal sealed class IdempotencyEntrySerializer : IFusionCacheSerializer
{
    private const byte Version = 1;
    private const int HeaderLength = 1 + sizeof(long) + sizeof(long);

    public byte[] Serialize<T>(T? obj)
    {
        if (obj is not FusionCacheDistributedEntry<byte[]> { Value: { } value } entry) throw NotAnEntry(typeof(T));

        var bytes = new byte[HeaderLength + value.Length];
        bytes[0] = Version;
        BinaryPrimitives.WriteInt64LittleEndian(bytes.AsSpan(1), entry.Timestamp);
        BinaryPrimitives.WriteInt64LittleEndian(bytes.AsSpan(1 + sizeof(long)), entry.LogicalExpirationTimestamp);
        value.CopyTo(bytes, HeaderLength);
        return bytes;
    }

    public T? Deserialize<T>(byte[] data)
    {
        if (typeof(T) != typeof(FusionCacheDistributedEntry<byte[]>)) throw NotAnEntry(typeof(T));
        if (data.Length < HeaderLength || data[0] != Version) throw new InvalidOperationException("The distributed cache has an idempotency entry that this version of LaunchPad did not write.");

        var entry = new FusionCacheDistributedEntry<byte[]>(
            data[HeaderLength..],
            BinaryPrimitives.ReadInt64LittleEndian(data.AsSpan(1)),
            BinaryPrimitives.ReadInt64LittleEndian(data.AsSpan(1 + sizeof(long))),
            null,
            null
        );
        return (T)(object)entry;
    }

    public ValueTask<byte[]> SerializeAsync<T>(T? obj, CancellationToken token = default) => new(Serialize(obj));

    public ValueTask<T?> DeserializeAsync<T>(byte[] data, CancellationToken token = default) => new(Deserialize<T>(data));

    private static NotSupportedException NotAnEntry(Type type) => new($"The cache of the idempotency store keeps entries as bytes only, and was asked for {type}.");
}
