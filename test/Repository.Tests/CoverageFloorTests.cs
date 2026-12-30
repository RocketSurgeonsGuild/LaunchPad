using System.Xml.Linq;
using Build;
using Repository.Tests.Scaffolding;

namespace Repository.Tests;

/// <summary>
///     The least coverage of each package, which the pipeline compares with what the tests cover (<c>build/Coverage.cs</c>).
/// </summary>
public class CoverageFloorTests
{
    private const string One = "Rocket.Surgery.LaunchPad.One";

    private static AssemblyCoverage Coverage(int lines, int branches, string assembly = One) => new(assembly, lines, 100, branches, 100);

    private static Dictionary<string, CoverageFloor> Floors(int lines, int branches) => new() { [One] = new(lines, branches) };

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
    public async Task Should_Have_Floors_Of_Packages_Only() =>
        await CoverageFloors.Read(RepositoryFiles.Read("build/coverage-floors.json"))
                            .Keys.Except(CoverageFloors.Packages(XDocument.Parse(RepositoryFiles.Read("LaunchPad.slnx"))))
                            .Should()
                            .BeEmpty();

    [Test]
    public async Task Should_Count_A_Line_Once_And_Take_What_Any_Class_Covers_Of_It()
    {
        // An async method is in a class of its own, and ReportGenerator repeats a line under the class it is declared in.
        var report = XDocument.Parse(
            """
            <coverage><packages>
              <package name="Two"><classes><class filename="two.cs"><lines><line number="1" hits="0" /></lines></class></classes></package>
              <package name="One"><classes>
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

        await CoverageFloors.Measure(report).Should().BeEquivalentTo([new AssemblyCoverage("One", 2, 4, 2, 6), new AssemblyCoverage("Two", 0, 1, 0, 0)]);
    }

    [Test]
    [Arguments(80, 70)]
    [Arguments(82, 72)]
    public async Task Should_Accept_Coverage_At_Its_Floor_Or_A_Little_Above(int lines, int branches) =>
        await CoverageFloors.Problems(Floors(80, 70), [Coverage(lines, branches)], [One]).Should().BeEmpty();

    [Test]
    public async Task Should_Name_The_Assembly_That_Is_Below_Its_Floor()
    {
        await CoverageFloors.Problems(Floors(80, 70), [new(One, 799, 1000, 700, 1000)], [One]).Single().Should().BeEqualTo($"{One} is below its floor: 79.9% of its lines are covered, and the floor is 80%.");
        await CoverageFloors.Problems(Floors(80, 70), [Coverage(80, 69)], [One]).Single().Should().BeEqualTo($"{One} is below its floor: 69.0% of its branches are covered, and the floor is 70%.");
    }

    [Test]
    public async Task Should_Ask_To_Raise_A_Floor_When_Coverage_Has_Risen() =>
        await CoverageFloors.Problems(Floors(80, 70), [Coverage(83, 70)], [One]).Single().Should().BeEqualTo($"The floor of {One} is out of date: 83.0% of its lines are covered, so raise it from 80% to 82%.");

    [Test]
    public async Task Should_Name_An_Assembly_Without_A_Floor_And_A_Floor_Without_An_Assembly()
    {
        const string renamed = "Rocket.Surgery.LaunchPad.Renamed";
        var problems = CoverageFloors.Problems(Floors(80, 70), [Coverage(80, 70, renamed)], [renamed]).ToArray();

        await problems.Length.Should().BeEqualTo(2);
        await problems[0].Should().Contain($"{renamed} has no floor");
        await problems[1].Should().Contain($"{One} has a floor and is no package");
    }

    [Test]
    public async Task Should_Name_A_Package_That_No_Test_Loads() =>
        await CoverageFloors.Problems(Floors(80, 70), [], [One]).Single().Should().BeEqualTo($"{One} isn't in the coverage report: no test project references it.");

    [Test]
    public async Task Should_Raise_Floors_And_Never_Lower_One()
    {
        var raised = CoverageFloors.Raise(Floors(80, 70), [Coverage(90, 60), Coverage(100, 0, "Rocket.Surgery.LaunchPad.New")]);

        await raised[One].Should().BeEqualTo(new CoverageFloor(89, 70));
        await raised["Rocket.Surgery.LaunchPad.New"].Should().BeEqualTo(new CoverageFloor(99, 0));
        // What is raised is accepted, and is read back as it was written.
        await CoverageFloors.Problems(raised, [Coverage(90, 70), Coverage(100, 0, "Rocket.Surgery.LaunchPad.New")], [One]).Should().BeEmpty();
        await CoverageFloors.Write(CoverageFloors.Read(CoverageFloors.Write(raised))).Should().BeEqualTo(CoverageFloors.Write(raised));
    }

    // An assembly without a branch has nothing to miss.
    [Test]
    public async Task Should_Count_Nothing_As_Covered() => await new AssemblyCoverage(One, 1, 1, 0, 0).BranchPercent.Should().BeEqualTo(100);
}
