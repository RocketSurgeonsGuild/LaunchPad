using System.Text;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Rocket.Surgery.LaunchPad.Analyzers.Validation.Model;

/// <summary>The rule method of one member, as it is written.</summary>
internal sealed class RuleMethodBuilder(string member, string type, string method)
{
    public const string Runtime = "global::" + ValidationSymbols.RuntimeNamespace;
    public const string Sink = "__sink";

    public string Member { get; } = member;
    public string Type { get; } = type;
    public string Method { get; } = method;
    public StringBuilder Body { get; } = new();

    /// <summary>The statements that find the collections in an item of the member that have rules for each of their items.</summary>
    public StringBuilder Finds { get; } = new();

    public List<string> Manifest { get; } = [];
    public bool IsAsync { get; set; }

    /// <summary>Whether a rule reads the value that has the member, and not only the member.</summary>
    public bool ReadsValue { get; set; } = member.Length == 0;

    public NestedModel? Nested { get; set; }

    /// <summary>How many local functions the method has.</summary>
    public int Functions { get; set; }

    public void Line(string text) => Body.Append(text).Append('\n');

    /// <summary>Starts a loop over a collection, whose number is in the names of its variables.</summary>
    public void StartLoop(string indent, string collection, string member, string number)
    {
        Line(indent + "if (" + collection + " is { } __items" + number + ")");
        Line(indent + "{");
        Line(indent + "    var __path" + number + " = " + Sink + ".Enter(" + ValidationSymbols.Literal(member) + ");");
        Line(indent + "    var __index" + number + " = 0;");
        Line(indent + "    foreach (var __item" + number + " in __items" + number + ")");
        Line(indent + "    {");
        Line(indent + "        if (" + Sink + ".IsDone) break;");
        Line(indent + "        var __itemPath" + number + " = " + Sink + ".Enter(__index" + number + ");");
    }

    public void EndLoop(string indent, string number)
    {
        Line(indent + "        " + Sink + ".Leave(__itemPath" + number + ");");
        Line(indent + "        __index" + number + "++;");
        Line(indent + "    }");
        Line(indent + "");
        Line(indent + "    " + Sink + ".Leave(__path" + number + ");");
        Line(indent + "}");
        Line("");
    }
}

/// <summary>A condition a group of rules is under: <c>v.When(x => ..., v => { ... })</c>.</summary>
internal sealed record RuleCondition(ExpressionSyntax Expression, bool Negate, string Instance);

/// <summary>Where a statement is read.</summary>
/// <param name="Builder">The builder's name.</param>
/// <param name="Instance">The value its lambdas are about.</param>
/// <param name="Conditions">The conditions of the groups it is in.</param>
/// <param name="Into">Inside EnsureEach, the method being written.</param>
/// <param name="Indent">How far that method is indented there.</param>
/// <param name="Finds">Inside EnsureEach, what finds the collections of an item for a form.</param>
internal sealed record RuleScope(string Builder, string Instance, IReadOnlyList<RuleCondition> Conditions, RuleMethodBuilder? Into, string Indent, StringBuilder? Finds = null)
{
    /// <summary>Has a form find a collection of the item, as it has an input for each of its items.</summary>
    /// <param name="member">The collection; empty for the item itself.</param>
    /// <param name="inItem">The statements that find the collections in an item of it.</param>
    public void FindItems(string member, string inItem)
    {
        if (Finds is null || member.Length == 0) return;
        var items = "fields.Add(" + ValidationSymbols.Literal(member) + ", " + Instance + "." + Identifiers.Escape(member);
        Finds.Append(inItem.Length == 0 ? items + "); " : items + ", static (__item, fields) => { " + inItem + "}); ");
    }

    /// <summary>How a member is read there; an empty name is the whole value.</summary>
    public string ValueOf(string member) =>
        Into is null ? member.Length == 0 ? "__instance" : "__value" : member.Length == 0 ? Instance : Instance + "." + Identifiers.Escape(member);
}
