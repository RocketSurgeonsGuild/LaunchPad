using Rocket.Surgery.LaunchPad.Analyzers.Core;

namespace Rocket.Surgery.LaunchPad.Analyzers.Hosts.Operations;

/// <summary>Where the value of a request's member comes from.</summary>
/// <param name="Source">The part of the call that carries it.</param>
/// <param name="IsEntityTag">Whether it is the <c>If-Match</c> header, read as an entity tag: its text is bound as a string, then converted to the member's type.</param>
/// <param name="IsIdempotencyKey">Whether it is the <c>Idempotency-Key</c> header.</param>
/// <param name="Token">The value of the route that has the member's name, as the route writes it.</param>
internal readonly record struct MemberOrigin(BindingSource Source, bool IsEntityTag, bool IsIdempotencyKey, string? Token)
{
    /// <summary>Whether the value is a text that has to be parsed.</summary>
    public bool IsText => Source is BindingSource.Route or BindingSource.Query or BindingSource.Header;

    /// <summary>Whether a caller sends the value, so documents describe it.</summary>
    public bool IsSent => Source is not ( BindingSource.Service or BindingSource.Ignored );

    /// <summary>
    ///     On a transport that carries the request as one value, gRPC and GraphQL: a member is a part of that value, whatever attribute says which
    ///     part of an HTTP request has it. One of the services, or one that is left out, is that here too.
    /// </summary>
    /// <param name="member">The member.</param>
    public static MemberOrigin InOneValue(TypeMember member)
    {
        var attributes = Attributes(member);
        return new(Withheld(attributes) ?? BindingSource.Body, Has(attributes, KnownNames.IfMatchAttribute), Has(attributes, KnownNames.IdempotencyKeyAttribute), null);
    }

    /// <summary>Over HTTP an explicit attribute wins; then a value of the route; then the verb decides between the body and the query string.</summary>
    /// <param name="member">The member.</param>
    /// <param name="tokens">The values the route has.</param>
    /// <param name="hasBody">Whether the request has a body.</param>
    public static MemberOrigin Of(TypeMember member, string[] tokens, bool hasBody)
    {
        var attributes = Attributes(member);
        var token = tokens.FirstOrDefault(t => string.Equals(t, member.Name, StringComparison.OrdinalIgnoreCase));
        var isEntityTag = Has(attributes, KnownNames.IfMatchAttribute);
        // A key that isn't a string is LPAD1049, reported where the request is declared (foundation/src/Analyzers/Mediator): over HTTP it binds
        // as any other header.
        var isIdempotencyKey = Has(attributes, KnownNames.IdempotencyKeyAttribute);
        var source = isEntityTag || isIdempotencyKey ? Withheld(attributes) ?? BindingSource.Header
            : Withheld(attributes) ?? Said(attributes, token is { }) ?? ( hasBody ? BindingSource.Body : BindingSource.Query );
        return new(source, isEntityTag, isIdempotencyKey, token);
    }

    private static string?[] Attributes(TypeMember member) => [.. member.Attributes.Select(static a => a.AttributeClass?.ToDisplayString())];

    // What no caller sends comes before everything else.
    private static BindingSource? Withheld(string?[] attributes) =>
        Has(attributes, KnownNames.ApiIgnoreAttribute) ? BindingSource.Ignored
        : Has(attributes, KnownNames.ApiServiceAttribute, "Microsoft.AspNetCore.Mvc.FromServicesAttribute") ? BindingSource.Service
        : null;

    private static BindingSource? Said(string?[] attributes, bool isInRoute) =>
        Has(attributes, KnownNames.ApiHeaderAttribute, "Microsoft.AspNetCore.Mvc.FromHeaderAttribute") ? BindingSource.Header
        : Has(attributes, KnownNames.ApiBodyAttribute, "Microsoft.AspNetCore.Mvc.FromBodyAttribute") ? BindingSource.Body
        : isInRoute || Has(attributes, KnownNames.ApiRouteAttribute, "Microsoft.AspNetCore.Mvc.FromRouteAttribute") ? BindingSource.Route
        : Has(attributes, KnownNames.ApiQueryAttribute, "Microsoft.AspNetCore.Mvc.FromQueryAttribute") ? BindingSource.Query
        : null;

    private static bool Has(string?[] attributes, params string[] names) => attributes.Any(a => a is { } && names.Any(n => a == n || a == n.Replace("`1", "")));
}
