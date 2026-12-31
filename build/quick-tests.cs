#!/usr/bin/env dotnet
#:property PublishAot=false
#:property AssemblyName=QuickTests

// Runs the tests that need nothing but the .NET SDK and Git and don't take long: those in none of the categories below, without coverage. A project all of
// whose tests are in one says so (LaunchPadTestCategory), and isn't built.
// What follows on the command line goes to dotnet test.
using System.Diagnostics;
using System.Text.Json;
using System.Xml.Linq;

string[] categories = ["Packages", "Docker", "Functions", "RealTime"];

var root = new DirectoryInfo(Environment.CurrentDirectory);
while (root is not null && !File.Exists(Path.Combine(root.FullName, "LaunchPad.slnx"))) root = root.Parent;
if (root is null)
{
    Console.Error.WriteLine($"LaunchPad.slnx is in no folder above {Environment.CurrentDirectory}.");
    return 1;
}

var projects = XDocument.Load(Path.Combine(root.FullName, "LaunchPad.slnx"))
                        .Descendants("Project")
                        .Select(project => project.Attribute("Path")!.Value)
                        .Where(project => !XDocument.Load(Path.Combine(root.FullName, project)).Descendants("LaunchPadTestCategory").Any());
var filter = Path.Combine(root.FullName, "artifacts", "quick-tests.slnf");
Directory.CreateDirectory(Path.GetDirectoryName(filter)!);
File.WriteAllText(filter, JsonSerializer.Serialize(new { solution = new { path = "../LaunchPad.slnx", projects } }));

using var tests = Process.Start(
    new ProcessStartInfo(
        "dotnet",
        [
            "test", "--solution", filter, "-p:RsgSdk_Testing_CodeCoverage=false",
            "--treenode-filter", $"/**[{string.Join('&', categories.Select(category => $"(Category!={category})"))}]",
            // No test of the project is left.
            "--ignore-exit-code", "8",
            .. args,
        ]
    ) { WorkingDirectory = root.FullName }
)!;
await tests.WaitForExitAsync();
return tests.ExitCode;
