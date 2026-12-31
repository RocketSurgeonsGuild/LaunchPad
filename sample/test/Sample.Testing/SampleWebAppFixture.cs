using Alba;

using Rocket.Surgery.LaunchPad.AspNetCore.Testing;

using Sample.Core.Domain;

namespace Sample.Testing;

/// <summary>A sample web application on a test server, with a database of its own in memory.</summary>
/// <typeparam name="TEntryPoint">The <c>Program</c> of the application.</typeparam>
/// <param name="extensions">What else the tests of the application add to it.</param>
public class SampleWebAppFixture<TEntryPoint>(params IAlbaExtension[] extensions)
    : LaunchPadWebAppFixture<TEntryPoint>(new SqliteExtension<RocketDbContext>(), [new Callers.Extension(), .. extensions]) where TEntryPoint : class;
