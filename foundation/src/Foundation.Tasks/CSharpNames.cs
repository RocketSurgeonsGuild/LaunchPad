using System.Globalization;
using System.Text;

namespace Rocket.Surgery.LaunchPad.Foundation.Tasks;

/// <summary>Names as C# source has them. MSBuild and metadata know neither keywords nor which characters a name may have.</summary>
internal static class CSharpNames
{
    /// <summary>The words C# reserves everywhere. The contextual ones (<c>record</c>, <c>var</c>) are names wherever the context has one.</summary>
    public static readonly IReadOnlyCollection<string> Keywords = new HashSet<string>(
        (
            "abstract as base bool break byte case catch char checked class const continue decimal default delegate do double else enum event explicit "
          + "extern false finally fixed float for foreach goto if implicit in int interface internal is lock long namespace new null object operator out "
          + "override params private protected public readonly ref return sbyte sealed short sizeof stackalloc static string struct switch this throw "
          + "true try typeof uint ulong unchecked unsafe ushort using virtual void volatile while"
        ).Split(' '),
        StringComparer.Ordinal
    );

    /// <summary>A name metadata has, as source refers to it: a keyword with an <c>@</c>.</summary>
    public static string Escape(string name) => Keywords.Contains(name) ? "@" + name : name;

    /// <summary>
    ///     A namespace from text that may be none, as a project's root namespace is the name of the project unless it says otherwise:
    ///     <c>rocket-api</c> is <c>rocket_api</c> and <c>2fast</c> is <c>_2fast</c>, as the templates of the .NET SDK write them. Null when
    ///     nothing is left of it. A word that is escaped already (<c>@event</c>) stays as it is.
    /// </summary>
    public static string? Namespace(string? text)
    {
        var segments = ( text ?? "" ).Split('.').Select(segment => segment.Trim()).Where(segment => segment.Length > 0).Select(segment => Escape(Identifier(segment.Length > 1 && segment[0] == '@' ? segment[1..] : segment))).ToArray();
        return segments.Length == 0 ? null : string.Join(".", segments);
    }

    private static string Identifier(string text)
    {
        var name = new StringBuilder();
        foreach (var character in text) name.Append(IsPart(character) ? character : '_');
        return IsStart(name[0]) ? name.ToString() : name.Insert(0, '_').ToString();
    }

    private static bool IsStart(char character) => character == '_' || char.IsLetter(character) || char.GetUnicodeCategory(character) == UnicodeCategory.LetterNumber;

    private static bool IsPart(char character) =>
        IsStart(character)
     || char.GetUnicodeCategory(character) is UnicodeCategory.DecimalDigitNumber or UnicodeCategory.ConnectorPunctuation or UnicodeCategory.NonSpacingMark
            or UnicodeCategory.SpacingCombiningMark or UnicodeCategory.Format;
}
