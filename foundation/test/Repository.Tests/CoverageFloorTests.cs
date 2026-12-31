using System.Xml.Linq;
using Build;
using Repository.Tests.Scaffolding;

namespace Repository.Tests;

/// <summary>
///     The least coverage of each package and of each measured template, which the pipeline compares with what the tests cover (<c>build/Coverage.cs</c>).
/// </summary>
public class CoverageFloorTests
{
    private const string One = "Rocket.Surgery.LaunchPad.One";

    private static AssemblyCoverage Coverage(int lines, int branches, string assembly = One) => new(assembly, lines, 100, branches, 100);

    private static Dictionary<string, CoverageFloor> Floors(int lines, int branches) => new() { [One] = new(lines, branches) };

    private static AssemblyCoverage Lines(int covered, int all) => new(One, covered, all, 0, 0);

    // That each of them has a floor is for the pipeline to say, after the tests: it knows what the floor is.
    [Test]
    public async Task Should_Find_The_Packages_That_Have_Code()
    {
        var packages = CoverageFloors.Packages(XDocument.Parse(RepositoryFiles.Read("LaunchPad.slnx")));

        await packages.Should().Contain("Rocket.Surgery.LaunchPad.Foundation");
        await packages.Should().Contain("Rocket.Surgery.LaunchPad.Analyzers");
        await packages.Where(name => name.Contains("Sdk", StringComparison.Ordinal) || name.EndsWith("Tests", StringComparison.Ordinal)).Should().BeEmpty();
    }

    [Test]
    public async Task Should_Have_Floors_Of_Packages_And_Measured_Templates_Only() =>
        await CoverageFloors.Read(RepositoryFiles.Read("build/coverage-floors.json"))
                            .Keys.Except(CoverageFloors.Packages(XDocument.Parse(RepositoryFiles.Read("LaunchPad.slnx"))))
                            .Except(CoverageFloors.Templates(XDocument.Parse(RepositoryFiles.Read("eng/MeasuredTemplates.targets"))))
                            .Should()
                            .BeEmpty();

    [Test]
    public async Task Should_Count_A_Line_Once_And_Take_What_Any_Class_Covers_Of_It()
    {
        // An async method is in a class of its own, and ReportGenerator repeats a line under the class it is declared in.
        var report = XDocument.Parse(
            """
            <coverage><packages>
              <package name="Rocket.Surgery.LaunchPad.Two"><classes><class filename="two.cs"><lines><line number="1" hits="0" /></lines></class></classes></package>
              <package name="Rocket.Surgery.LaunchPad.One"><classes>
                <class filename="one.cs">
                  <methods><method><lines><line number="1" hits="3" /></lines></method></methods>
                  <lines>
                    <line number="1" hits="0" />
                    <line number="2" hits="1" branch="true" condition-coverage="50% (1/2)" />
                    <line number="3" hits="0" branch="true" condition-coverage="0% (0/4)" />
                  </lines>
                </class>
                <class filename="one.cs"><lines><line number="2" hits="1" branch="true" condition-coverage="100% (2/2)" /></lines></class>
                <class filename="other.cs"><lines><line number="1" hits="0" /></lines></class>
              </classes></package>
            </packages></coverage>
            """
        );

        await CoverageFloors.Measure(CoverageFloors.PackageLines(report)).Should().BeEquivalentTo([new AssemblyCoverage(One, 2, 4, 2, 6), new AssemblyCoverage("Rocket.Surgery.LaunchPad.Two", 0, 1, 0, 0)]);
    }

    [Test]
    [Arguments(80, 70)]
    [Arguments(85, 75)]
    public async Task Should_Accept_Coverage_At_Its_Floor_Or_A_Little_Above(int lines, int branches) =>
        await CoverageFloors.Problems(Floors(80, 70), [Coverage(lines, branches)], [One]).Should().BeEmpty();

    [Test]
    public async Task Should_Name_The_Assembly_That_Is_Below_Its_Floor()
    {
        await CoverageFloors.Problems(Floors(80, 70), [new(One, 799, 1000, 700, 1000)], [One]).Single().Text.Should().BeEqualTo($"{One} is below its floor: 79.9% of its lines are covered, and the floor is 80%.");
        await CoverageFloors.Problems(Floors(80, 70), [Coverage(80, 69)], [One]).Single().Text.Should().BeEqualTo($"{One} is below its floor: 69.0% of its branches are covered, and the floor is 70%.");
    }

    // Two times two of a hundred lines may be chance, and two percent more is out of date.
    [Test]
    public async Task Should_Ask_To_Raise_A_Floor_When_Coverage_Has_Risen()
    {
        var problem = CoverageFloors.Problems(Floors(80, 70), [Coverage(86, 70)], [One]).Single();

        await problem.Text.Should().BeEqualTo($"The floor of {One} is out of date: 86.0% of its lines are covered, so raise it from 80% to 84%.");
        await problem.IsOutOfDate.Should().BeTrue();
        await CoverageFloors.Problems(Floors(80, 70), [Coverage(79, 70)], [One]).Single().IsOutOfDate.Should().BeFalse();
    }

    // Half a percent, and at least two lines.
    [Test]
    [Arguments(8054, 10000, 80)]
    [Arguments(8049, 10000, 79)]
    [Arguments(35, 37, 89)]
    [Arguments(1, 37, 0)]
    [Arguments(0, 0, 0)]
    public async Task Should_Leave_Room_Below_What_Is_Covered(int covered, int all, int floor) => await Lines(covered, all).Floor.Lines.Should().BeEqualTo(floor);

    [Test]
    public async Task Should_Accept_Two_Lines_More_Or_Less_In_An_Assembly_Of_Any_Size()
    {
        foreach (var all in Enumerable.Range(5, 400))
        {
            // One that no line of runs is another problem, whatever its floor.
            for (var covered = 1; covered <= all; covered++)
            {
                var floors = new Dictionary<string, CoverageFloor> { [One] = Lines(covered, all).Floor };
                foreach (var next in new[] { covered - 2, covered - 1, covered, covered + 1, covered + 2 }.Where(lines => lines > 0 && lines <= all))
                    await CoverageFloors.Problems(floors, [Lines(next, all)], [One]).Should().BeEmpty();
            }
        }
    }

    [Test]
    public async Task Should_Name_An_Assembly_Without_A_Floor_And_A_Floor_Without_An_Assembly()
    {
        const string renamed = "Rocket.Surgery.LaunchPad.Renamed";
        var problems = CoverageFloors.Problems(Floors(80, 70), [Coverage(80, 70, renamed)], [renamed]).ToArray();

        await problems.Length.Should().BeEqualTo(2);
        await problems[0].Text.Should().Contain($"{renamed} has no floor");
        await problems[1].Text.Should().Contain($"{One} has a floor and is no package or measured template");
    }

    [Test]
    public async Task Should_Name_A_Package_That_No_Test_Loads() =>
        await CoverageFloors.Problems(Floors(80, 70), [], [One]).Single().Text.Should().BeEqualTo($"{One} isn't in the coverage report: no test loads it, or no test project has the template.");

    [Test]
    public async Task Should_Measure_A_Template_By_Its_Name_Wherever_It_Is_Written()
    {
        // Each suite has a report of its own. What a test or a sample has besides templates is not measured.
        var web = XDocument.Parse(
            """
            <coverage><packages>
              <package name="Sample.Web"><classes>
                <class filename="/repo/foundation/src/One/build/LaunchPadOneJoint.cs.template"><lines>
                  <line number="1" hits="1" />
                  <line number="2" hits="0" />
                  <line number="4" hits="0" />
                </lines></class>
                <class filename="/repo/sample/Sample.Web/Program.cs"><lines><line number="1" hits="0" /></lines></class>
              </classes></package>
              <package name="Rocket.Surgery.LaunchPad.One"><classes><class filename="/repo/foundation/src/One/One.cs"><lines><line number="1" hits="1" /></lines></class></classes></package>
            </packages></coverage>
            """
        );
        var tests = XDocument.Parse(
            """
            <coverage><packages>
              <package name="One.Tests"><classes>
                <class filename="/repo/foundation/src/One/build/LaunchPadOneJoint.cs.template"><lines>
                  <line number="2" hits="4" branch="true" condition-coverage="50% (1/2)" />
                  <line number="3" hits="0" />
                </lines></class>
              </classes></package>
              <package name="Two.Tests"><classes>
                <class filename="C:\repo\foundation\src\One\build\LaunchPadTwoJoint.cs.template"><lines><line number="1" hits="1" /></lines></class>
              </classes></package>
              <package name="Empty.Tests"><classes /></package>
            </packages></coverage>
            """
        );

        var lines = CoverageFloors.TemplateLines([web, tests]);

        await CoverageFloors.Measure(lines).Should().BeEquivalentTo([new AssemblyCoverage("LaunchPadOneJoint", 2, 4, 1, 2), new("LaunchPadTwoJoint", 1, 1, 0, 0)]);
        await CoverageFloors.NotRun(lines).Should().BeEqualTo("- LaunchPadOneJoint: not run 3, 4; not every branch 2\n");
        await CoverageFloors.Measure(CoverageFloors.PackageLines(web)).Should().BeEquivalentTo([new AssemblyCoverage(One, 1, 1, 0, 0)]);
    }

    // Its floor would be zero, and so would say nothing.
    [Test]
    public async Task Should_Name_A_Template_That_No_Test_Runs() =>
        await CoverageFloors.Problems(Floors(0, 0), [Coverage(0, 0)], [One]).Single().Text.Should().BeEqualTo($"No test runs a line of {One}.");

    [Test]
    public async Task Should_Raise_Floors_And_Never_Lower_One()
    {
        var raised = CoverageFloors.Raise(Floors(80, 70), [Coverage(90, 60), Coverage(100, 0, "Rocket.Surgery.LaunchPad.New")]);

        await raised[One].Should().BeEqualTo(new CoverageFloor(88, 70));
        await raised["Rocket.Surgery.LaunchPad.New"].Should().BeEqualTo(new CoverageFloor(98, 0));
        // What is raised is accepted, and is read back as it was written.
        await CoverageFloors.Problems(raised, [Coverage(90, 70), Coverage(100, 0, "Rocket.Surgery.LaunchPad.New")], [One]).Should().BeEmpty();
        await CoverageFloors.Write(CoverageFloors.Read(CoverageFloors.Write(raised))).Should().BeEqualTo(CoverageFloors.Write(raised));
    }

    // An assembly without a branch has nothing to miss.
    [Test]
    public async Task Should_Count_Nothing_As_Covered() => await new AssemblyCoverage(One, 1, 1, 0, 0).BranchPercent.Should().BeEqualTo(100);
}
