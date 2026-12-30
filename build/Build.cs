#!/usr/bin/env dotnet
#:sdk Joinery.Dovetail.Sdk
#:package Sourcy.Git
#:package Sourcy.DotNet
#:package Rocket.Surgery.ModularPipelines.Extensions
#:package YamlDotNet
#:include ./Samples.cs
#:include ./Coverage.cs
#:include ./CoverageFloors.cs
#:property JsonSerializerIsReflectionEnabledByDefault=true
#:property ExperimentalFileBasedProgramEnableTransitiveDirectives=true

using Build;
using ModularPipelines;
using ModularPipelines.Options;

// Joinery.Dovetail.ModularPipelines and Specular are direct references because their generators write ConfigureDovetail() and the
// module scan into this build host; they don't flow through Rocket.Surgery.ModularPipelines.Extensions. Their versions are the
// repository's (Directory.Packages.props). Dovetail reads the settings (appsettings.yaml) from this file's folder.
// YamlDotNet is a direct reference only to lift the vulnerable version Extensions brings (Directory.Packages.props says when it can go).
var builder = Pipeline.CreateBuilder(args);
// A module that fails no longer cancels the ones that don't need it, so the tests still report when the docs fail. The pipeline fails at the end.
builder.ConfigureOptions(options => options with { FailureMode = FailureMode.ContinueOnFailure });
await using var pipeline = await builder.ConfigureDovetail();
await pipeline.RunAsync();
