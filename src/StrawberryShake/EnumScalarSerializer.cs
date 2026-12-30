using StrawberryShake.Serialization;

namespace Rocket.Surgery.LaunchPad.StrawberryShake;

/// <summary>
/// Base class for  enum serializers
/// </summary>
/// <typeparam name="TRuntime"></typeparam>
/// <remarks>
/// Constructor for enum serializers
/// </remarks>
/// <param name="typeName"></param>
public abstract class EnumScalarSerializer<TRuntime>(string typeName) : ScalarSerializer<int, TRuntime>(typeName)
    where TRuntime : struct
{

    /// <inheritdoc />
    public override TRuntime Parse(int serializedValue) => (TRuntime)Enum.ToObject(typeof(TRuntime), serializedValue);

    /// <inheritdoc />
    protected override int Format(TRuntime runtimeValue) => (int)(object)runtimeValue;
}
