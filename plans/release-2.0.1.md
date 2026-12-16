# Releasing 2.0.1: the manual steps

The steps of [#3078](https://github.com/RocketSurgeonsGuild/LaunchPad/issues/3078) that only a maintainer can take, on GitHub and as a
package owner on nuget.org. The migration notes are in the docs site,
[`docs/src/content/docs/guides/migrating-to-2-0.md`](../docs/src/content/docs/guides/migrating-to-2-0.md). Delete this file once every box
is ticked.

## Version

The first stable 2.0 release is **2.0.1**, not 2.0.0: nuget.org already has `2.0.1-beta.1` to `2.0.1-beta.51` (built from the 1.x code),
and a stable 2.0.0 would sort below them. `GitVersion.yml` needs no change. main computes `2.0.1-beta.<n>`, and a `v2.0.1` tag computes
`2.0.1` (checked with `dotnet-gitversion /showvariable FullSemVer` on a clone tagged at the release commit). The `v2.0.1` draft release
and milestone that `.github/workflows/draft-release.yml` keeps already carry that version.

- [ ] Rename #3078 from 2.0.0 to 2.0.1.
- [ ] Add a link to the migration notes at the top of the `v2.0.1` draft release:
      `https://rocketsurgeonsguild.github.io/LaunchPad/v2.0.1/guides/migrating-to-2-0/`. `.github/release.yml` can't add fixed text, so
      write it into the draft by hand.
- [ ] Publish the `v2.0.1` draft release, which tags main. The tag's build publishes the packages and the docs under `v2.0.1/`.

## Deprecate the removed packages on nuget.org

After the packages of 2.0.1 are on nuget.org, for each package below: nuget.org, Manage package, **Deprecation**; select **all
versions**; reason **Legacy**; set the alternate package (any version) where the table names one; and paste the message. Every ID starts
with `Rocket.Surgery.LaunchPad.`.

| Done | Package                               | Alternate package                                | Message                                                                                                                    |
| ---- | ------------------------------------- | ------------------------------------------------ | -------------------------------------------------------------------------------------------------------------------------- |
| [ ]  | `Telemetry`                           | `Rocket.Surgery.LaunchPad.Hosting`               | Removed in 2.0. Hosting's OpenTelemetry templates turn on each instrumentation and exporter the application references.    |
| [ ]  | `Serilog`                             | `Rocket.Surgery.LaunchPad.Hosting`               | Removed in 2.0. Hosting's Serilog templates turn on each sink and enricher the application references.                     |
| [ ]  | `Web.Hosting`                         | `Rocket.Surgery.LaunchPad.AspNetCore`            | Removed in 2.0. Use the Rocket.Surgery.LaunchPad.Sdk.Web SDK, which adds Hosting and AspNetCore.                           |
| [ ]  | `WebAssembly.Hosting`                 | `Rocket.Surgery.LaunchPad.Hosting`               | Removed in 2.0. Use the Rocket.Surgery.LaunchPad.Sdk.BlazorWebAssembly SDK; Hosting carries the WebAssembly templates.     |
| [ ]  | `AspNetCore.Blazor`                   | `Rocket.Surgery.LaunchPad.Validation.Blazor`     | Removed in 2.0, with FluentValidation. LaunchPad validates Blazor forms with Validation.Blazor.                            |
| [ ]  | `AspNetCore.FluentValidation.OpenApi` | `Rocket.Surgery.LaunchPad.Validation.AspNetCore` | Removed in 2.0, with FluentValidation. Validation.AspNetCore writes LaunchPad's validation rules into the OpenAPI schemas. |
| [ ]  | `AspNetCore.Spatial`                  | `Rocket.Surgery.LaunchPad.Spatial`               | Removed in 2.0. Spatial holds the NetTopologySuite support.                                                                |
| [ ]  | `Spatial.NewtonsoftJson`              | `Rocket.Surgery.LaunchPad.Spatial`               | Removed in 2.0, with Newtonsoft.Json. Spatial supports System.Text.Json.                                                   |
| [ ]  | `Foundation.NewtonsoftJson`           | none                                             | Removed in 2.0. LaunchPad supports System.Text.Json only.                                                                  |
| [ ]  | `AspNetCore.NewtonsoftJson`           | none                                             | Removed in 2.0. LaunchPad supports System.Text.Json only.                                                                  |
| [ ]  | `Mapping`                             | none                                             | Removed in 2.0. LaunchPad no longer supports AutoMapper.                                                                   |
| [ ]  | `Mapping.NewtonsoftJson`              | none                                             | Removed in 2.0. LaunchPad no longer supports AutoMapper or Newtonsoft.Json.                                                |
| [ ]  | `Functions`                           | none                                             | Removed in 2.0. LaunchPad no longer supports Azure Functions.                                                              |
| [ ]  | `Metadata`                            | none                                             | Removed in 2.0. Build information comes from Rocket.Surgery.Build.Information.                                             |
| [ ]  | `Testing`                             | none                                             | Removed in 2.0. LaunchPad ships no test package; use NodaTime.Testing or Microsoft.Extensions.TimeProvider.Testing.        |
| [ ]  | `AspNetCore.Testing`                  | none                                             | Removed in 2.0. LaunchPad ships no test package; use WebApplicationFactory or Alba directly.                               |

Append to every message: `Migration notes: https://rocketsurgeonsguild.github.io/LaunchPad/v2.0.1/guides/migrating-to-2-0/`.

Do **not** deprecate:

- `Spatial`, `Primitives`, `Analyzers` and the other packages 2.0.1 still ships. `Primitives` keeps its ID with a different design; the
  migration notes say so.
- The `FluentValidation*`, `ZeroAlloc.*` and `NodaTime*` IDs the ticket names: the first two were never published, and `NodaTime*` is
  new in 2.0.
- `Analyzers.roslyn4.0`, `.roslyn4.4` and `.roslyn4.6`: they were build variants of `Analyzers`, not packages.

## After the deprecations

- [ ] Tick the acceptance criteria of #3078 and close it.
