using System.Text;
using System.Text.RegularExpressions;

namespace Repository.Tests.Scaffolding;

/// <summary>
///     What a pattern is for, which decides what it has to match.
/// </summary>
internal enum PatternUse
{
    /// <summary>A path filter of a GitHub workflow: which changes run a job.</summary>
    PathFilter,

    /// <summary>A test project the pipeline leaves to another job (<c>ExcludeTests</c>), or that it starts early (<c>testOrder</c>).</summary>
    TestProjects,

    /// <summary>Files a formatter, linter or analysis leaves alone.</summary>
    Exclusion,
}

/// <summary>
///     How the tool that reads a pattern reads it, where they differ.
/// </summary>
internal enum PatternSyntax
{
    /// <summary><c>**/</c> is any number of folders, none included (picomatch, Microsoft.Extensions.FileSystemGlobbing). hk reads one alike, but lets * cross a slash.</summary>
    Glob,

    /// <summary>As <see cref="Glob" />, and a pattern that names a folder is about all that is in it (Biome).</summary>
    GlobOrFolder,

    /// <summary>As <see cref="GlobOrFolder" />, and a pattern without a slash in it is about that name in every folder (.gitignore, oxfmt).</summary>
    GitIgnore,

    /// <summary>A leading <c>**/</c> is one folder at least, as the slash has to be there (Codacy).</summary>
    Java,
}

/// <summary>
///     A pattern for paths in a file of the repository.
/// </summary>
/// <param name="File">The file it is in.</param>
/// <param name="Setting">The setting it is in, such as the name of the filter.</param>
/// <param name="Text">The pattern. A leading <c>!</c> takes files away again.</param>
/// <param name="Use">What it is for.</param>
/// <param name="Syntax">How it is read.</param>
internal sealed record PathPattern(string File, string Setting, string Text, PatternUse Use, PatternSyntax Syntax)
{
    /// <summary>
    ///     Whether the pattern takes files away from what the others match.
    /// </summary>
    public bool Negated => Text.StartsWith('!');

    /// <summary>
    ///     Whether the pattern matches a path, whatever <see cref="Negated" /> says it does with it.
    /// </summary>
    /// <param name="path">The path, relative to the root and with forward slashes.</param>
    /// <returns><see langword="true" /> if it matches.</returns>
    public bool Matches(string path) => _expression.Value.IsMatch(path);

    /// <inheritdoc />
    public override string ToString() => $"{File}, {Setting}: '{Text}'";

    private readonly Lazy<Regex> _expression = new(() => new(Expression(Text.TrimStart('!'), Syntax), RegexOptions.CultureInvariant));

    private static string Expression(string glob, PatternSyntax syntax)
    {
        var expression = new StringBuilder("^");
        if (syntax == PatternSyntax.GitIgnore)
        {
            if (!glob.TrimEnd('/').Contains('/', StringComparison.Ordinal)) expression.Append("(?:[^/]+/)*");
            glob = glob.TrimStart('/');
        }

        if (syntax is PatternSyntax.GitIgnore or PatternSyntax.GlobOrFolder) glob = glob.TrimEnd('/');
        for (var i = 0; i < glob.Length; i++)
        {
            var rest = glob.AsSpan(i);
            if (rest.StartsWith("**/"))
            {
                expression.Append(i == 0 && syntax == PatternSyntax.Java ? "(?:[^/]+/)+" : "(?:[^/]+/)*");
                i += 2;
            }
            else if (rest is "**")
            {
                expression.Append(".*");
                i++;
            }
            else
            {
                expression.Append(
                    glob[i] switch
                    {
                        '*' => "[^/]*",
                        '{' => "(?:",
                        ',' => "|",
                        '}' => ")",
                        var c when char.IsLetterOrDigit(c) || c is '/' or '.' or '-' or '_' => Regex.Escape(c.ToString()),
                        // Not guessed at: the tools read [], ? and the like in different ways.
                        var c => throw new NotSupportedException($"'{glob}' has a '{c}', which these tests don't know: teach it to {nameof(PathPattern)}"),
                    }
                );
            }
        }

        return expression.Append(syntax is PatternSyntax.GitIgnore or PatternSyntax.GlobOrFolder ? "(?:/.*)?$" : "$").ToString();
    }
}
