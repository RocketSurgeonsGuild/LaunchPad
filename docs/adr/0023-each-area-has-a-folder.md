# Each area of the repository has a folder, and foundation is below them all

The repository has a folder for each **area**, with the packages in `src` and their tests in `test`: `foundation`, `eventing`, `grpc`, `hotchocolate`, `openapi` and `sdk`. The samples count as one more, in `sample`, with their tests in `sample/test`. Until 2.0 all packages were in one `src` folder and all tests in one `test` folder, 41 packages and 50 test projects side by side, and nothing said which of them belong together or which may build on which.

Someone who works on an area finds its code and its tests in one place. CI, the owners of code and a coverage floor can name an area by its folder.

## Which way references go

- **Every area may reference `foundation`.**
- **No package in `foundation` references another area.** `PackageArchitectureTests` in `foundation/test/Repository.Tests` fails for one that does, directly or through another package, and shows the chain of references. `AreaTests` fails where foundation compiles or imports a file of another area.
- **An area references another area only for a package that joins the two**, and never so that two areas reference each other. No package does so today, so the same test fails for the first one: its rule in `PackageRules` changes with it.
- **A test may reference any area.** Tests that cover several areas are in `foundation/test`, among them the repository's own tests and the native AOT check.

`foundation` is what an application can't do without or what more than one area needs: Foundation, Hosting, the ASP.NET Core packages, Authorization, Entity Framework, Primitives, NodaTime, Spatial, Validation and the analyzers.

## Where a package goes that joins two technologies

It goes with the technology it integrates, not with the feature of LaunchPad it brings there. `Validation.HotChocolate`, `NodaTime.HotChocolate` and `Authorization.HotChocolate` are in `hotchocolate`, and `Validation.Grpc` is in `grpc`. In `foundation`, `Validation.HotChocolate` would sit below the area it is about, and the first reference to `HotChocolate` would make the two depend on each other.

An integration with ASP.NET Core or Blazor is in `foundation`, as those have no area of their own. An event transport is in `eventing`, whatever it is built on.

## What names a folder

`eng/Paths.props` has the folders of each area as properties, and project files name another area by them. Scripts, workflows and tests find a project by its name. So a move takes the area's lines there, its entries in `LaunchPad.slnx`, the solution filters (`mise run filters`) and a line in `build/scripts/retired-folders.txt`, which moves what an older branch still adds to the old folder. Moving `foundation` also takes the path of the coverage settings in `build/appsettings.yaml`. A new area needs no build files of its own: the kind of a project comes from the `src` or `test` folder it is in (`eng/ProjectKind.props`).

The names of packages and namespaces say nothing about areas, and a move changes neither.

## Considered options

- **One `src` and one `test` folder, with an area folder in each** (`src/grpc`, `test/grpc`). It says what belongs together, but the code and the tests of an area stay apart, and a rule for an area needs two paths.
- **A repository for each area.** The packages are released together at one version and change together. Several repositories would turn one change into a chain of releases.
- **Only a rule about references, without folders.** The rule would need a list of which project is in which area, which is what a folder says by itself.

## Consequences

Git follows the renames in `git log --follow` and `git blame`, but a link to a file on `main` from before the move is dead. A branch from before the move can bring a file back at the old path without a conflict; `RetiredFolderTests` fails for it and `build/scripts/move-retired-files.sh` moves it. Paths got up to 13 characters longer, and Windows needs long paths turned on in Git, as [`CONTRIBUTING.md`](../../CONTRIBUTING.md) says.
