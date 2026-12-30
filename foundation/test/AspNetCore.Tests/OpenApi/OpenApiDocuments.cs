using System.Text.Json.Nodes;

namespace AspNetCore.Tests.OpenApi;

internal static class OpenApiDocuments
{
    /// <summary>A part of a document with every reference in it replaced by what it refers to.</summary>
    public static JsonNode Resolve(JsonNode node, JsonNode root) =>
        node switch
        {
            JsonObject value when value["$ref"] is { } reference => Resolve(root["components"]!["schemas"]![reference.ToString().Split('/')[^1]]!, root),
            JsonObject value => new JsonObject(value.Select(z => KeyValuePair.Create(z.Key, z.Value is { } child ? Resolve(child, root) : null))),
            JsonArray value => new JsonArray([.. value.Select(z => z is { } child ? Resolve(child, root) : null)]),
            _ => node.DeepClone(),
        };
}
