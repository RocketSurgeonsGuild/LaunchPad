using System.Diagnostics;

using TUnit.Core.Interfaces;

namespace Builds.TestSupport;

/// <summary>
///     How many builds the tests of one computer run at once: a build uses several cores, so one for every two processors. The suites that start
///     builds share these slots, so that two of them running at the same time start no more builds than one does.
/// </summary>
/// <param name="folder">The folder of the slots. Each is a file that whoever has the slot keeps open (<see cref="FileLock" />).</param>
/// <param name="count">How many slots there are.</param>
public sealed class BuildSlots(string folder, int count)
{
    /// <summary>
    ///     The slots of this computer. Each user has their own, as one can't open the files of another in a temporary folder they share.
    /// </summary>
    public static BuildSlots Machine { get; } = new(Path.Combine(Path.GetTempPath(), "launchpad-build-slots-" + Environment.UserName), Math.Max(1, Environment.ProcessorCount / 2));

    /// <summary>
    ///     How many slots there are.
    /// </summary>
    public int Count => count;

    /// <summary>
    ///     Waits for a free slot and takes it.
    /// </summary>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The slot, which is free again once this is disposed or the process ends.</returns>
    public Task<IDisposable> Take(CancellationToken cancellationToken = default) =>
        FileLock.TakeAny([.. Enumerable.Range(0, count).Select(slot => Path.Combine(folder, $"{slot}.lock"))], cancellationToken);
}

/// <summary>
///     One test for each slot of <see cref="BuildSlots.Machine" />, as the others would only wait for one. An assembly whose tests start builds has it
///     as its <c>[ParallelLimiter]</c>.
/// </summary>
public sealed class BuildsInParallel : IParallelLimit
{
    /// <inheritdoc />
    public int Limit => BuildSlots.Machine.Count;
}

/// <summary>
///     A lock that holds between processes: a file opened without sharing, which the system closes when a process ends without doing so.
/// </summary>
public static class FileLock
{
    private static readonly TimeSpan _limit = TimeSpan.FromHours(1);

    /// <summary>
    ///     Waits until one of the files is free and takes it.
    /// </summary>
    /// <param name="files">The files.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The lock, which is released when it is disposed.</returns>
    /// <exception cref="TimeoutException">None was free for an hour.</exception>
    public static async Task<IDisposable> TakeAny(IReadOnlyList<string> files, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(files);
        foreach (var folder in files.Select(file => Path.GetDirectoryName(file)!).Distinct(StringComparer.Ordinal)) Directory.CreateDirectory(folder);

        var waited = Stopwatch.StartNew();
        while (true)
        {
            foreach (var file in files)
            {
                try
                {
                    return new FileStream(file, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
                }
                catch (IOException exception) when (exception is not ( DirectoryNotFoundException or FileNotFoundException or PathTooLongException ))
                {
                    // somebody else has it
                }
            }

            if (waited.Elapsed > _limit) throw new TimeoutException($"None of these was free for {_limit}: {string.Join(", ", files)}");
            await Task.Delay(TimeSpan.FromMilliseconds(100), cancellationToken);
        }
    }
}
