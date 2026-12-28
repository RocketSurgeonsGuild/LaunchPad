using System.Globalization;

namespace Rocket.Surgery.LaunchPad.Patterns;

/// <summary>A part of a regular expression, as <see cref="PatternParser" /> reads it.</summary>
internal abstract class PatternNode
{
    /// <summary>The part that contains it; null for the whole expression.</summary>
    public PatternNode? Parent { get; set; }

    /// <summary>The parts it contains.</summary>
    public virtual IReadOnlyList<PatternNode> Children => [];
}

/// <summary>Parts one after the other.</summary>
internal sealed class SequenceNode(IReadOnlyList<PatternNode> parts) : PatternNode
{
    public override IReadOnlyList<PatternNode> Children { get; } = parts;
}

/// <summary>Alternatives, <c>a|b</c>.</summary>
internal sealed class AlternationNode(IReadOnlyList<PatternNode> branches) : PatternNode
{
    public override IReadOnlyList<PatternNode> Children { get; } = branches;
}

internal enum GroupKind
{
    Capture,
    NonCapture,
    Lookahead,
    NegativeLookahead,
    Lookbehind,
    NegativeLookbehind,
}

/// <summary>A group: a capture, or one that captures nothing.</summary>
internal sealed class GroupNode(GroupKind kind, string? name) : PatternNode
{
    public GroupKind Kind { get; } = kind;
    public string? Name { get; } = name;

    /// <summary>Its number in ECMA-262, which counts every capture in the order they open.</summary>
    public int PublishedNumber { get; init; }

    /// <summary>Its number in .NET, which counts the captures without a name first; 0 when it has a name or captures nothing.</summary>
    public int Number { get; init; }

    /// <summary>Whether it is a capture in .NET: one without a name is not with ExplicitCapture.</summary>
    public bool Captures { get; init; }

    public PatternNode Body { get; set; } = null!;
    public override IReadOnlyList<PatternNode> Children => [Body];
}

/// <summary>A part that is repeated.</summary>
internal sealed class RepeatNode(PatternNode body, int minimum, int? maximum, string text) : PatternNode
{
    public PatternNode Body { get; } = body;
    public int Minimum { get; } = minimum;

    /// <summary>The most times; null when there is no limit.</summary>
    public int? Maximum { get; } = maximum;

    /// <summary>The quantifier as it is written.</summary>
    public string Text { get; } = text;

    public override IReadOnlyList<PatternNode> Children => [Body];
}

/// <summary>A part that matches a position: an anchor or a word boundary.</summary>
internal sealed class PositionNode(string source, string published, string @checked) : PatternNode
{
    public string Source { get; } = source;
    public string Published { get; } = published;
    public string Checked { get; } = @checked;
}

/// <summary>A reference to what a group captured.</summary>
internal sealed class ReferenceNode(string source, GroupNode group) : PatternNode
{
    public string Source { get; } = source;
    public GroupNode Group { get; } = group;

    /// <summary>Whether the group may not have captured anything: the reference matches nothing in ECMA-262, and fails in .NET.</summary>
    public bool IsConditional { get; set; }
}

/// <summary>A part that matches one character: the character itself, <c>.</c>, <c>\d</c> or a class.</summary>
internal sealed class CharacterNode(string source, bool isNegated, IReadOnlyList<CharacterItem> items) : PatternNode
{
    // The halves of a character outside the Basic Multilingual Plane, as .NET sees it.
    private const string Halves = @"\uD800-\uDFFF";
    private const string Pair = @"[\uD800-\uDBFF][\uDC00-\uDFFF]";

    /// <summary>How it is written in the .NET expression.</summary>
    public string Source { get; } = source;

    public bool IsNegated { get; } = isNegated;
    public IReadOnlyList<CharacterItem> Items { get; } = items;

    /// <summary>How it is written in the ECMA-262 expression.</summary>
    public string Published { get; init; } = source;

    /// <summary>Whether it is one character that is written as itself, not a class.</summary>
    public bool IsLiteral { get; init; }

    /// <summary>Whether it matches every character outside the Basic Multilingual Plane, but the ones it names.</summary>
    public bool MatchesPairs => IsNegated != Items.Any(static z => z.MatchesPairs);

    /// <summary>
    ///     The .NET expression that matches the characters the published one matches. A character outside the Basic Multilingual Plane is one
    ///     character in ECMA-262, and two in .NET.
    /// </summary>
    /// <param name="halves">
    ///     Whether it may match half of such a character: it is repeated without a limit where nothing beside it can match the other half, so
    ///     the class alone matches the same text.
    /// </param>
    public string Checked(bool halves)
    {
        if (IsLiteral) return Source;
        var pairs = Items.Where(static z => z.Low > char.MaxValue).Select(static z => z.Checked).ToArray();
        var single = Items.Where(static z => z.Low <= char.MaxValue).ToArray();
        var text = string.Concat(single.Select(static z => z.Checked));
        if (pairs.Length == 0 && MatchesPairs && halves && IsNegated) return Same(single) ? Source : "[^" + text + "]";
        // A category, and a range over them, can match half of a character.
        var hasHalves = !IsNegated && single.Any(static z => z.MatchesHalves);
        var category = single.Any(static z => z.Category is { });
        if (IsNegated)
        {
            text = category ? "[^" + text + "-[" + Halves + "]]" : "[^" + text + Halves + "]";
        }
        else if (pairs.Length == 0 && !MatchesPairs && !hasHalves)
        {
            return Same(single) ? Source : "[" + text + "]";
        }
        else if (text.Length > 0)
        {
            text = "[" + text + ( hasHalves ? "-[" + Halves + "]" : "" ) + "]";
        }

        var others = MatchesPairs switch
        {
            true when pairs.Length > 0 && IsNegated => "(?!" + string.Join("|", pairs) + ")" + Pair,
            true => Pair,
            false when !IsNegated => string.Join("|", pairs),
            false => "",
        };
        return others.Length == 0 ? text : text.Length == 0 ? "(?:" + others + ")" : "(?:" + text + "|" + others + ")";
    }

    // Whether the .NET expression can keep it as it was written: not a shorthand, nor '.', which matches a carriage return there.
    private bool Same(IEnumerable<CharacterItem> items) => Source[0] == '[' && items.All(static z => z.IsSame) || Source[0] == '\\' && Items is [{ Category: { }, IsSame: true }];

    /// <summary>Whether it matches <paramref name="character" />, a character of the Basic Multilingual Plane, in ECMA-262.</summary>
    public bool Matches(char character) => IsNegated != Items.Any(z => z.Matches(character));

    /// <summary>Whether RegexOptions.IgnoreCase changes what it matches.</summary>
    public bool HasCase => Items.Any(static z => z.HasCase);
}

/// <summary>What a character class lists: a character or a range of them, a shorthand (<c>\d</c>) or a category (<c>\p{L}</c>).</summary>
internal sealed class CharacterItem
{
    // The characters of \d, \w and \s in ECMA-262, and the rest of the Basic Multilingual Plane without the halves of other characters.
    private const string Digits = "0-9";
    private const string NotDigits = @"\0-/:-\uD7FF\uE000-\uFFFF";
    public const string Word = "a-zA-Z0-9_";
    private const string NotWord = @"\0-/:-@\[-\^`{-\uD7FF\uE000-\uFFFF";
    private const string Space = @"\t-\r \u00A0\u1680\u2000-\u200A\u2028\u2029\u202F\u205F\u3000\uFEFF";
    private const string NotSpace = @"\0-\x08\x0E-\x1F!-\x9F\u00A1-\u167F\u1681-\u1FFF\u200B-\u2027\u202A-\u202E\u2030-\u205E\u2060-\u2FFF\u3001-\uD7FF\uE000-\uFEFE\uFF00-\uFFFF";

    private static readonly string[] Categories =
    [
        "Lu", "Ll", "Lt", "Lm", "Lo", "Mn", "Mc", "Me", "Nd", "Nl", "No", "Zs", "Zl", "Zp", "Cc", "Cf", "Cs", "Co", "Pc", "Pd", "Ps", "Pe", "Pi", "Pf", "Po",
        "Sm", "Sc", "Sk", "So", "Cn",
    ];

    /// <summary>The first and the last character of the range, the same for one character; -1 for a shorthand or a category.</summary>
    public int Low { get; private init; } = -1;

    public int High { get; private init; } = -1;

    /// <summary>The letter of a shorthand, d, w or s, in lower case.</summary>
    private char Shorthand { get; init; }

    /// <summary>The name of a category.</summary>
    public string? Category { get; private init; }

    private bool IsNegated { get; init; }

    /// <summary>How it is written in the class of the published expression.</summary>
    public string Published { get; private init; } = "";

    /// <summary>How it is written in the class of the .NET expression that matches the same.</summary>
    public string Checked { get; private init; } = "";

    /// <summary>Whether the .NET expression can keep it as it was written.</summary>
    public bool IsSame => Shorthand == default && !MatchesHalves;

    /// <summary>Whether it is a hyphen written as itself.</summary>
    public bool IsHyphen { get; private init; }

    /// <summary>Whether it matches the characters outside the Basic Multilingual Plane.</summary>
    /// <remarks>
    ///     A category (<c>\p{L}</c>) has characters there too, which .NET can't tell apart: it is read as having none, so the characters outside
    ///     the plane are the only ones LaunchPad and the published expression can disagree on.
    /// </remarks>
    public bool MatchesPairs => IsNegated;

    /// <summary>Whether it matches the halves of those characters in .NET.</summary>
    public bool MatchesHalves => Category is { } category ? IsNegated != category is "C" or "Cs" : Low <= 0xD7FF && High >= 0xE000;

    public bool HasCase
    {
        get
        {
            if (Category is { }) return Category is "Lu" or "Ll" or "Lt";
            for (var i = Low; i >= 0 && i <= High && i <= char.MaxValue; i++)
            {
                if (char.ToLowerInvariant((char)i) != i || char.ToUpperInvariant((char)i) != i) return true;
            }

            return false;
        }
    }

    public static CharacterItem Range(int low, int high, string published, string @checked, bool isHyphen = false) =>
        new() { Low = low, High = high, Published = published, Checked = @checked, IsHyphen = isHyphen };

    public static CharacterItem OfShorthand(char letter) =>
        new()
        {
            Shorthand = char.ToLowerInvariant(letter),
            IsNegated = char.IsUpper(letter),
            Published = @"\" + letter,
            Checked = letter switch { 'd' => Digits, 'D' => NotDigits, 'w' => Word, 'W' => NotWord, 's' => Space, _ => NotSpace },
        };

    public static CharacterItem OfCategory(string name, bool isNegated)
    {
        var text = ( isNegated ? @"\P{" : @"\p{" ) + name + "}";
        return new() { Category = name, IsNegated = isNegated, Published = text, Checked = text };
    }

    public bool Matches(char character)
    {
        var matches = Shorthand switch
        {
            'd' => character is >= '0' and <= '9',
            'w' => IsWord(character),
            's' => character is >= '\t' and <= '\r' or '\u2028' or '\u2029' or '\uFEFF' || CharUnicodeInfo.GetUnicodeCategory(character) == UnicodeCategory.SpaceSeparator,
            _ when Category is { } => Categories[(int)CharUnicodeInfo.GetUnicodeCategory(character)].StartsWith(Category, StringComparison.Ordinal),
            _ => Low <= character && character <= High,
        };
        return IsNegated != matches;
    }

    private static bool IsWord(char character) => character is >= 'a' and <= 'z' or >= 'A' and <= 'Z' or >= '0' and <= '9' or '_';
}
