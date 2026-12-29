using System.Text;
using System.Text.RegularExpressions;

// Compiled into Rocket.Surgery.LaunchPad.Analyzers and Rocket.Surgery.LaunchPad.Primitives.Analyzers, so a pattern means the same on a member
// with a validation rule and on a domain primitive. No Roslyn types.
namespace Rocket.Surgery.LaunchPad.Patterns;

/// <summary>
///     What a .NET regular expression an application writes says in a schema, and how LaunchPad checks a value to agree with it. JSON Schema
///     reads a pattern as an ECMA-262 expression with the "u" flag, where <c>\d</c> is 0 to 9, <c>$</c> is the end of the value and nothing else,
///     and a character is a whole one, not a UTF-16 code unit.
/// </summary>
/// <remarks>
///     <c>RegexOptions.ECMAScript</c> doesn't do this: it changes <c>\d</c>, <c>\w</c> and <c>\b</c>, but <c>$</c> still matches before a line
///     feed that ends the value, <c>.</c> matches a carriage return, <c>\s</c> leaves out the no-break space, and it accepts syntax ECMA-262 doesn't
///     have.
/// </remarks>
internal sealed class PublishedPattern
{
    // The options that don't change what an expression matches.
    private const RegexOptions Neutral = RegexOptions.Compiled | RegexOptions.RightToLeft | RegexOptions.CultureInvariant | (RegexOptions)NonBacktracking;

    // RegexOptions.NonBacktracking, which .NET Standard 2.0 doesn't have: the .NET Framework an IDE may run the analyzers on rejects it.
    private const int NonBacktracking = 1024;
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(1);

    private PublishedPattern(string? text, string @checked, RegexOptions options, string? problem, PatternNode? root)
    {
        Text = text;
        Checked = @checked;
        Options = options;
        Problem = problem;
        Root = root;
    }

    /// <summary>The ECMA-262 expression a schema states; null when there is none, so the schema says nothing about the pattern.</summary>
    public string? Text { get; }

    /// <summary>The .NET expression that matches what <see cref="Text" /> matches; the expression as it was written when that is null.</summary>
    public string Checked { get; }

    /// <summary>The options <see cref="Checked" /> is built with.</summary>
    public RegexOptions Options { get; }

    /// <summary>Why <see cref="Text" /> is null, as a clause; null too when the expression is not a valid .NET one.</summary>
    public string? Problem { get; }

    /// <summary>The parts of the expression; null when <see cref="Text" /> is.</summary>
    public PatternNode? Root { get; }

    /// <summary>Reads an expression.</summary>
    /// <param name="pattern">The .NET expression.</param>
    /// <param name="options">Its options.</param>
    public static PublishedPattern Read(string pattern, RegexOptions options = RegexOptions.None)
    {
        Regex regex;
        try
        {
            regex = new(pattern, options & ~(RegexOptions)NonBacktracking & ~RegexOptions.Compiled, Timeout);
        }
        catch (ArgumentException)
        {
            return new(null, pattern, options, null, null);
        }

        var parser = new PatternParser(pattern, options, regex);
        var root = parser.Parse();
        if (parser.Problem is { } problem) return new(null, pattern, options, problem, null);

        var neutral = options & Neutral;
        // A word boundary is written with lookarounds, which NonBacktracking doesn't have.
        if (Descendants(root).Any(static z => z is PositionNode { Checked: ['(', ..] })) neutral &= ~(RegexOptions)NonBacktracking;
        var text = new StringBuilder();
        Publish(text, root);
        var @checked = new StringBuilder();
        Check(@checked, root, parser.HasIgnored);
        return new(text.ToString(), @checked.ToString(), neutral, null, root);
    }

    /// <summary>A part of the expression and everything in it, in the order they are written.</summary>
    public static IEnumerable<PatternNode> Descendants(PatternNode node)
    {
        var pending = new Stack<PatternNode>();
        pending.Push(node);
        while (pending.Count > 0)
        {
            var next = pending.Pop();
            yield return next;
            for (var i = next.Children.Count - 1; i >= 0; i--) pending.Push(next.Children[i]);
        }
    }

    private static void Publish(StringBuilder text, PatternNode node)
    {
        switch (node)
        {
            case SequenceNode:
                Sequence(text, node.Children.Select(static z => Write(z, Publish)), node.Children);
                break;
            case AlternationNode:
                Alternatives(text, node, Publish);
                break;
            case GroupNode group:
                text.Append('(').Append(group is { Kind: GroupKind.Capture, Name: { } name } ? $"?<{name}>" : Prefix(group.Kind));
                Publish(text, group.Body);
                text.Append(')');
                break;
            case RepeatNode repeat:
                Publish(text, repeat.Body);
                text.Append(repeat.Text);
                break;
            case PositionNode position:
                text.Append(position.Published);
                break;
            case ReferenceNode { Group: var target }:
                text.Append(target.Name is { } named ? $@"\k<{named}>" : @"\" + target.PublishedNumber);
                break;
            case CharacterNode character:
                text.Append(character.Published);
                break;
            default:
                break;
        }
    }

    // escapeBraces: something between the characters was left out, so a brace could become a quantifier.
    private static void Check(StringBuilder text, PatternNode node, bool escapeBraces)
    {
        void Child(StringBuilder into, PatternNode child) => Check(into, child, escapeBraces);

        switch (node)
        {
            case SequenceNode:
                Sequence(text, node.Children.Select(z => Write(z, Child)), node.Children);
                break;
            case AlternationNode:
                Alternatives(text, node, Child);
                break;
            case GroupNode group:
                text.Append('(');
                // With ExplicitCapture, which is no longer an option, a group without a name captures nothing.
                if (group is { Kind: GroupKind.Capture, Name: { } name }) text.Append("?<").Append(name).Append('>');
                else text.Append(group is { Kind: GroupKind.Capture, Captures: false } ? "?:" : Prefix(group.Kind));
                Child(text, group.Body);
                text.Append(')');
                break;
            case RepeatNode { Body: CharacterNode { IsLiteral: true, Items: [{ Low: > char.MaxValue }] } pair } repeat:
                text.Append("(?:").Append(pair.Source).Append(')').Append(repeat.Text);
                break;
            case RepeatNode { Body: CharacterNode body } repeat:
                text.Append(body.Checked(CanMatchHalves(repeat))).Append(repeat.Text);
                break;
            case RepeatNode repeat:
                Child(text, repeat.Body);
                text.Append(repeat.Text);
                break;
            case PositionNode position:
                text.Append(position.Checked);
                break;
            case ReferenceNode { IsConditional: true } reference:
                text.Append("(?(").Append(reference.Group.Name ?? reference.Group.Number.ToString()).Append(')').Append(reference.Source).Append(')');
                break;
            case ReferenceNode reference:
                text.Append(reference.Source);
                break;
            case CharacterNode { Source: "{" } when escapeBraces:
                text.Append(@"\{");
                break;
            case CharacterNode character:
                text.Append(character.Checked(false));
                break;
            default:
                break;
        }
    }

    // A class repeated without a limit matches whole characters outside the Basic Multilingual Plane when it matches their halves, unless a
    // part beside it could match the other half: true only where the parts beside it are ones that can't.
    private static bool CanMatchHalves(RepeatNode repeat)
    {
        if (repeat is not { Minimum: 0 or 1, Maximum: null, Parent: SequenceNode { Parent: null or AlternationNode { Parent: null } } sequence }) return false;
        var index = 0;
        while (sequence.Children[index] != repeat) index++;
        return ( index == 0 || IsSingle(sequence.Children[index - 1]) ) && ( index == sequence.Children.Count - 1 || IsSingle(sequence.Children[index + 1]) );

        static bool IsSingle(PatternNode node) =>
            node switch
            {
                PositionNode { Source: not @"\B" } => true,
                CharacterNode { MatchesPairs: false } => true,
                RepeatNode { Body: CharacterNode { MatchesPairs: false }, Minimum: > 0 } => true,
                _ => false,
            };
    }

    private static string Write(PatternNode node, Action<StringBuilder, PatternNode> write)
    {
        var text = new StringBuilder();
        write(text, node);
        return text.ToString();
    }

    private static void Alternatives(StringBuilder text, PatternNode node, Action<StringBuilder, PatternNode> write)
    {
        for (var i = 0; i < node.Children.Count; i++)
        {
            if (i > 0) text.Append('|');
            write(text, node.Children[i]);
        }
    }

    // A digit after a reference by number would be read as part of the number.
    private static void Sequence(StringBuilder text, IEnumerable<string> parts, IReadOnlyList<PatternNode> nodes)
    {
        var i = 0;
        string? reference = null;
        foreach (var part in parts)
        {
            if (reference is { }) text.Append(part is [>= '0' and <= '9', ..] ? $"(?:{reference})" : reference);
            reference = nodes[i++] is ReferenceNode ? part : null;
            if (reference is null) text.Append(part);
        }

        text.Append(reference);
    }

    private static string Prefix(GroupKind kind) =>
        kind switch
        {
            GroupKind.NonCapture => "?:",
            GroupKind.Lookahead => "?=",
            GroupKind.NegativeLookahead => "?!",
            GroupKind.Lookbehind => "?<=",
            GroupKind.NegativeLookbehind => "?<!",
            GroupKind.Capture or _ => "",
        };
}
