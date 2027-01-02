using Bielu.AspNetCore.AsyncApi.Services;

using ByteBard.AsyncAPI.Models;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

using Rocket.Surgery.LaunchPad.Primitives;

namespace Showcase.ServiceDefaults;

/// <summary>What the services add to their AsyncAPI documents, which the others generate the events they receive from.</summary>
public static class ShowcaseEventDocuments
{
    /// <summary>
    ///     Says what an ID is on the wire. A strong ID is a type of its service alone, so a document has to tell its readers the value: a string
    ///     that is a UUID, a number. Without this the schema of an ID is empty, and a reader can make no type of it.
    /// </summary>
    public static IHostApplicationBuilder AddShowcaseEventDocuments(this IHostApplicationBuilder builder)
    {
        builder.Services.ConfigureAll<AsyncApiOptions>(
            static options => options.AddSchemaTransformer(
                static (schema, context, _) =>
                {
                    var value = context
                               .JsonTypeInfo.Type.GetInterfaces()
                               .Where(static type => type.IsGenericType && type.GetGenericTypeDefinition() == typeof(IDomainPrimitive<,>))
                               .Select(static type => type.GetGenericArguments()[1])
                               .FirstOrDefault();
                    if (value is null) return Task.CompletedTask;

                    (schema.Type, schema.Format) = value switch
                    {
                        _ when value == typeof(Guid) => (SchemaType.String, "uuid"),
                        _ when value == typeof(int) => (SchemaType.Integer, "int32"),
                        _ when value == typeof(long) => (SchemaType.Integer, "int64"),
                        _ when value == typeof(string) => (SchemaType.String, null),
                        _ => (schema.Type, schema.Format),
                    };
                    return Task.CompletedTask;
                }
            )
        );
        return builder;
    }
}
