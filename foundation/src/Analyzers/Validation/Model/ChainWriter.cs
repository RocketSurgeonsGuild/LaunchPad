namespace Rocket.Surgery.LaunchPad.Analyzers.Validation.Model;

/// <summary>Writes a chain that was read: its part of the rule manifest, and its checks in the rule method of its member.</summary>
internal sealed class ChainWriter(FunctionContext context, RuleScope scope, RuleMethodBuilder into, RuleChain chain)
{
    // A rule in EnsureEach may be about a member of an item.
    private bool IsAboutItems => chain.Collection is { } || scope.Into is { };

    /// <summary>The manifest says what a rule is about and whether it always holds: a schema states only the rules that do.</summary>
    public void WriteManifest()
    {
        foreach (var rule in chain.Rules)
        {
            var always = AlwaysHolds(rule);
            if (always && rule.NotPublished is { } pattern)
                context.Report(Diagnostics.PatternNotPublished, pattern.Expression, pattern.Pattern, chain.Member.Length > 0 ? chain.Member : into.Method, pattern.Problem);
            into.Manifest.Add(( IsAboutItems ? "each " : "" ) + ( always ? "" : "when " ) + rule.Manifest);
        }
    }

    // A rule about a member of an item is not about the item: nothing that describes the collection can state it.
    private bool AlwaysHolds(ChainRule rule) =>
        rule.Conditions.Count == 0 && scope.Conditions.Count == 0 && rule.Severity == "Error" && ( scope.Into is null || chain.Member.Length == 0 );

    public void WriteChecks()
    {
        if (chain.Rules.Count == 0) return;

        // The conditions of the groups the chain is in: each is a local function of this chain.
        string[] grouped = [.. scope.Conditions.Select(z => ( z.Negate ? "!" : "" ) + context.Invoke(into, chain.Functions, z.Expression, z.Instance))];
        if (chain.Collection is { } collection)
        {
            into.StartLoop(scope.Indent, collection, chain.Member, chain.Number);
            WriteBlock(grouped, scope.Indent + "        ");
            into.EndLoop(scope.Indent, chain.Number);
        }
        else
        {
            WriteBlock(grouped, scope.Indent);
            into.Line("");
        }
    }

    private void WriteBlock(string[] grouped, string indent)
    {
        into.Line(indent + "{");
        if (chain.StopsOnFailure) into.Line(indent + "    var __start = " + RuleMethodBuilder.Sink + ".Count;");
        foreach (var function in chain.Functions)
        {
            WriteFunction(function, indent);
        }

        foreach (var rule in chain.Rules)
        {
            WriteRule(rule, grouped, indent);
        }

        into.Line(indent + "}");
    }

    // Only the first line is indented: the others are copied from the source, where they have an indentation of their own.
    private void WriteFunction(string function, string indent)
    {
        var lines = function.Split('\n');
        into.Line(indent + "    " + lines[0]);
        foreach (var line in lines.Skip(1))
        {
            into.Line(line.TrimEnd('\r'));
        }
    }

    private void WriteRule(ChainRule rule, string[] grouped, string indent)
    {
        string[] conditions = [
            .. chain.StopsOnFailure ? [RuleMethodBuilder.Sink + ".Count == __start"] : Array.Empty<string>(),
            .. grouped,
            .. rule.Conditions,
            rule.IsAsync ? "!( " + rule.Check + " )" : "!" + rule.Check,
        ];
        string[] arguments = [
            ValidationSymbols.Literal(chain.Collection is { } ? "" : chain.Member),
            ValidationSymbols.Literal(rule.Code),
            ValidationSymbols.Literal(rule.Message),
            RuleMethodBuilder.Runtime + ".ValidationSeverity." + rule.Severity,
            Argument("Name", ValidationSymbols.Literal(chain.DisplayName)),
            Argument("Value", chain.Value),
            .. rule.Placeholders.Select(static z => Argument(z.Name, z.Expression)),
        ];
        into.Line(indent + "    if (" + string.Join(" && ", conditions) + ")");
        into.Line(indent + "    {");
        into.Line(indent + "        " + RuleMethodBuilder.Sink + ".Add(" + string.Join(", ", arguments) + ");");
        into.Line(indent + "    }");
    }

    private static string Argument(string name, string expression) => RuleMethodBuilder.Runtime + ".ValidationSink.Argument(" + ValidationSymbols.Literal(name) + ", " + expression + ")";
}
