# Contributing to LaunchPad

[`AGENTS.md`](AGENTS.md) describes the repository, how to build, test and format it, and the conventions it follows; it applies to
people as much as to agents. This file collects the procedures that touch many places at once.

## Cloning on Windows

Some paths are longer than the 260 characters Windows allows by default. Turn on long paths in Git before you clone, or the checkout stops with
`Filename too long`:

```bash
git config --global core.longpaths true
```

Windows itself has to allow them too, for the build: set `LongPathsEnabled` to 1 under
`HKLM\SYSTEM\CurrentControlSet\Control\FileSystem`, or turn on "Enable Win32 long paths" in the group policy.

## Opening one area

`LaunchPad.slnx` has every project. To work on one area, open its solution filter in your editor, or build it (`dotnet build grpc.slnf`): it has the
packages and tests of the area and every project they build on, and no other.

| Filter              | For work on                                                                                            |
| ------------------- | ------------------------------------------------------------------------------------------------------ |
| `foundation.slnf`   | Foundation, Hosting, ASP.NET Core, Authorization, Primitives, Validation, the generators and analyzers |
| `eventing.slnf`     | events: publishing, the outbox and inbox, the transports, AsyncAPI                                     |
| `grpc.slnf`         | the gRPC packages                                                                                      |
| `hotchocolate.slnf` | GraphQL, the server and the client packages                                                            |
| `openapi.slnf`      | the OpenAPI documents and their Scalar viewer                                                          |
| `sdk.slnf`          | the LaunchPad SDK and its mirrors                                                                      |
| `samples.slnf`      | the samples and their tests, with every package they use                                               |

`foundation.slnf` leaves out the tests in `foundation/test` that reference another area, and the applications and libraries only they use, as they
bring in most of the solution. Among them are `Analyzers.Tests`, most of the `Generators.*.Tests`, `Api.Functional.Tests` and
`Authorization.AspNetCore.Tests`, so a change to a generator or an analyzer isn't tested by the filter alone. Open `LaunchPad.slnx` for those, and run its tests before you push a change to
`foundation`, which every area builds on. CI always builds, tests and packs the whole solution. `sample/Sample.Sdk` has a solution of its own and is in no
filter.

The generators, analyzers and code fixes in `foundation/src/Analyzers` are one assembly, sorted into areas of their own, a folder for each: `Core`,
`Members`, `Mediator`, `Json`, `Authorization`, `Validation`, `Hosts`, `Grpc`, `HotChocolate`, `OpenApi` and `Eventing`.
[ADR-0026](docs/adr/0026-the-generators-are-one-assembly-in-areas.md) says which may use which, and `GeneratorAreaTests` in
`foundation/test/Repository.Tests` fails for any other use.

The filters are generated. After you add, move or remove a project or a reference between projects, write them again and commit them:

```bash
mise run filters
```

It asks MSBuild what each project references, since the LaunchPad SDK adds references to the samples that no project file has, and lists the projects
it leaves out of `foundation.slnf`. `foundation/test/Repository.Tests` fails when a filter is out of date or was edited by hand. With the filters beside it,
`dotnet format` and `dotnet sln` have to be told which solution to use: `dotnet format LaunchPad.slnx`, `dotnet sln LaunchPad.slnx add <project>`.

## Naming a test project

A test project is named after the package it tests: the package's ID without `Rocket.Surgery.LaunchPad.`, and `.Tests`. `Spatial.Tests` tests
`Rocket.Surgery.LaunchPad.Spatial`, all of it, its Serilog and JSON support included. A test project that covers several packages is named after
the feature they share: `RequestLogging.Tests` tests the request log, which is in `AspNetCore` and `AspNetCore.Mvc`. So you find a package's tests by
its name. The joints of `Hosting` that decide something are run in `Hosting.Joints.Tests`, as `Hosting.Tests` builds applications
of its own, which add nothing to the coverage. Three packages have theirs elsewhere: the analyzers of Primitives in `Primitives.Tests`, the MSBuild task of Foundation in `Analyzers.Tests`
and every SDK in `Sdk.Tests`.

It is in the `test` folder of the area its package is in, its folder has the same name, and so has its namespace.

## Checking a branch

hk formats and lints the files that changed. The pre-commit hook does it for what you commit; to check a branch whose changes are already
committed, say what to compare it with, as a clean working tree has no changed files and passes without checking anything:

```bash
hk check --from-ref origin/main
```

For a pull request stacked on another one, compare with the branch it is based on (`--from-ref origin/<base>`). `hk fix` takes the same option and
applies the fixes, and `hk check --all` checks every file. The C# formatter only loads analyzers that are built, so build `foundation/src/Analyzers` and
`foundation/src/Primitives.Analyzers` in Debug first.

`foundation/test/Repository.Tests` checks the settings that name files: the path filters of CI, the projects of the solution and its filters, and the
exclusions of the linters. It needs no build of LaunchPad and takes seconds:

```bash
dotnet run --project foundation/test/Repository.Tests
```

It also fails when a generator, a template or the SDK looks up a package, an assembly or a type by a name no project has, which is what
is left to correct after a rename.

### After a folder moved

A branch from before a folder moved can still have files at the old path once `main` is merged into it: Git moves the files both sides know,
but not always a new one, and a new project keeps its old path in the solution. Those files belong to no project, or are built with the wrong
settings. `foundation/test/Repository.Tests` fails for them. Run this after merging `main`, once the merge has no conflicts left and before you build:

```bash
build/scripts/move-retired-files.sh
```

It moves them to where the folder is now and corrects `LaunchPad.slnx`, and changes nothing when there is nothing to move. A file that is at the
new path as well, with other content, stays where it is for you to merge. Then build the branch: a relative path in a project that moved can
still be the old one.

A pull request that moves a folder adds a line for it to [`build/scripts/retired-folders.txt`](build/scripts/retired-folders.txt).

### The tests of the samples

They show that each sample works. What LaunchPad does is proved by the tests of its packages and by `foundation/test/Api.Functional.Tests`, so a new
behavior gets its test there and not only in a sample. One exception is left: `StrawberryShakeSerializerTests` in `Sample.Graphql.Tests`, which
needs a client and a server with the NodaTime and spatial types.

- `Sample.Minimal` and `Sample.Restful` do the same with two kinds of server. Their scenarios are written once, in `sample/test/Scenarios`; both test
  projects compile them and run them against their own server. What only one of the two does is tested in its own project.
- The other samples have smoke tests: the application starts, one read and one write work, its OpenAPI documents or GraphQL schema are checked, and so
  is the code the sample writes by hand.
- `Sample.Core.Tests` has what the handlers do that no scenario reaches, such as entity tags and idempotency keys.
- Each request of `Sample.Core` states who may send it. `AccessTests` in `Sample.Core.Tests` finds the requests by reflection and sends each as nobody and as a
  user without scopes. Those of the web samples call the endpoints, or the fields and methods, of each as nobody and list the few that anyone may open. The clients of the other tests are signed in
  (`Callers` in `Sample.Testing`).

## Moving a project or changing the shared build files

A project belongs to an area ([ADR-0023](docs/adr/0023-each-area-has-a-folder.md) says which, and which way references go), and
[`eng/Paths.props`](eng/Paths.props) says where the areas are. Moving an area takes its two properties there,
the project's entries in `LaunchPad.slnx`, a line in `build/scripts/retired-folders.txt` and `mise run filters`. Only `foundation` is named
once more, for the coverage settings in `build/appsettings.yaml`.

The settings of a project come from its kind, which its folder says ([`eng/ProjectKind.props`](eng/ProjectKind.props)): what is below the `src`
folder of an area is a package (`eng/Source.props`), below its `test` folder a test (`eng/Test.props`), and below `sample` a sample
(`eng/Sample.props`), except for `sample/test`. An application or library that tests run and that isn't one itself says so in a
`Directory.Build.props` of its own (`<LaunchPadProjectKind>Fixture</LaunchPadProjectKind>`, `eng/Fixture.props`). An area needs no
`Directory.Build` file. A project in any other folder stops the build with `LPADREPO0001`, except in `build/` and `artifacts/`, which get no more
than the settings of the root. `.editorconfig` has a section for each of the same folders.

A move, or a change to a `Directory.Build` file, should leave what is built and packed alone. Compare both before and after. Each command writes
one text file for each project or package into a new folder, and `diff` shows what changed.

What MSBuild evaluates, every property and item of every project. Restore first, as the packages bring properties too:

```bash
dotnet restore LaunchPad.slnx
dotnet run build/evaluation/evaluate-projects.cs -- /tmp/evaluated-before
# make the change, restore again
dotnet run build/evaluation/evaluate-projects.cs -- /tmp/evaluated-after
diff -r /tmp/evaluated-before /tmp/evaluated-after
```

Paths are written from the root of the repository, so a move shows as the changed paths and nothing else. Build both or neither: some projects
include files their build writes.

What the packages hold, their files, dependencies and the text of what isn't compiled:

```bash
dotnet pack LaunchPad.slnx --configuration Release --output /tmp/packages-before -p:PackageIcon= -p:GenerateSBOM=false
build/evaluation/list-packages.sh /tmp/packages-before /tmp/listed-before
```

## Adding a package or a reference

An application gets only what it uses, and one reference in a project file can undo that for everybody. So
`foundation/test/Repository.Tests/Architecture/PackageRules.cs` lists every package with its area and its rules, and `PackageArchitectureTests`
fails for a reference that breaks one, however many packages are between the two:

```
Rocket.Surgery.LaunchPad.AspNetCore.Mvc breaks 'OpenAPI documents come with their own package only (ADR-0025)':
Rocket.Surgery.LaunchPad.AspNetCore.Mvc -> Rocket.Surgery.LaunchPad.AspNetCore -> Microsoft.AspNetCore.OpenApi
```

- A new package gets a line in `Packages`, with its area and what an application that references it must not get.
- Some rules hold without a word there: a package references no other area but foundation, it brings a technology of the list `Technologies`
  only if that is in its name, OpenAPI not at all, and ASP.NET Core only if its line says `Web`. A package of events has two more.
- Its public types are in the namespace of its ID or below it. `NamespaceExceptions` has the few that aren't, each with its reason.
- A rule names the decision it is from. Change the two together.

## Coverage

CI measures what the tests of the `pipeline` job cover of each package, and of each template that decides something, and compares it with its floor in
[`build/coverage-floors.json`](build/coverage-floors.json): the least percentage of its lines and of its branches. The job fails and names the package
or the template when

- it covers less than its floor. Add a test for what is no longer covered.
- it has no floor, as a new package doesn't.
- its floor is out of date, as more is covered now. Only a pull request fails for this: two that each cover a little more can bring it about together,
  and then `main` only warns and the next pull request raises the floor.
- a floor belongs to no package or template, as after a rename. Rename the floor with it. `foundation/test/Repository.Tests` finds this one as well.
- it isn't in the report at all, as no test loads it, or no test runs a line of it.

Where a floor is missing or out of date the error ends with what the file has to say, and the `coverage` artifact of the run has it as
`coverage-floors.json`. It never lowers a floor. Lowering one, or removing that of a package that is gone, is an edit of the file by hand, which a
reviewer sees; say in the pull request why. Take the numbers from CI: a run on a dev machine may leave out the tests that need Docker, so
`mise run build` only warns there.

A floor leaves room for half a percent, and for at least two lines or branches, as what depends on timing differs a little between runs. It is out of
date when it is 2 percent below one with twice that room. So up to about 4 percent can be lost unnoticed, and more in a package of less than 400
lines.

[`foundation/test/coverage.runsettings`](foundation/test/coverage.runsettings) says what is measured: every assembly named `Rocket.Surgery.LaunchPad.*`, async methods,
iterators, local functions and lambdas included, and nothing a generator writes. The suites that build applications of their own (`Sdk.Tests`,
`Hosting.Tests` and `Sample.AppHost.Tests`) add nothing to it, and neither do the native AOT tests.

What LaunchPad writes into an application from a template is left out of the application's own report, so keep logic in a package's compiled code and
have the template call it. A template that needs a library its package doesn't reference can't always do that. One that decides something is listed
in [`eng/MeasuredTemplates.targets`](eng/MeasuredTemplates.targets), which lets it be measured in what it is written into, and has a floor by its own name, such as
`LaunchPadPrimitivesOpenApiJoint`. `MeasuredTemplateTests` in `foundation/test/Repository.Tests` fails for one that isn't listed. What different projects
cover of a line of a template counts together, but the outcomes of a branch don't: the project that covers most of them counts. The published report has
the packages only (`.netconfig`). For the templates, the summary of the run lists the lines and branches that no test reaches.

Test assemblies are not measured, but for six that run templates which no sample or test application runs as much of. The coverage tool writes the
instrumented assembly over the one a test process was started from. On Linux and macOS that crashes the process, so these projects set
`LaunchPadCoverTestAssembly`, with which the process first puts a copy of its assembly in its place
([`CoveredTestAssembly.cs`](foundation/test/Shared/CoveredTestAssembly.cs)). To measure another one, add it to the module paths of
`coverage.runsettings` and set the property; `CoveredTestAssemblyTests` compares the two.

This relies on how the coverage tool and Microsoft.Testing.Platform start a run today. If an update changes that, a suite whose tests have all passed
ends with exit code 134 or 139, often with a `BadImageFormatException`. The way out is to take the six test assemblies out of the module paths,
remove the property, and remove or lower the floors of the nine templates they are there for: `LaunchPadInboxBehavior`,
`LaunchPadJointDbContextOptionsBuilder`, `LaunchPadNotificationValidatorBehavior`, `LaunchPadOtlpExporterJoint` and
`LaunchPadSerilogOpenTelemetryJoint`, which nothing else runs, and `LaunchPadPrimitivesEntityFrameworkJoint`, `LaunchPadPrimitivesOpenApiJoint`,
`LaunchPadSerilogSystemTextJsonJoint` and `LaunchPadValidatorBehavior`, which something else runs in part.

## Stress tests

`GrpcModelConcurrencyTests` in `Api.Functional.Tests` starts many gRPC hosts at once, each time with a gRPC model that nothing has configured yet. Each round takes a few seconds, so a normal run does 5 of them. The
full 50 run every night (`.github/workflows/stress.yml`) and with:

```bash
mise run test:stress
```

Run it when you change how the gRPC generator configures the model. `LAUNCHPAD_STRESS_ROUNDS` sets another number of rounds.

## Mutation tests

Coverage says which lines ran, not whether a test would notice a mistake in them. [Stryker.NET](https://stryker-mutator.io/docs/stryker-net/introduction/) changes the code in small ways, such as `<` to `<=`, runs the tests that cover it and
reports each change that none of them noticed. `.github/workflows/mutation.yml` does that every night for the parts where a mistake is expensive.
It only reports: a low score fails nothing. It does fail when no change could be tried, or the tests crash with most of them, as then the report says nothing.

Each part is a job. Its summary has the score and the changes no test noticed, and its artifact Stryker's own report. Run one yourself, and only a
file of it, with:

```bash
mise run test:mutation idempotency
mise run test:mutation outbox --mutate "**/OutboxSender.cs"
```

The parts are `outbox`, `inbox`, `event-stores`, `authorization`, `validation` and `idempotency`. [`build/MutationTests.cs`](build/MutationTests.cs) says which files and tests belong to
each. A change that no test noticed isn't always a gap: the text of a log message needs no test. `build/stryker-config.json` names the
calls that Stryker leaves alone, such as `ConfigureAwait`.

What it doesn't cover:

- **Templates.** Stryker changes the source of a project, and a template is compiled into the application. The report of each part names its templates.
- **What generators write**, such as the validators.
- **PostgreSQL and SQL Server.** The tests of the outbox and the inbox run on SQLite only here, as each change would start the containers again. What
  matters only on the other two shows up as a change that no test noticed or ran.
- **Methods Stryker can't change.** Where the code doesn't compile with a change and Stryker can't tell which one it is, it leaves out all of the method. The report names
  the file.
- **Suites that build applications** (`Sdk.Tests`, `Hosting.Tests`), as a run for each change would take days.

## Target frameworks

LaunchPad targets .NET 11 and later. The frameworks are declared once, in [`Directory.Build.props`](Directory.Build.props):

| Property                           | Value                                        | Used by                                                                                                  |
| ---------------------------------- | -------------------------------------------- | -------------------------------------------------------------------------------------------------------- |
| `LaunchPadTargetFrameworks`        | `net11.0`, oldest first                      | every project of every area, as `<TargetFrameworks>$(LaunchPadTargetFrameworks)</TargetFrameworks>`      |
| `LaunchPadBrowserTargetFrameworks` | the same with `-browser` (`net11.0-browser`) | the WebAssembly projects (`sample/Sample.BlazorWasm`, `sample/test/Sample.BlazorWasm.Tests`)             |
| `LaunchPadLatestTargetFramework`   | the newest of them                           | the projects that build for one framework: `sdk/test/Sdk.Tests` (its host) and `foundation/test/Api/Aot` |

No project file names a framework itself, except the generators, analyzers, MSBuild task and SDK packages
(`foundation/src/Analyzers`, `foundation/src/Primitives.Analyzers`, `foundation/src/Foundation.Tasks`, the SDKs under `sdk/src`), which stay on `netstandard2.0`
because the compiler and MSBuild load them, and `sample/Sample.Sdk`, which stands for an application outside the repository.

Code never assumes exactly one framework:

- in C#, `#if NET12_0_OR_GREATER` and the like, never `#if NET11_0`;
- in MSBuild, `$([MSBuild]::IsTargetFrameworkCompatible('$(TargetFramework)', 'net12.0'))`, never `'$(TargetFramework)' == 'net11.0'`;
- in tests, read the frameworks from `Directory.Build.props` (`PinnedPackages.TargetFrameworks` in `foundation/test/Builds.TestSupport`)
  rather than listing them.

### Adding a target framework

Adding `net12.0` next to `net11.0` touches these places, in this order:

1. **`Directory.Build.props`**: append the framework, `<LaunchPadTargetFrameworks>net11.0;net12.0</LaunchPadTargetFrameworks>`. The
   browser and latest properties follow. Every project, the build's sample publish (`build/Samples.cs`) and the SDK tests'
   `TargetFrameworksAttribute` read it.
2. **The SDK**: `global.json` (and `sample/Sample.Sdk/global.json`) pin an SDK that knows the new framework, and `.config/mise.toml`
   installs it. That SDK only carries the newest runtime, so mise also installs the ASP.NET Core runtime of every older framework
   (`{ version = "11.0.x", runtime = "aspnetcore" }`), and `.github/renovate.json` gets back a custom manager for that runtime entry
   and puts it in the `dotnet monorepo` group. The CI workflows install whatever mise pins and need no change of their own.
3. **`Directory.Packages.props`**: the Microsoft packages that ship once per .NET release train (ASP.NET Core, EF Core,
   `Microsoft.Extensions.*`, `System.Text.Json` and the rest of that group) split into one item group per framework, each
   conditioned with `IsTargetFrameworkCompatible` (`!...('net12.0')` for the 11.0 line, `...('net12.0')` for the 12.0 line).
   `.github/renovate.json` gets a package rule that keeps the older group on its train (`matchCurrentVersion` `^11\.`,
   `allowedVersions` `<12.0.0`). The test scaffolding (`PinnedPackages.Version`) reads such conditions; any other condition fails
   the Hosting and SDK tests until it learns it.
4. **CI**: nothing per framework. Each test project runs once per framework of its `TargetFrameworks`, in the pipeline
   (`build.yml`) and in the package test jobs.
5. **Snapshots**: the tests that keep one snapshot per framework (`UniqueForTargetFrameworkAndVersion`, the samples' OpenAPI
   documents in `sample/test/Sample.Minimal.Tests` and `sample/test/Sample.Restful.Tests`) need a `.DotNet12_0` snapshot. `sdk/test/Sdk.Tests` and
   `foundation/test/Hosting.Tests` share one snapshot across frameworks, except where the framework is in the result
   (`HostingPackageTests.Should_Depend_On_Dovetail_Only`). Accept with `dotnet verify accept` after reviewing the diff.
6. **Code**: whatever the new framework adds or obsoletes, behind `NET12_0_OR_GREATER`.
7. **Docs**: [`Readme.md`](Readme.md), the guides under `docs/src/content/docs/` and `AGENTS.md` state the minimum; they change only
   when the oldest framework does.

Dropping the oldest framework is the same list in reverse, plus the LaunchPad SDK's minimum
(`LaunchPadMinimumTargetFramework` in `sdk/src/LaunchPad/Sdk/Rocket.Surgery.LaunchPad.TargetFramework.targets`, tested by
`sdk/test/Sdk.Tests/SdkTargetFrameworkTests.cs`), and it is a breaking change for a major release.

## Running the samples together

`sample/Sample.AppHost` is an [Aspire](https://aspire.dev) AppHost that starts the samples side by side, each on ports of its own, with
the Aspire dashboard. From the repository root (`aspire.config.json` points the Aspire CLI at it):

```bash
aspire run
```

The Aspire CLI is in `.config/mise.toml`, at the version of the `Aspire.Hosting.*` packages in `sample/Directory.Packages.props`; update
them together. The AppHost adds the samples by path and Aspire builds each one before it starts it. `Sample.Command` runs a command and
exits, so it starts only when you start it from the dashboard.

**The events sample needs Docker**: `launch-control` and `tracking` (`sample/Sample.LaunchControl`, `sample/Sample.Tracking`) send each other events
through PostgreSQL and [Floci's emulator](https://floci.io/floci-az/) of Azure Service Bus. The emulator gets the Docker socket, as it starts its
broker in a container of its own. Without Docker those containers are shown as unhealthy, the two services wait for them, and the other samples run. The
commands of `launch-control` in the dashboard launch rockets, one of them twice; the page of `tracking` shows what arrives. `sample/test/Sample.AppHost.Tests` runs the
same in CI, and is skipped without Docker anywhere else. The [guide](docs/src/content/docs/guides/events.md) takes its code from the sample, so change them together.

The two services have migrations. After a change to their models, or to LaunchPad's outbox or inbox, add one in the folder of each:

```bash
dotnet ef migrations add NAME --framework net11.0
```

### Signing in to the samples

Every request of `Sample.Core` needs a signed-in caller with a scope: `rockets:read`, `rockets:write`, `launch-records:read` or `launch-records:write`
(`sample/Sample.Core/Scopes.cs`). A request without one is answered with 401 or 403. All of this is for development only: the keys are your own user secrets, and the sign-in pages
aren't there in another environment.

**The API samples** take a bearer token. One token works for all of them, as they share their user secrets. Make it once:

```bash
dotnet user-jwts create --project sample/Sample.Minimal --audience launchpad-samples --name alice --scope rockets:read --scope rockets:write --scope launch-records:read --scope launch-records:write -o token
```

The command also writes `sample/Sample.Minimal/appsettings.Development.json` again in its own layout. Undo that before you commit.

Send it as `Authorization: Bearer <token>`, or paste it where Scalar (`/scalar`) or Nitro (`/graphql`) asks for one.

**`Sample.BlazorWasm`** calls `Sample.Minimal` and has a box for the same token at the top of the page. It keeps the token in memory, so a reload signs you out.

**`Sample.Pages` and `Sample.BlazorServer`** send you to a page on which you type any name and choose whether that person may change things or only read them.

**`Sample.Worker`** has no user. It names itself, with the scope to read rockets.

The two services of the events sample are open to everyone.

The [guide](docs/src/content/docs/guides/authorization.md) explains what each of them does. Its code for owner rules and lists is in
`foundation/test/Authorization.AspNetCore.Tests/DocumentedRules.cs`, which tests it, so change them together.

### Logs, traces and metrics

The dashboard shows the samples' logs, traces and metrics because Aspire sets `OTEL_EXPORTER_OTLP_ENDPOINT` for them: the samples
apply the LaunchPad SDK (`eng/Sample.props`), which adds OpenTelemetry and Serilog's OpenTelemetry sink, and export only when
that variable is set.
