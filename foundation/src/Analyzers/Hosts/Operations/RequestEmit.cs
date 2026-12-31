using Rocket.Surgery.LaunchPad.Analyzers.Core.Code;
using static Rocket.Surgery.LaunchPad.Analyzers.Core.ApiSyntax;

namespace Rocket.Surgery.LaunchPad.Analyzers.Hosts.Operations;

/// <summary>How a server gets from what a call carries to the request it sends, the same on every transport.</summary>
internal static class RequestEmit
{
    /// <summary>The variable that has what a call carries, where that isn't sent as it is.</summary>
    public const string Wire = "__wire";

    /// <summary>
    ///     The statements that declare <c>__request</c>: what the call carries, or what its <c>Create()</c> makes, with every member the server fills
    ///     (<see cref="RequestFilling" />) set after the caller's.
    /// </summary>
    /// <param name="operation">The operation.</param>
    /// <param name="wire">What the call carries; null where <see cref="Wire" /> has it already.</param>
    /// <param name="service">The service a member of the request, or, where the first argument is true, of its input, is.</param>
    public static IEnumerable<CodeStatement> Request(OperationModel operation, CodeExpression? wire, Func<bool, FilledMember, CodeExpression> service)
    {
        if (operation.InputType is { })
        {
            if (operation.InputFilling is { } input)
            {
                if (wire is { }) yield return Var(Wire, wire);
                wire = null;
                foreach (var statement in Fill(input, Wire, member => service(true, member))) yield return statement;
            }

            yield return Var("__request", Invoke(Member(wire ?? Id(Wire), "Create")));
        }
        else
        {
            yield return Var("__request", wire ?? Id(Wire));
        }

        if (operation.Filling is not { } filling) yield break;
        foreach (var statement in Fill(filling, "__request", member => service(false, member))) yield return statement;
    }

    /// <summary>The service a member is, from the services of the request.</summary>
    /// <param name="member">The member.</param>
    /// <param name="services">The <c>IServiceProvider</c>.</param>
    public static CodeExpression Service(FilledMember member, CodeExpression services) =>
        member.IsNullable ? GetService(Type(member.Service!), services) : GetRequiredService(Type(member.Service!), services);

    // What a member that is left out has is read from a second request, which is made as the caller's was but without these members: only the
    // type knows what it gives them, with an initializer or the default of a parameter.
    private static IEnumerable<CodeStatement> Fill(RequestFilling filling, string variable, Func<FilledMember, CodeExpression> service)
    {
        var without = variable + "Defaults";
        var hasDefaults = filling.Members.Any(static m => m.Service is null);
        var services = new Dictionary<string, CodeExpression>(StringComparer.Ordinal);
        foreach (var member in filling.Members.Where(static m => m.Service is { }))
        {
            var value = service(member);
            // An initializer can use the service of a parameter, so the second request is made with it too: it is asked for once.
            if (hasDefaults && value is not CodeName && ( filling.Arguments.Any(a => a.IsService && a.Member == member.Name) || filling.Required.Any(m => m.IsService && m.Name == member.Name) ))
            {
                yield return Var(variable + "Service" + member.Name, value);
                value = Id(variable + "Service" + member.Name);
            }

            services.Add(member.Name, value);
        }

        if (hasDefaults)
        {
            // What the compiler thinks of a value's nullability is about the type, and it is the type's own value.
            CodeExpression Known(string member, bool isService) => NullForgiving(isService ? services[member] : Member(Id(variable), member));
            yield return Var(
                without,
                New(
                    Type(filling.Type),
                    filling.Arguments.Select(a => a.Member is { } member ? a.Type is { } type ? Cast(Type(type), Known(member, a.IsService)) : Known(member, a.IsService) : new CodeLiteral(a.Default)),
                    filling.Required.Select(m => (m.Name, m.IsRead || m.IsService ? Known(m.Name, m.IsService) : NullForgiving(Default)))
                )
            );
        }

        var values = filling.Members.Select(m => (m.Name, Value: m.Service is null ? NullForgiving(Member(Id(without), m.Name)) : services[m.Name])).ToArray();
        if (filling.SupportsWith)
        {
            yield return Statement(Assign(Id(variable), With(Id(variable), values)));
        }
        else
        {
            foreach (var (name, value) in values) yield return Statement(Assign(Member(Id(variable), name), value));
        }
    }
}
