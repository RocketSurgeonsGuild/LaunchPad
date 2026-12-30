namespace Repository.Tests.Scaffolding;

/// <summary>
///     The folders that moved, from <c>build/scripts/retired-folders.txt</c>, which <c>move-retired-files.sh</c> reads too.
/// </summary>
internal static class RetiredFolders
{
    /// <summary>The list, relative to the root of the repository.</summary>
    public const string List = "build/scripts/retired-folders.txt";

    /// <summary>The script that moves what is left in them.</summary>
    public const string Script = "build/scripts/move-retired-files.sh";

    /// <summary>
    ///     Reads the list.
    /// </summary>
    /// <param name="text">Its text.</param>
    /// <returns>The old and the new path of each folder.</returns>
    public static IReadOnlyList<(string Old, string New)> Read(string text) =>
    [
        .. text.Split('\n', StringSplitOptions.TrimEntries)
               .Select(z => z.Split('#')[0].Trim())
               .Where(z => z.Length > 0)
               .Select(
                    z => z.Split("->", StringSplitOptions.TrimEntries) is [{ Length: > 0 } old, { Length: > 0 } @new] && !old.EndsWith('/') && !@new.EndsWith('/')
                        ? ( old, @new )
                        : throw new FormatException($"{List}: '{z}' is not 'old/folder -> new/folder'")
                ),
    ];

    /// <summary>
    ///     What is wrong with the list: an entry the script can't follow.
    /// </summary>
    /// <param name="folders">The list.</param>
    /// <param name="tracked">The path of every tracked file.</param>
    /// <returns>A sentence for each.</returns>
    public static IEnumerable<string> Mistakes(IReadOnlyList<(string Old, string New)> folders, IReadOnlyCollection<string> tracked)
    {
        foreach (var (old, @new) in folders)
        {
            if (!tracked.Any(z => IsIn(z, @new))) yield return $"{List}: nothing is in {@new}, where {old} is said to have moved";
            if (string.Equals(old, @new, StringComparison.OrdinalIgnoreCase)) yield return $"{List}: {old} and {@new} differ only in case, so they are one folder on Windows and macOS";
            if (folders.Any(z => IsIn($"{@new}/", z.Old))) yield return $"{List}: {@new}, where {old} moved, is in a folder that moved too";
        }

        foreach (var twice in folders.GroupBy(z => z.Old).Where(z => z.Count() > 1)) yield return $"{List}: {twice.Key} is listed {twice.Count()} times";
    }

    /// <summary>
    ///     The tracked files that are in a folder that moved.
    /// </summary>
    /// <param name="folders">The list.</param>
    /// <param name="tracked">The path of every tracked file.</param>
    /// <returns>A sentence for each that says how to move it.</returns>
    public static IEnumerable<string> Leftovers(IReadOnlyList<(string Old, string New)> folders, IEnumerable<string> tracked) =>
        from file in tracked
        let folder = folders.Where(z => IsIn(file, z.Old)).OrderByDescending(z => z.Old.Length).FirstOrDefault()
        where folder.Old is not null
        select $"{file} is in {folder.Old}, which moved: run {Script}, which moves it to {folder.New}{file[folder.Old.Length..]}";

    private static bool IsIn(string file, string folder) => file.StartsWith($"{folder}/", StringComparison.Ordinal);
}
