using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Rocket.Surgery.LaunchPad.Patterns;

/// <summary>
///     Reads a .NET regular expression that is known to compile, and stops at the first thing ECMA-262 can't say (<see cref="Problem" />). It
///     reads the syntax as .NET's own parser does.
/// </summary>
internal sealed class PatternParser(string pattern, RegexOptions options, Regex regex)
{
    private const int MaximumDepth = 200;
    private const string SyntaxCharacters = @"^$\.*+?()[]{}|/";
    private readonly List<GroupNode> _groups = [];
    private readonly bool _ignoresWhitespace = Has(options, RegexOptions.IgnorePatternWhitespace);
    private readonly bool _isExplicit = Has(options, RegexOptions.ExplicitCapture);
    private int _position;
    private int _depth;
    private int _unnamed;

    /// <summary>Why the expression can't be written in ECMA-262, as a clause that ends a sentence; null when it can.</summary>
    public string? Problem { get; private set; }

    /// <summary>Whether white space or a comment was left out.</summary>
    public bool HasIgnored { get; private set; }

    public static bool Has(RegexOptions options, RegexOptions option) => ( options & option ) != 0;

    public PatternNode Parse()
    {
        var root = Alternatives();
        if (Problem is null && _position < pattern.Length) Stop($"it has '{pattern[_position]}' where LaunchPad can't read it");
        if (Problem is null) Link(root);
        return root;
    }

    private bool Ended => Problem is { } || _position >= pattern.Length;

    private char Current => _position < pattern.Length ? pattern[_position] : '\0';

    private char Peek(int offset) => _position + offset < pattern.Length ? pattern[_position + offset] : '\0';

    private void Stop(string problem) => Problem ??= problem;

    private void NotInEcma(string what) => Stop($"ECMA-262 has no {what}");

    private void NeedsOption(string option, string what) => Stop($"a published pattern carries no options, and {option} changes what {what} matches");

    private static SequenceNode Nothing { get; } = new([]);

    // White space with IgnorePatternWhitespace, and comments.
    private void Skip()
    {
        while (!Ended)
        {
            if (_ignoresWhitespace && Current is ' ' or ( >= '\t' and <= '\r' ))
            {
                _position++;
            }
            else if (_ignoresWhitespace && Current == '#')
            {
                while (_position < pattern.Length && Current != '\n') _position++;
            }
            else if (Current == '(' && Peek(1) == '?' && Peek(2) == '#')
            {
                var end = pattern.IndexOf(')', _position);
                _position = end < 0 ? pattern.Length : end + 1;
            }
            else
            {
                return;
            }

            HasIgnored = true;
        }
    }

    private PatternNode Alternatives()
    {
        if (++_depth > MaximumDepth)
        {
            Stop("it is nested too deeply for LaunchPad to read");
            return Nothing;
        }

        var branches = new List<PatternNode> { Sequence() };
        while (!Ended && Current == '|')
        {
            _position++;
            branches.Add(Sequence());
        }

        _depth--;
        return branches.Count == 1 ? branches[0] : new AlternationNode(branches);
    }

    private SequenceNode Sequence()
    {
        var parts = new List<PatternNode>();
        while (true)
        {
            Skip();
            if (Ended || Current is '|' or ')') return new(parts);
            var start = _position;
            var part = Part();
            if (Problem is { }) return new(parts);
            var text = pattern[start.._position];
            Skip();
            parts.Add(Repeated(part, text));
        }
    }

    private PatternNode Repeated(PatternNode part, string text)
    {
        if (Ended) return part;
        int minimum;
        int? maximum;
        var start = _position;
        switch (Current)
        {
            case '*':
                (minimum, maximum) = (0, null);
                _position++;
                break;
            case '+':
                (minimum, maximum) = (1, null);
                _position++;
                break;
            case '?':
                (minimum, maximum) = (0, 1);
                _position++;
                break;
            case '{' when QuantifierLength(_position) is var length and > 0:
                var bounds = pattern.Substring(_position + 1, length - 2).Split(',');
                minimum = Number(bounds[0]);
                maximum = bounds.Length == 1 ? minimum : bounds[1].Length == 0 ? null : Number(bounds[1]);
                _position += length;
                break;
            default:
                return part;
        }

        var quantifier = pattern[start.._position];
        Skip();
        if (Current == '?' && _position < pattern.Length)
        {
            _position++;
            quantifier += "?";
        }

        if (part is PositionNode or GroupNode { Kind: not ( GroupKind.Capture or GroupKind.NonCapture ) }) NotInEcma($"repetition of a position ('{text}{quantifier}')");
        return new RepeatNode(part, minimum, maximum, quantifier);
    }

    private static int Number(string digits) => int.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out var value) ? value : int.MaxValue;

    // The length of the {n}, {n,} or {n,m} at a position; 0 when the brace is only a character.
    private int QuantifierLength(int start)
    {
        var i = start + 1;
        while (i < pattern.Length && pattern[i] is >= '0' and <= '9') i++;
        if (i == start + 1) return 0;
        if (i < pattern.Length && pattern[i] == ',')
        {
            i++;
            while (i < pattern.Length && pattern[i] is >= '0' and <= '9') i++;
        }

        return i < pattern.Length && pattern[i] == '}' ? i + 1 - start : 0;
    }

    private PatternNode Part()
    {
        var character = Current;
        switch (character)
        {
            case '^':
                _position++;
                if (Has(options, RegexOptions.Multiline)) NeedsOption("Multiline", "'^'");
                return new PositionNode("^", "^", "^");
            case '$':
                _position++;
                if (Has(options, RegexOptions.Multiline)) NeedsOption("Multiline", "'$'");
                // In .NET it also matches before a line feed that ends the value.
                return new PositionNode("$", "$", @"\z");
            case '.':
                _position++;
                if (Has(options, RegexOptions.Singleline)) NeedsOption("Singleline", "'.'");
                return new CharacterNode(
                    ".",
                    true,
                    [Item('\n', @"\n"), Item('\r', @"\r"), CharacterItem.Range(0x2028, 0x2029, "", @"\u2028\u2029")]
                )
                { Published = "." };
            case '[':
                return Class();
            case '(':
                return Group();
            case '\\':
                return Escape();
            default:
                return Literal(character is '{' or '}' or ']' ? @"\" + character : null);
        }

        static CharacterItem Item(char character, string text) => CharacterItem.Range(character, character, "", text);
    }

    // A character that stands for itself.
    private CharacterNode Literal(string? published)
    {
        var length = IsPair(_position) ? 2 : 1;
        var source = pattern.Substring(_position, length);
        var character = length == 2 ? char.ConvertToUtf32(source, 0) : source[0];
        _position += length;
        return Character(character, source, published ?? source);
    }

    private CharacterNode Character(int character, string source, string published)
    {
        var item = CharacterItem.Range(character, character, published, source);
        if (character is >= 0xD800 and <= 0xDFFF) HalfOfACharacter(source);
        if (Has(options, RegexOptions.IgnoreCase) && item.HasCase) NeedsOption("IgnoreCase", $"'{source}'");
        return new(source, false, [item]) { Published = published, IsLiteral = true };
    }

    private void HalfOfACharacter(string source) => Stop($"'{source}' is half of a character: ECMA-262 matches whole ones");

    private bool IsPair(int position) => position + 1 < pattern.Length && char.IsSurrogatePair(pattern[position], pattern[position + 1]);

    private PatternNode Escape()
    {
        var start = _position;
        var letter = Peek(1);
        switch (letter)
        {
            case 'A':
                _position += 2;
                return new PositionNode(@"\A", "^", @"\A");
            case 'z':
                _position += 2;
                return new PositionNode(@"\z", "$", @"\z");
            case 'Z' or 'G':
                NotInEcma($"'\\{letter}'");
                return Nothing;
            case 'b':
                _position += 2;
                return new PositionNode(@"\b", @"\b", $"(?:(?<=[{CharacterItem.Word}])(?![{CharacterItem.Word}])|(?<![{CharacterItem.Word}])(?=[{CharacterItem.Word}]))");
            case 'B':
                _position += 2;
                return new PositionNode(@"\B", @"\B", $"(?:(?<=[{CharacterItem.Word}])(?=[{CharacterItem.Word}])|(?<![{CharacterItem.Word}])(?![{CharacterItem.Word}]))");
            case 'd' or 'D' or 'w' or 'W' or 's' or 'S':
                _position += 2;
                return new CharacterNode(@"\" + letter, false, [CharacterItem.OfShorthand(letter)]);
            case 'p' or 'P':
                return Category() is { } category ? new CharacterNode(category.Published, false, [category]) : Nothing;
            case 'k':
                var close = Peek(2) == '<' ? '>' : '\'';
                var end = pattern.IndexOf(close, _position + 3);
                var name = end < 0 ? "" : pattern[( _position + 3 )..end];
                _position = end + 1;
                return Reference(name, start);
            case '<' or '\'' when Named(letter == '<' ? '>' : '\''):
                NotInEcma($@"'\{letter}' as a reference to a group: write '\k<name>'");
                return Nothing;
            case >= '1' and <= '9' when ReferenceDigits() is { } digits:
                _position += 1 + digits.Length;
                return Reference(digits, start);
            default:
                var (character, published) = CharacterEscape();
                if (char.IsHighSurrogate((char)character) && character <= char.MaxValue && Low() is { } low)
                {
                    character = char.ConvertToUtf32((char)character, low.Character);
                    published += low.Published;
                }

                return Character(character, pattern[start.._position], published);
        }
    }

    // Whether the text in quotes after the backslash names a group.
    private bool Named(char close)
    {
        var end = pattern.IndexOf(close, _position + 2);
        return end > 0 && regex.GroupNumberFromName(pattern[( _position + 2 )..end]) > 0;
    }

    // The digits that name a group by its number: all of them, or with RegexOptions.ECMAScript as many as name one.
    private string? ReferenceDigits()
    {
        var end = _position + 1;
        while (end < pattern.Length && pattern[end] is >= '0' and <= '9') end++;
        for (; end > _position + 1; end--)
        {
            var digits = pattern[( _position + 1 )..end];
            if (regex.GetGroupNumbers().Contains(Number(digits))) return digits;
            if (!Has(options, RegexOptions.ECMAScript)) return null;
        }

        return null;
    }

    private PatternNode Reference(string name, int start)
    {
        var source = pattern[start.._position];
        var group = _groups.Find(z => z.Captures && ( z.Name is { } named ? named == name || regex.GroupNumberFromName(named) == Number(name) : z.Number == Number(name) ));
        if (group is null)
        {
            Stop($"'{source}' refers to a group that comes after it, which matches nothing in ECMA-262");
            return Nothing;
        }

        if (Has(options, RegexOptions.IgnoreCase)) NeedsOption("IgnoreCase", $"'{source}'");
        return new ReferenceNode(source, group);
    }

    // \p{L}: the general categories have the same names, and the rest are .NET's names of Unicode blocks.
    private CharacterItem? Category()
    {
        var end = pattern.IndexOf('}', _position);
        var source = pattern[_position..( end + 1 )];
        var name = source[3..^1];
        if (name.Length > 2)
        {
            NotInEcma($"Unicode blocks ('{source}'): write the range of characters");
            return null;
        }

        _position = end + 1;
        var category = CharacterItem.OfCategory(name, source[1] == 'P');
        if (Has(options, RegexOptions.IgnoreCase) && category.HasCase) NeedsOption("IgnoreCase", $"'{source}'");
        return category;
    }

    // An escape that is one character, in and out of a class, with how ECMA-262 writes it.
    private (int Character, string Published) CharacterEscape()
    {
        var start = _position;
        var letter = Peek(1);
        _position += 2;
        switch (letter)
        {
            case 't':
                return ('\t', @"\t");
            case 'n':
                return ('\n', @"\n");
            case 'r':
                return ('\r', @"\r");
            case 'f':
                return ('\f', @"\f");
            case 'v':
                return ('\v', @"\v");
            case 'a':
                return (7, @"\x07");
            case 'e':
                return (27, @"\x1B");
            case 'b':
                return (8, @"\x08");
            case 'x' or 'u':
                var length = letter == 'x' ? 2 : 4;
                var digits = pattern.Substring(_position, length);
                _position += length;
                return (int.Parse(digits, NumberStyles.HexNumber, CultureInfo.InvariantCulture), pattern[start.._position]);
            case 'c':
                var control = char.ToUpperInvariant(Current) - '@';
                _position++;
                return (control, Hexadecimal(control));
            case >= '0' and <= '7':
                var octal = letter - '0';
                for (var i = 1; i < 3 && Current is >= '0' and <= '7' && !( Has(options, RegexOptions.ECMAScript) && octal >= 0x20 ); i++)
                {
                    octal = octal * 8 + ( Current - '0' );
                    _position++;
                }

                octal &= 0xFF;
                return (octal, Hexadecimal(octal));
            default:
                // Only the characters of the syntax can be escaped in ECMA-262.
                return (letter, SyntaxCharacters.IndexOf(letter) >= 0 ? @"\" + letter : letter.ToString());
        }
    }

    // The second half of a character whose first half was just read as an escape.
    private (char Character, string Published)? Low()
    {
        if (_position >= pattern.Length) return null;
        if (char.IsLowSurrogate(Current)) return (pattern[_position], pattern[_position++].ToString());
        if (Current != '\\' || Peek(1) != 'u') return null;
        var start = _position;
        var (character, published) = CharacterEscape();
        if (char.IsLowSurrogate((char)character)) return ((char)character, published);
        _position = start;
        return null;
    }

    private static string Hexadecimal(int character) => @"\x" + character.ToString("X2", CultureInfo.InvariantCulture);

    private PatternNode Group()
    {
        var start = _position;
        _position++;
        if (Current != '?')
        {
            var unnamed = new GroupNode(GroupKind.Capture, null) { PublishedNumber = _groups.Count + 1, Captures = !_isExplicit, Number = _isExplicit ? 0 : ++_unnamed };
            return Body(unnamed);
        }

        _position++;
        GroupKind? kind = (Current, Peek(1)) switch
        {
            (':', _) => GroupKind.NonCapture,
            ('=', _) => GroupKind.Lookahead,
            ('!', _) => GroupKind.NegativeLookahead,
            ('<', '=') => GroupKind.Lookbehind,
            ('<', '!') => GroupKind.NegativeLookbehind,
            _ => null,
        };
        if (kind is { } known)
        {
            _position += known is GroupKind.Lookbehind or GroupKind.NegativeLookbehind ? 2 : 1;
            return Body(new(known, null));
        }

        switch (Current)
        {
            case '>':
                NotInEcma("atomic groups ('(?>')");
                return Nothing;
            case '(':
                NotInEcma("conditional groups ('(?(')");
                return Nothing;
            case '<' or '\'':
                var end = pattern.IndexOf(Current == '<' ? '>' : '\'', _position + 1);
                var name = pattern[( _position + 1 )..end];
                _position = end + 1;
                if (name.IndexOf('-') >= 0) NotInEcma($"balancing groups ('{pattern[start.._position]}')");
                else if (name[0] is >= '0' and <= '9') NotInEcma($"groups with a number for a name ('{pattern[start.._position]}')");
                else if (_groups.Exists(z => z.Name == name)) NotInEcma($"two groups of the same name ('{name}')");
                return Problem is { } ? Nothing : Body(new(GroupKind.Capture, name) { PublishedNumber = _groups.Count + 1, Captures = true });
            default:
                var close = pattern.IndexOfAny([')', ':'], _position);
                NotInEcma($"options in a pattern ('{pattern[start..( close + 1 )]}')");
                return Nothing;
        }
    }

    private GroupNode Body(GroupNode group)
    {
        if (group.Kind == GroupKind.Capture) _groups.Add(group);
        group.Body = Alternatives();
        _position++;
        return group;
    }

    private PatternNode Class()
    {
        var start = _position++;
        var isNegated = Current == '^';
        if (isNegated) _position++;
        var items = new List<CharacterItem>();
        var isFirst = true;
        while (true)
        {
            if (Current == ']' && !isFirst) break;
            if (Current == '[' && Peek(1) == ':' && Peek(2) == ':' && Peek(3) == ']')
            {
                NotInEcma("'[::]'");
                return Nothing;
            }

            // [a-z-[aeiou]], where the hyphen after a character starts no range.
            if (Current == '-' && Peek(1) == '[' && !isFirst)
            {
                NotInEcma("subtraction from a class ('-[')");
                return Nothing;
            }

            isFirst = false;
            if (ClassItem() is not { } item) return Nothing;
            items.Add(item);
        }

        _position++;
        var source = pattern[start.._position];
        var published = new StringBuilder(isNegated ? "[^" : "[");
        for (var i = 0; i < items.Count; i++)
        {
            published.Append(items[i].IsHyphen && i > 0 && i < items.Count - 1 ? @"\-" : items[i].Published);
        }

        return new CharacterNode(source, isNegated, items) { Published = published.Append(']').ToString() };
    }

    private CharacterItem? ClassItem()
    {
        if (Current == '\\')
        {
            switch (Peek(1))
            {
                case 'd' or 'D' or 'w' or 'W' or 's' or 'S':
                    _position += 2;
                    return CharacterItem.OfShorthand(pattern[_position - 1]);
                case 'p' or 'P':
                    return Category();
                case '-':
                    _position += 2;
                    return CharacterItem.Range('-', '-', @"\-", @"\-");
                default:
                    break;
            }
        }

        var start = _position;
        var isHyphen = Current == '-';
        var low = ClassCharacter();
        // A hyphen starts a range unless it ends the class.
        if (Current != '-' || Peek(1) is ']' || _position + 1 >= pattern.Length)
        {
            var source = pattern[start.._position];
            if (low.Character is >= 0xD800 and <= 0xDFFF) HalfOfACharacter(source);
            return Checked(CharacterItem.Range(low.Character, low.Character, isHyphen ? "-" : low.Published, InClass(low.Character, source), isHyphen), source);
        }

        _position++;
        if (Current == '[')
        {
            NotInEcma("subtraction from a class ('-[')");
            return null;
        }

        var middle = _position;
        var high = ClassCharacter();
        var range = pattern[start.._position];
        if (low.Character > char.MaxValue || high.Character > char.MaxValue || low.Character is >= 0xD800 and <= 0xDFFF || high.Character is >= 0xD800 and <= 0xDFFF)
        {
            Stop($"'{range}' has characters outside the Basic Multilingual Plane, which .NET reads as two");
            return null;
        }

        return Checked(
            CharacterItem.Range(
                low.Character,
                high.Character,
                low.Published + "-" + high.Published,
                InClass(low.Character, pattern[start..( middle - 1 )]) + "-" + InClass(high.Character, pattern[middle.._position])
            ),
            range
        );
    }

    private CharacterItem Checked(CharacterItem item, string source)
    {
        if (Has(options, RegexOptions.IgnoreCase) && item.HasCase) NeedsOption("IgnoreCase", $"'{source}'");
        return item;
    }

    private (int Character, string Published) ClassCharacter()
    {
        if (IsPair(_position))
        {
            var pair = pattern.Substring(_position, 2);
            _position += 2;
            return (char.ConvertToUtf32(pair, 0), pair);
        }

        if (Current != '\\')
        {
            var character = pattern[_position++];
            return (character, character is ']' ? @"\]" : character.ToString());
        }

        var (escaped, published) = CharacterEscape();
        return escaped <= char.MaxValue && char.IsHighSurrogate((char)escaped) && Low() is { } low
            ? (char.ConvertToUtf32((char)escaped, low.Character), published + low.Published)
            : (escaped, published);
    }

    // A character in a class LaunchPad writes, where it may no longer be first or last.
    private static string InClass(int character, string source) =>
        source.Length == 1 && character is '-' or '[' or ']' or '^' ? Hexadecimal(character) : source;

    // The parent of each part, and whether a reference can be to a group that captured nothing.
    private void Link(PatternNode root)
    {
        var references = new List<ReferenceNode>();
        var pending = new Stack<PatternNode>();
        pending.Push(root);
        while (pending.Count > 0)
        {
            var node = pending.Pop();
            if (node is ReferenceNode reference) references.Add(reference);
            foreach (var child in node.Children)
            {
                child.Parent = node;
                pending.Push(child);
            }
        }

        foreach (var reference in references)
        {
            Link(reference);
        }
    }

    private void Link(ReferenceNode reference)
    {
        var containers = new HashSet<PatternNode>(Ancestors(reference));
        var isLookbehind = containers.Any(static z => z is GroupNode { Kind: GroupKind.Lookbehind or GroupKind.NegativeLookbehind });
        // ECMA-262 forgets what a group captured when a repetition around it starts again, and .NET keeps it: that shows where the group may
        // capture nothing the next time. They also differ on whether a repetition that matched nothing captures it.
        var isForgotten = false;
        for (var node = (PatternNode)reference.Group; node.Parent is { } parent; node = parent)
        {
            var isShared = containers.Contains(parent);
            if (parent is RepeatNode { Maximum: not 1 } repeat) isForgotten |= reference.IsConditional || ( !isShared && CanBeEmpty(repeat.Body) );
            // The group is in another branch than the reference.
            if (isShared && parent is AlternationNode && !containers.Contains(node)) isForgotten = true;
            if (isShared) continue;
            if (parent is AlternationNode or RepeatNode { Minimum: 0 }) reference.IsConditional = true;
            isLookbehind |= parent is GroupNode { Kind: GroupKind.NegativeLookahead or GroupKind.Lookbehind or GroupKind.NegativeLookbehind };
        }

        if (containers.Contains(reference.Group) || isLookbehind || isForgotten || Has(options, RegexOptions.RightToLeft))
            Stop($"'{reference.Source}' refers to a group that ECMA-262 and .NET don't capture in the same way");
    }

    private static bool CanBeEmpty(PatternNode node) =>
        node switch
        {
            CharacterNode => false,
            AlternationNode => node.Children.Any(CanBeEmpty),
            RepeatNode { Minimum: 0 } => true,
            GroupNode { Kind: not ( GroupKind.Capture or GroupKind.NonCapture ) } => true,
            _ => node.Children.All(CanBeEmpty),
        };

    private static IEnumerable<PatternNode> Ancestors(PatternNode node)
    {
        for (var parent = node.Parent; parent is { }; parent = parent.Parent)
        {
            yield return parent;
        }
    }
}
