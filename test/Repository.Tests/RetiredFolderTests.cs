using System.Diagnostics;
using Repository.Tests.Scaffolding;

namespace Repository.Tests;

/// <summary>
///     A branch from before a folder moved can still have files at the old path after it merged main: they belong to no project then, and nothing
///     says so. The first test finds them, and the script moves them.
/// </summary>
public class RetiredFolderTests
{
    [Test]
    public async Task Should_Have_No_File_In_A_Folder_That_Moved()
    {
        var folders = RetiredFolders.Read(RepositoryFiles.Read(RetiredFolders.List));

        await RetiredFolders.Mistakes(folders, RepositoryFiles.Tracked).Should().BeEmpty();
        await RetiredFolders.Leftovers(folders, RepositoryFiles.Tracked).Should().BeEmpty();
    }

    [Test]
    public async Task Should_Say_How_To_Move_A_File_In_A_Folder_That_Moved()
    {
        var folders = RetiredFolders.Read("# moved\nsrc -> foundation/src\nsrc/Grpc -> grpc/src/Grpc  # the inner folder wins\n");

        await RetiredFolders.Leftovers(folders, ["src/Grpc/New/A.cs", "src/Grpc.Tools/B.cs", "sample/src/C.cs", "srcs/D.cs"])
                            .Should()
                            .BeEquivalentTo(
                                 [
                                     "src/Grpc/New/A.cs is in src/Grpc, which moved: run build/scripts/move-retired-files.sh, which moves it to grpc/src/Grpc/New/A.cs",
                                     "src/Grpc.Tools/B.cs is in src, which moved: run build/scripts/move-retired-files.sh, which moves it to foundation/src/Grpc.Tools/B.cs",
                                 ]
                             );
    }

    [Test]
    public async Task Should_Report_An_Entry_That_Leads_Nowhere()
    {
        var folders = RetiredFolders.Read("src/A -> area/A\nsrc/B -> src/A/B\nsrc/B -> area/B\nsrc/c -> src/C");

        await RetiredFolders.Mistakes(folders, ["area/A/a.cs", "area/B/b.cs", "src/A/B/b.cs", "src/C/c.cs"])
                            .Should()
                            .BeEquivalentTo(
                                 [
                                     "build/scripts/retired-folders.txt: src/A/B, where src/B moved, is in a folder that moved too",
                                     "build/scripts/retired-folders.txt: src/B is listed 2 times",
                                     "build/scripts/retired-folders.txt: src/c and src/C differ only in case, so they are one folder on Windows and macOS",
                                 ]
                             );
        await Assert.That(() => RetiredFolders.Read("src/A area/A")).Throws<FormatException>();
    }

    [Test]
    public async Task Should_Move_A_File_A_Branch_Added_In_A_New_Folder(CancellationToken cancellationToken)
    {
        using var repository = await TemporaryRepository.Create(cancellationToken);
        await repository.Commit(cancellationToken, ("src/Grpc/Grpc.csproj", "<Project />"), ("src/Grpc/A.cs", "a"), ("LaunchPad.slnx", """<Project Path="src/Grpc/Grpc.csproj" />"""));
        await repository.Git("switch -q -c branch", cancellationToken);
        await repository.Commit(cancellationToken, ("src/Grpc/New/B.cs", "b"), ("src/Grpc/A.cs", "a changed"));
        await repository.MoveOnMain("src/Grpc", "grpc/src/Grpc", cancellationToken);

        await ( await repository.Tracked(cancellationToken) ).Should().Contain("src/Grpc/New/B.cs");
        repository.Write("src/Grpc/Another/C.cs", "not added to Git yet");
        repository.Write("src/Grpc/obj/project.assets.json", "ignored");

        var output = await repository.MoveRetiredFiles(cancellationToken);

        await output.Should().Contain("src/Grpc/New/B.cs -> grpc/src/Grpc/New/B.cs");
        await output.Should().Contain("src/Grpc still has files Git ignores");
        await ( await repository.Tracked(cancellationToken) ).Where(z => z.EndsWith(".cs", StringComparison.Ordinal)).Should().BeEquivalentTo(["grpc/src/Grpc/A.cs", "grpc/src/Grpc/New/B.cs"]);
        await repository.Read("grpc/src/Grpc/A.cs").Should().BeEqualTo("a changed");
        await repository.Read("grpc/src/Grpc/Another/C.cs").Should().BeEqualTo("not added to Git yet");
        await repository.Read("src/Grpc/obj/project.assets.json").Should().BeEqualTo("ignored");
        await repository.ShouldChangeNothingAgain(cancellationToken);
    }

    [Test]
    public async Task Should_Move_A_Project_A_Branch_Added(CancellationToken cancellationToken)
    {
        using var repository = await TemporaryRepository.Create(cancellationToken);
        const string one = """<Project Path="src/One/One.csproj" />""";
        await repository.Commit(cancellationToken, ("src/One/One.csproj", "<Project />"), ("LaunchPad.slnx", $"<Solution>\n{one}\n\n\n\n</Solution>\n"));
        await repository.Git("switch -q -c branch", cancellationToken);
        await repository.Commit(
            cancellationToken,
            ("src/Two/Two.csproj", "<Project />"),
            ("src/Two/build/Two.targets", "<Project />"),
            ("LaunchPad.slnx", $"<Solution>\n{one}\n\n\n<Project Path=\"src/Two/Two.csproj\" />\n</Solution>\n")
        );
        await repository.MoveOnMain("src", "foundation/src", cancellationToken);

        await repository.MoveRetiredFiles(cancellationToken);

        await ( await repository.Tracked(cancellationToken) )
                        .Where(z => z.Contains("src/", StringComparison.Ordinal))
                        .Should()
                        .BeEquivalentTo(["foundation/src/One/One.csproj", "foundation/src/Two/Two.csproj", "foundation/src/Two/build/Two.targets"]);
        await repository.Read("LaunchPad.slnx").Should().BeEqualTo("<Solution>\n<Project Path=\"foundation/src/One/One.csproj\" />\n\n\n<Project Path=\"foundation/src/Two/Two.csproj\" />\n</Solution>\n");
        await repository.ShouldChangeNothingAgain(cancellationToken);
    }

    [Test]
    public async Task Should_Keep_A_File_That_Differs_From_The_One_At_The_New_Path(CancellationToken cancellationToken)
    {
        using var repository = await TemporaryRepository.Create(cancellationToken);
        await repository.Commit(
            cancellationToken,
            ("src/A/same.cs", "same"),
            ("area/A/same.cs", "same"),
            ("src/A/other.cs", "old"),
            ("area/A/other.cs", "new"),
            ("LaunchPad.slnx", ""),
            (RetiredFolders.List, "src/A -> area/A\n")
        );

        var (exitCode, output) = await repository.Run("bash", RetiredFolders.Script, cancellationToken);

        await exitCode.Should().BeEqualTo(1);
        await output.Should().Contain("src/A/other.cs: not moved, as area/A/other.cs is another file");
        await repository.Read("src/A/other.cs").Should().BeEqualTo("old");
        await repository.Read("area/A/other.cs").Should().BeEqualTo("new");
        await ( await repository.Tracked(cancellationToken) ).Should().NotContain("src/A/same.cs");
    }

    [Test]
    public async Task Should_Keep_A_File_Of_An_Inner_Folder_Out_Of_Where_The_Outer_One_Moved(CancellationToken cancellationToken)
    {
        using var repository = await TemporaryRepository.Create(cancellationToken);
        await repository.Commit(
            cancellationToken,
            ("src/Grpc/A.cs", "old"),
            ("grpc/src/Grpc/A.cs", "new"),
            ("src/Other/B.cs", "b"),
            ("LaunchPad.slnx", ""),
            // as Windows checks it out
            (RetiredFolders.List, "src -> foundation/src\r\nsrc/Grpc -> grpc/src/Grpc\r\n")
        );
        repository.Write("src/Grpc/New.cs", "old, not added to Git yet");
        repository.Write("grpc/src/Grpc/New.cs", "new");

        var (exitCode, output) = await repository.Run("bash", RetiredFolders.Script, cancellationToken);

        await exitCode.Should().BeEqualTo(1);
        await output.Should().Contain("src/Grpc/A.cs: not moved, as grpc/src/Grpc/A.cs is another file");
        await repository.Read("src/Grpc/A.cs").Should().BeEqualTo("old");
        await repository.Read("src/Grpc/New.cs").Should().BeEqualTo("old, not added to Git yet");
        await repository.Read("foundation/src/Other/B.cs").Should().BeEqualTo("b");
    }

    /// <summary>
    ///     One file with two names, as in a folder whose name changed only in case on a disk that ignores case. A link shows it on every disk.
    /// </summary>
    [Test]
    public async Task Should_Not_Remove_A_File_That_Is_Its_Own_Copy(CancellationToken cancellationToken)
    {
        using var repository = await TemporaryRepository.Create(cancellationToken);
        await repository.Commit(cancellationToken, ("src/A/a.cs", "a"), ("LaunchPad.slnx", ""), (RetiredFolders.List, "src/A -> area/A\n"));
        repository.Link("area", "src");

        var (exitCode, output) = await repository.Run("bash", RetiredFolders.Script, cancellationToken);

        await exitCode.Should().BeEqualTo(1);
        await output.Should().Contain("src/A/a.cs: not moved, as area/A/a.cs is the same file on this disk");
        await repository.Read("src/A/a.cs").Should().BeEqualTo("a");
    }

    [Test]
    public async Task Should_Change_Nothing_While_A_Merge_Has_Conflicts(CancellationToken cancellationToken)
    {
        using var repository = await TemporaryRepository.Create(cancellationToken);
        await repository.Commit(cancellationToken, ("src/A/a.cs", "a"), ("src/A/b.cs", "b"), ("area/A/c.cs", "c"), ("LaunchPad.slnx", ""), (RetiredFolders.List, "src/A -> area/A\n"));
        await repository.Git("switch -q -c branch", cancellationToken);
        await repository.Commit(cancellationToken, ("src/A/a.cs", "a changed"));
        await repository.Git("switch -q main", cancellationToken);
        await repository.Git("rm -q src/A/a.cs", cancellationToken);
        await repository.Git("commit -q -m removed", cancellationToken);
        await repository.Git("switch -q branch", cancellationToken);
        await Assert.That(() => repository.Git("merge -q --no-edit main", cancellationToken)).Throws<InvalidOperationException>();

        var (exitCode, output) = await repository.Run("bash", RetiredFolders.Script, cancellationToken);

        await exitCode.Should().BeEqualTo(1);
        await output.Should().Contain("The merge still has conflicts; resolve them first.");
        await repository.Read("src/A/b.cs").Should().BeEqualTo("b");
    }

    [Test]
    public async Task Should_Fail_Without_The_List(CancellationToken cancellationToken)
    {
        using var repository = await TemporaryRepository.Create(cancellationToken);
        await repository.Git($"rm -q {RetiredFolders.List}", cancellationToken);

        var (exitCode, output) = await repository.Run("bash", RetiredFolders.Script, cancellationToken);

        await exitCode.Should().BeEqualTo(1);
        await output.Should().Contain($"{RetiredFolders.List} is missing");
    }

    // A repository of its own with the script in it, and a folder that moves on main while a branch is open.
    private sealed class TemporaryRepository : IDisposable
    {
        private readonly DirectoryInfo _root = Directory.CreateTempSubdirectory("launchpad-moved-");

        public static async Task<TemporaryRepository> Create(CancellationToken cancellationToken)
        {
            var repository = new TemporaryRepository();
            await repository.Git("init -q -b main", cancellationToken);
            await repository.Commit(cancellationToken, (RetiredFolders.Script, RepositoryFiles.Read(RetiredFolders.Script)), (RetiredFolders.List, "# none\n"), (".gitignore", "obj/\n"));
            return repository;
        }

        public string Read(string path) => File.ReadAllText(Path.Combine(_root.FullName, path));

        public void Write(string path, string text)
        {
            var file = Path.Combine(_root.FullName, path);
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            File.WriteAllText(file, text);
        }

        public void Link(string path, string target) => Directory.CreateSymbolicLink(Path.Combine(_root.FullName, path), target);

        public async Task Commit(CancellationToken cancellationToken, params (string Path, string Text)[] files)
        {
            foreach (var (path, text) in files) Write(path, text);
            await Git("add -A", cancellationToken);
            await Git("commit -q -m change", cancellationToken);
        }

        // main moves the folder and lists it; the branch then merges main, as Git does where it doesn't recognise the move of the whole folder.
        public async Task MoveOnMain(string old, string @new, CancellationToken cancellationToken)
        {
            await Git("switch -q main", cancellationToken);
            Directory.CreateDirectory(Path.GetDirectoryName(Path.Combine(_root.FullName, @new))!);
            await Git($"mv {old} {@new}", cancellationToken);
            await Commit(cancellationToken, (RetiredFolders.List, $"{old} -> {@new}\n"), ("LaunchPad.slnx", Read("LaunchPad.slnx").Replace($"\"{old}/", $"\"{@new}/", StringComparison.Ordinal)));
            await Git("switch -q branch", cancellationToken);
            await Git("-c merge.directoryRenames=false merge -q --no-edit main", cancellationToken);
        }

        public async Task<string> MoveRetiredFiles(CancellationToken cancellationToken)
        {
            var (exitCode, output) = await Run("bash", RetiredFolders.Script, cancellationToken);
            return exitCode == 0 ? output : throw new InvalidOperationException($"{RetiredFolders.Script} exited with {exitCode}:\n{output}");
        }

        public async Task ShouldChangeNothingAgain(CancellationToken cancellationToken)
        {
            var before = await Git("status --porcelain -uall", cancellationToken);
            await MoveRetiredFiles(cancellationToken);
            await ( await Git("status --porcelain -uall", cancellationToken) ).Should().BeEqualTo(before);
        }

        public async Task<string[]> Tracked(CancellationToken cancellationToken) =>
            ( await Git("ls-files", cancellationToken) ).Split('\n', StringSplitOptions.RemoveEmptyEntries);

        public async Task<string> Git(string arguments, CancellationToken cancellationToken)
        {
            var (exitCode, output) = await Run("git", $"-c user.name=test -c user.email=test@example.invalid -c commit.gpgsign=false -c core.hooksPath=none {arguments}", cancellationToken);
            return exitCode == 0 ? output : throw new InvalidOperationException($"git {arguments} exited with {exitCode}:\n{output}");
        }

        public async Task<(int ExitCode, string Output)> Run(string file, string arguments, CancellationToken cancellationToken)
        {
            var start = new ProcessStartInfo(file, arguments) { WorkingDirectory = _root.FullName, RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
            // Set in a Git hook, for the repository of the hook.
            foreach (var name in start.Environment.Keys.Where(z => z.StartsWith("GIT_", StringComparison.Ordinal)).ToArray()) start.Environment.Remove(name);
            // Not the settings of whoever runs the tests.
            start.Environment["GIT_CONFIG_GLOBAL"] = "/dev/null";
            start.Environment["GIT_CONFIG_NOSYSTEM"] = "1";
            using var process = Process.Start(start)!;
            var error = process.StandardError.ReadToEndAsync(cancellationToken);
            var output = await process.StandardOutput.ReadToEndAsync(cancellationToken);
            await process.WaitForExitAsync(cancellationToken);
            return (process.ExitCode, output + await error);
        }

        public void Dispose() => _root.Delete(true);
    }
}
