using Microsoft.CodeAnalysis;
using Rocket.Surgery.LaunchPad.Mediators;

namespace Rocket.Surgery.LaunchPad.Analyzers.Api.Core;

/// <summary>
///     Finds the mediator profile for a compilation: Keryx, when the compilation references it. The request kinds come from the table the JSON
///     context manifest shares (foundation/src/Shared/MediatorLibraries.cs).
/// </summary>
internal static class ProfileResolver
{
    private static readonly ProfileModel Keryx = new(
        MediatorLibraries.Keryx.Name,
        "global::" + MediatorLibraries.SenderType,
        MediatorLibraries.SendMethod,
        MediatorLibraries.StreamMethod,
        MediatorLibraries.UnitType,
        MediatorLibraries.Keryx.Requests.Select(r => new RequestKindModel(r.MetadataName, (RequestKind)(int)r.Shape, r.ResponseTypeArgumentIndex)).ToEquatableArray()
    );

    public static (ProfileModel? Profile, string? Problem) Resolve(Compilation compilation) =>
        MediatorLibraries.Keryx.DetectedBy.All(name => compilation.GetTypeByMetadataName(name) is { })
            ? (Keryx, null)
            : (null, "the project does not reference " + MediatorLibraries.Keryx.Name);
}
