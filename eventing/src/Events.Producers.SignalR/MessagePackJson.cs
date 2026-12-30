using System.Buffers;
using System.Buffers.Binary;
using System.Text;
using System.Text.Json;

namespace Rocket.Surgery.LaunchPad.Events.Producers.SignalR;

/// <summary>
///     Writes JSON as <a href="https://github.com/msgpack/msgpack/blob/master/spec.md">MessagePack</a>: the same names, the same strings, and a
///     number as an integer when it is written as one that fits in 64 bits, else as a 64-bit float.
/// </summary>
/// <remarks>By hand, so that the package needs no MessagePack library, whose serializer generates code at run time.</remarks>
internal static class MessagePackJson
{
    public static ReadOnlyMemory<byte> Write(JsonElement json)
    {
        var output = new ArrayBufferWriter<byte>();
        Write(output, json);
        return output.WrittenMemory;
    }

    private static void Write(ArrayBufferWriter<byte> output, JsonElement json)
    {
        switch (json.ValueKind)
        {
            case JsonValueKind.Object:
                WriteHeader(output, json.GetPropertyCount(), 0x80, 0xde);
                foreach (var property in json.EnumerateObject())
                {
                    WriteString(output, property.Name);
                    Write(output, property.Value);
                }

                break;
            case JsonValueKind.Array:
                WriteHeader(output, json.GetArrayLength(), 0x90, 0xdc);
                foreach (var item in json.EnumerateArray())
                {
                    Write(output, item);
                }

                break;
            case JsonValueKind.String:
                WriteString(output, json.GetString()!);
                break;
            case JsonValueKind.Number:
                WriteNumber(output, json);
                break;
            case JsonValueKind.True:
                output.Write<byte>([0xc3]);
                break;
            case JsonValueKind.False:
                output.Write<byte>([0xc2]);
                break;
            case JsonValueKind.Undefined:
            case JsonValueKind.Null:
            default:
                output.Write<byte>([0xc0]);
                break;
        }
    }

    // A map or an array: up to 15 items in the first byte, else a 16-bit or a 32-bit count.
    private static void WriteHeader(ArrayBufferWriter<byte> output, int count, byte small, byte large)
    {
        if (count < 16) output.Write([(byte)( small | count )]);
        else if (count <= ushort.MaxValue) WriteUInt16(output, large, (ushort)count);
        else WriteUInt32(output, (byte)( large + 1 ), (uint)count);
    }

    private static void WriteString(ArrayBufferWriter<byte> output, string value)
    {
        var length = Encoding.UTF8.GetByteCount(value);
        if (length < 32) output.Write([(byte)( 0xa0 | length )]);
        else if (length <= byte.MaxValue) output.Write<byte>([0xd9, (byte)length]);
        else if (length <= ushort.MaxValue) WriteUInt16(output, 0xda, (ushort)length);
        else WriteUInt32(output, 0xdb, (uint)length);
        Encoding.UTF8.GetBytes(value, output);
    }

    private static void WriteNumber(ArrayBufferWriter<byte> output, JsonElement json)
    {
        if (json.TryGetUInt64(out var positive))
        {
            if (positive < 128) output.Write([(byte)positive]);
            else if (positive <= byte.MaxValue) output.Write<byte>([0xcc, (byte)positive]);
            else if (positive <= ushort.MaxValue) WriteUInt16(output, 0xcd, (ushort)positive);
            else if (positive <= uint.MaxValue) WriteUInt32(output, 0xce, (uint)positive);
            else WriteUInt64(output, 0xcf, positive);
        }
        else if (json.TryGetInt64(out var negative))
        {
            if (negative >= -32) output.Write([(byte)negative]);
            else if (negative >= sbyte.MinValue) output.Write<byte>([0xd0, (byte)negative]);
            else if (negative >= short.MinValue) WriteUInt16(output, 0xd1, (ushort)negative);
            else if (negative >= int.MinValue) WriteUInt32(output, 0xd2, (uint)negative);
            else WriteUInt64(output, 0xd3, (ulong)negative);
        }
        else
        {
            WriteUInt64(output, 0xcb, BitConverter.DoubleToUInt64Bits(json.GetDouble()));
        }
    }

    private static void WriteUInt16(ArrayBufferWriter<byte> output, byte code, ushort value)
    {
        Span<byte> bytes = stackalloc byte[3];
        bytes[0] = code;
        BinaryPrimitives.WriteUInt16BigEndian(bytes[1..], value);
        output.Write(bytes);
    }

    private static void WriteUInt32(ArrayBufferWriter<byte> output, byte code, uint value)
    {
        Span<byte> bytes = stackalloc byte[5];
        bytes[0] = code;
        BinaryPrimitives.WriteUInt32BigEndian(bytes[1..], value);
        output.Write(bytes);
    }

    private static void WriteUInt64(ArrayBufferWriter<byte> output, byte code, ulong value)
    {
        Span<byte> bytes = stackalloc byte[9];
        bytes[0] = code;
        BinaryPrimitives.WriteUInt64BigEndian(bytes[1..], value);
        output.Write(bytes);
    }
}
