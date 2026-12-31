using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;
using Rocket.Surgery.LaunchPad.Patterns;

namespace Rocket.Surgery.LaunchPad.Primitives.Analyzers.Model;

/// <summary>
///     Looks for a value that a <c>[GeneratedRegex]</c> and the pattern a schema states for it disagree on. The generator can't change what the
///     regular expression generator builds, so the application has to; and an expression is reported only for a value that shows it, as most
///     that are written differently (<c>^[A-Z].*</c>) still accept the same values.
/// </summary>
/// <remarks>
///     It makes values from the parts of the expression, each as short as it can be or as long as its quantifiers allow, and puts in every place
///     the characters .NET and ECMA-262 treat differently.
/// </remarks>
internal static class PatternDisagreement
{
    private const int MaximumValues = 4000;
    private const int MaximumRepeats = 100;
    // The first match can take this long on a busy machine, so a value whose match does is left out.
    private static readonly TimeSpan Timeout = TimeSpan.FromMilliseconds(250);

    // An expression that is slow for every value would take minutes, in an editor too.
    private static readonly TimeSpan MaximumTime = TimeSpan.FromSeconds(2);

    // A line feed, a carriage return, a line separator, U+0085 (white space in .NET only), U+FEFF (in ECMA-262 only), a digit and a letter
    // that aren't ASCII, and a character outside the Basic Multilingual Plane.
    private static readonly string[] Probes = ["\n", "\r", "\u2028", "\u0085", "\uFEFF", "\u0661", "\u00E9", "\U0001F600"];

    /// <summary>A value the two disagree on, and whether .NET is the one that accepts it. The value is null when none could be made.</summary>
    internal readonly record struct Result(string? Value, bool IsAccepted);

    /// <summary>Compares an expression with its published pattern.</summary>
    /// <param name="pattern">The .NET expression.</param>
    /// <param name="options">Its options.</param>
    /// <param name="published">What <see cref="PublishedPattern.Read" /> says of it, with a text.</param>
    /// <param name="isPossible">Whether the domain primitive ever checks the value: false for one its normalizations change.</param>
    /// <returns>The disagreement; null when the two agree, or when matching takes too long to tell.</returns>
    public static Result? Find(string pattern, RegexOptions options, PublishedPattern published, Func<string, bool> isPossible)
    {
        if (published.Root is not { } root || pattern == published.Checked) return null;
        Regex written, meant;
        try
        {
            written = new(pattern, options & ~RegexOptions.Compiled, Timeout);
            meant = new(published.Checked, published.Options & ~RegexOptions.Compiled, Timeout);
        }
        catch (ArgumentException)
        {
            // An option this runtime doesn't have (NonBacktracking on the .NET Framework): nothing to compare with.
            return null;
        }

        var isMatched = false;
        var isCutShort = false;
        var time = Stopwatch.StartNew();
        var tried = new HashSet<string>(StringComparer.Ordinal);
        foreach (var value in Values(root))
        {
            if (tried.Count >= MaximumValues) break;
            if (time.Elapsed > MaximumTime)
            {
                isCutShort = true;
                break;
            }

            if (!tried.Add(value)) continue;
            try
            {
                // A normalization is an expression with a timeout too.
                if (!isPossible(value)) continue;
                var isAccepted = written.IsMatch(value);
                if (isAccepted != meant.IsMatch(value)) return new(value, isAccepted);
                isMatched |= isAccepted;
            }
            catch (RegexMatchTimeoutException)
            {
                isCutShort = true;
            }
        }

        // A value that matches was made, and none disagrees. Without one (a lookahead asks for something these values don't have) nothing is
        // known but that the two are written with parts that mean different things. Where it took too long that isn't known either, as a
        // value that was left out may have been one that matches: a false report is worse than a missed one.
        return isMatched || isCutShort ? null : new Result(null, false);
    }

    private static IEnumerable<string> Values(PatternNode root)
    {
        var parts = PublishedPattern.Descendants(root).ToArray();
        // Two variants for how often a part is repeated, by two for whether a class gives one character or a different one each time, which is
        // what a lookahead asks for (a digit and an upper case letter somewhere).
        var variants = Math.Min(8, Math.Max(4, parts.Max(static z => z is AlternationNode ? z.Children.Count : 0)));
        foreach (var probe in Probes) yield return probe;
        for (var variant = 0; variant < variants; variant++)
        {
            var value = Write(root, null, "", variant);
            yield return value;
            foreach (var probe in Probes)
            {
                yield return value + probe;
                yield return probe + value;
            }
        }

        foreach (var part in parts)
        {
            if (part is not ( CharacterNode or PositionNode )) continue;
            foreach (var probe in Probes)
            {
                for (var variant = 0; variant < variants; variant++)
                {
                    var value = Write(root, part, probe, variant);
                    yield return value;
                    // What ends the value where the part is in an alternative.
                    if (part is PositionNode) yield return value + probe;
                }
            }
        }
    }

    // A value for the expression, with the probe where the target is: in place of a character, or at a position.
    private static string Write(PatternNode root, PatternNode? target, string probe, int variant)
    {
        var path = new HashSet<PatternNode>();
        for (var node = target; node is { }; node = node.Parent) path.Add(node);
        var text = new StringBuilder();
        var captured = new Dictionary<GroupNode, string>();
        Write(root);
        return text.ToString();

        void Write(PatternNode node)
        {
            switch (node)
            {
                case SequenceNode:
                    foreach (var child in node.Children) Write(child);
                    break;
                case AlternationNode:
                    Write(node.Children.FirstOrDefault(path.Contains) ?? node.Children[variant % node.Children.Count]);
                    break;
                case GroupNode { Kind: GroupKind.Capture or GroupKind.NonCapture } group:
                    var start = text.Length;
                    Write(group.Body);
                    captured[group] = text.ToString(start, text.Length - start);
                    break;
                case RepeatNode repeat:
                    // Once or as few times as it can; then as many as it can, or once more.
                    var fewest = Math.Max(repeat.Minimum, path.Contains(repeat) || variant % 2 == 1 ? 1 : 0);
                    var most = repeat.Maximum is { } maximum && maximum <= MaximumRepeats ? maximum : fewest + 1;
                    var times = Math.Min(MaximumRepeats, variant % 2 == 0 ? fewest : Math.Max(fewest, most));
                    for (var i = 0; i < times && text.Length < 4096; i++) Write(repeat.Body);
                    break;
                case ReferenceNode reference:
                    if (captured.TryGetValue(reference.Group, out var value)) text.Append(value);
                    break;
                case PositionNode when node == target:
                    text.Append(probe);
                    break;
                case CharacterNode character:
                    if (node == target) text.Append(probe);
                    else if (character.IsLiteral) text.Append(char.ConvertFromUtf32(character.Items[0].Low));
                    else if (Example(character, variant % 4 > 1 ? text.Length : 0) is { } example) text.Append(example);
                    break;
                default:
                    break;
            }
        }
    }

    // A character it matches, looked for from a place in the common ones.
    private static char? Example(CharacterNode character, int start)
    {
        const string common = "a1B-2c_D3@e4F.5!g6H 7#i8J+9k0$";
        for (var i = 0; i < common.Length; i++)
        {
            var candidate = common[( start + i ) % common.Length];
            if (character.Matches(candidate)) return candidate;
        }

        foreach (var item in character.Items)
        {
            if (item.Low is >= 0 and <= char.MaxValue && character.Matches((char)item.Low)) return (char)item.Low;
        }

        for (var i = 1; i < 0xD800; i++)
        {
            if (character.Matches((char)i)) return (char)i;
        }

        return null;
    }
}
