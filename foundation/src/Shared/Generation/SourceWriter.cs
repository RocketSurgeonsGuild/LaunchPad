using System.Text;

namespace Rocket.Surgery.LaunchPad.Generation;

/// <summary>
///     Writes generated C# as text, a line at a time, at the current indentation: four spaces an indent, and braces on lines of their own.
/// </summary>
/// <param name="endOfLine">What ends a line, or <see langword="null" /> for what ends one on this computer.</param>
internal sealed class SourceWriter(string? endOfLine = null)
{
    private readonly StringBuilder _text = new(4096);
    private readonly string _endOfLine = endOfLine ?? new StringBuilder().AppendLine().ToString();
    private int _depth;

    /// <summary>What a line starts with here, for text that has an indentation of its own (<see cref="Raw" />).</summary>
    public string Indentation => new(' ', _depth * 4);

    /// <summary>Text with several lines, each at the current indentation, or an empty line.</summary>
    public SourceWriter Line(string text = "")
    {
        if (text.Length == 0)
        {
            _text.Append(_endOfLine);
            return this;
        }

        foreach (var line in text.Split('\n')) _text.Append(' ', _depth * 4).Append(line.TrimEnd('\r')).Append(_endOfLine);
        return this;
    }

    /// <summary>Text as it is, without the indentation.</summary>
    public SourceWriter Raw(string text)
    {
        _text.Append(text);
        return this;
    }

    /// <summary><c>{</c> on a line of its own, below <paramref name="header" /> if there is one; what follows is indented one more.</summary>
    public SourceWriter Open(string? header = null)
    {
        if (header is not null) Line(header);
        Line("{");
        return Indent();
    }

    /// <summary><c>}</c>, followed by <paramref name="suffix" /> (as <c>;</c>), on a line of its own, one indent less.</summary>
    public SourceWriter Close(string suffix = "") => Outdent().Line("}" + suffix);

    /// <summary>An object or <c>with</c> initializer: one element a line, separated by commas.</summary>
    public SourceWriter Initializer(IReadOnlyList<string> elements, string suffix)
    {
        Open();
        for (var i = 0; i < elements.Count; i++) Line(i < elements.Count - 1 ? elements[i] + "," : elements[i]);
        return Close(suffix);
    }

    public SourceWriter Indent()
    {
        _depth++;
        return this;
    }

    public SourceWriter Outdent()
    {
        _depth--;
        return this;
    }

    public override string ToString() => _text.ToString();
}
