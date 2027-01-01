using Rocket.Surgery.LaunchPad.Events;

namespace Events.Producers.Tests;

/// <summary>
///     An application taken for its build would receive nothing and send nothing, without a word. <c>SdkDocumentBuildTests</c> has the build
///     itself.
/// </summary>
public class DocumentBuildTests
{
    private const string Tool = "GetDocument.Insider, Version=11.0.1.0, Culture=neutral, PublicKeyToken=";

    [Test]
    public async Task Should_Know_The_Tool_Of_The_Build() => await DocumentBuild.IsTool(new(Tool + "adb9793829ddae60")).Should().BeTrue();

    [Test]
    [Arguments("Launch.Control")]
    [Arguments("GetDocument.Insider")]
    [Arguments(Tool + "null")]
    [Arguments(Tool + "7cec85d7bea7798e")]
    [Arguments("Launch.Control, Version=11.0.1.0, Culture=neutral, PublicKeyToken=adb9793829ddae60")]
    [Arguments("dotnet-getdocument, Version=11.0.1.0, Culture=neutral, PublicKeyToken=adb9793829ddae60")]
    public async Task Should_Not_Take_An_Application_For_Its_Build(string program) => await DocumentBuild.IsTool(new(program)).Should().BeFalse();

    // As in a process native code starts.
    [Test]
    public async Task Should_Not_Take_A_Process_Without_A_Program_For_A_Build() => await DocumentBuild.IsTool(null).Should().BeFalse();

    [Test]
    public async Task Should_Not_Be_Running_In_A_Test() => await DocumentBuild.IsRunning.Should().BeFalse();
}
