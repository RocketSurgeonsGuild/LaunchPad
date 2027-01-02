using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

using Rocket.Surgery.LaunchPad.Foundation;

namespace Rocket.Surgery.LaunchPad.OpenApi;

/// <summary>
///     Describes an <see cref="IdempotencyKey" /> as the string it is on the wire (<see cref="IdempotencyKeyJsonConverter" />), of
///     <see cref="IdempotencyKey.MaxLength" /> characters at most. It has no schema of its own name: it is written where it is used.
/// </summary>
internal sealed class IdempotencyKeySchemaFilter : IOpenApiSchemaTransformer
{
    /// <summary>Whether a type is the key, nullable or not.</summary>
    public static bool Describes(Type type) => ( Nullable.GetUnderlyingType(type) ?? type ) == typeof(IdempotencyKey);

    public Task TransformAsync(OpenApiSchema schema, OpenApiSchemaTransformerContext context, CancellationToken cancellationToken)
    {
        if (!Describes(context.JsonTypeInfo.Type)) return Task.CompletedTask;
        schema.Type = Nullable.GetUnderlyingType(context.JsonTypeInfo.Type) is null ? JsonSchemaType.String : JsonSchemaType.String | JsonSchemaType.Null;
        schema.MaxLength = IdempotencyKey.MaxLength;
        return Task.CompletedTask;
    }
}
