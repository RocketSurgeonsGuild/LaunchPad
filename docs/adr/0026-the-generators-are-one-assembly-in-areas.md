# The generators are one assembly, sorted into areas that build on each other one way

All of LaunchPad's generators, analyzers and code fixes, except those of the domain primitives package, are one assembly, `Rocket.Surgery.LaunchPad.Analyzers`, packed into `Rocket.Surgery.LaunchPad.Foundation`. [ADR-0004](0004-one-generator-assembly.md) decided that so that mediator detection lives in one place. There is one mediator now ([ADR-0012](0012-keryx-is-the-mediator.md)), and its description is a source file any assembly can compile, so that reason is gone. We keep the one assembly for others, and sort what is in it.

## Why one assembly

- **What a generator writes depends on what a project references, not on the package the generator came with.** The JSON context manifest lists the bodies of operations, the types of events and the cases of responses; a request has its rules from Authorization, its validator from Validation and its endpoint from its host. Those parts read the same models, and as one assembly they always have the same version of them.
- **An application has one analyzer to load and one version to think of.** Several assemblies that share a core either each bring a copy of it or need one that every application keeps at the same version.
- **An unused generator costs little.** Each one looks at the few declarations that can concern it, by an attribute, an interface or a name, so a project without gRPC pays for the gRPC generators being loaded and for little else. Validation costs the most, and every feature can be turned off ([ADR-0028](0028-every-feature-has-an-off-switch.md)).

## How it is sorted

The assembly has **areas**: Core, Members, Mediator, Json, Authorization, Validation, Hosts, Grpc, HotChocolate, OpenApi, Eventing and Features. Each is a folder of `foundation/src/Analyzers`, and the namespace of a file is its folder. These are not the areas of the repository ([ADR-0023](0023-each-area-has-a-folder.md)), although the names are the same where they are about the same technology.

Which area may use which is a table in `GeneratorAreaTests` (`foundation/test/Repository.Tests`), where each area comes after all it uses, so no two can depend on each other:

| Area          | Has                                                                            | Uses                                         |
| ------------- | ------------------------------------------------------------------------------ | -------------------------------------------- |
| Core          | reading attributes and symbols, names, the code model of the generated servers | none                                         |
| Members       | `[InheritFrom]`, `[Mutable]`, property tracking                                | Core                                         |
| Mediator      | requests, responses and pages, idempotency keys, patches                       | Core                                         |
| Json          | the JSON context manifest, enum converters, what a context has to declare      | Core, Mediator                               |
| Authorization | access rules, refusals, what says who may call a host                          | Core, Mediator                               |
| Validation    | validators and validation results                                              | Core, Mediator, Members                      |
| Hosts         | what operation hosts share, Minimal API, controllers                           | Core, Members, Mediator, Json, Authorization |
| Grpc          | code-first and proto-first services                                            | Core, Mediator, Hosts                        |
| HotChocolate  | GraphQL mutations                                                              | Core, Mediator, Authorization, Hosts         |
| OpenApi       | the documents of an application                                                | Hosts                                        |
| Eventing      | event hosts, received events, design-time factories                            | Core, Json, Authorization                    |
| Features      | what uses a feature the project turned off                                     | Core, Mediator, Authorization, Validation    |

The test reads what each expression in the source stands for and answers, so a type nobody names counts as well. It also fails for a file in no area, for a namespace that isn't that of the folder, and for a line of the table nothing needs any more. The files the assembly shares with others (`foundation/src/Shared`) are in no area and use none, so every area may use them.

What two areas need goes to one that both may use. That is why the names of events are in Core, and the checks of who may call an operation host or connect to an event host are in Authorization.

## What would change this

One of these is a reason to give an area an assembly of its own. The table then says what has to come with it.

- A package without Foundation needs the area. The domain primitives are apart for that ([ADR-0008](0008-primitives-is-an-independent-strong-types-package.md)).
- The area needs a library that the others must not have to load.
- The generators nobody uses take a time in a build that can be measured.
- The area is released on its own.

## Considered options

- **An assembly for each area, in the package of its technology.** The gRPC generator would come with the gRPC package. Hosts, Mediator and Core would be loaded several times or need a package that all others reference, and two LaunchPad packages at different versions could read the same request differently.
- **An assembly for each area, all in Foundation's package.** The compiler would refuse a wrong reference instead of a test, but that is all it adds, for twelve projects.
- **One assembly without a rule.** It was that until 2.0: the event generators used the JSON check of the Minimal API generator, which used the event generators, and no area could be read by itself.

## Consequences

The full name of a generator changed with its folder. It is in the path of a file the compiler writes to disk (`EmitCompilerGeneratedFiles`), and nowhere an application names it: diagnostic IDs, severities and the generated code are the same.
