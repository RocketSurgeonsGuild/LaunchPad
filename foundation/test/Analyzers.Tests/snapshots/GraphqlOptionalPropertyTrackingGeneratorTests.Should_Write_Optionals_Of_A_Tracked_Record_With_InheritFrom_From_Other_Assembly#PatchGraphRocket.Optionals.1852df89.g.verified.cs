//HintName: Rocket.Surgery.LaunchPad.Analyzers/Rocket.Surgery.LaunchPad.Analyzers.Members.GraphqlOptionalPropertyTrackingGenerator/PatchGraphRocket.Optionals.1852df89.g.cs
#nullable enable
#pragma warning disable CA1002, CA1034, CA1822, CS0105, CS0612, CS0618, CS1573, CS1591, CS8602, CS8603, CS8618, CS8669
[global::System.CodeDom.Compiler.GeneratedCode("Rocket.Surgery.LaunchPad.Analyzers", "version"), global::System.Runtime.CompilerServices.CompilerGenerated]
public partial record PatchGraphRocket
{
    [global::System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage, global::System.CodeDom.Compiler.GeneratedCode("Rocket.Surgery.LaunchPad.Analyzers", "version"), global::System.Runtime.CompilerServices.CompilerGenerated]
    public global::System.Guid Id { get; set; }

    [global::System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage, global::System.CodeDom.Compiler.GeneratedCode("Rocket.Surgery.LaunchPad.Analyzers", "version"), global::System.Runtime.CompilerServices.CompilerGenerated]
    public global::HotChocolate.Optional<global::NodaTime.Instant?> PlannedDate { get; set; }

    [global::System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage, global::System.CodeDom.Compiler.GeneratedCode("Rocket.Surgery.LaunchPad.Analyzers", "version"), global::System.Runtime.CompilerServices.CompilerGenerated]
    public global::HotChocolate.Optional<string?> SerialNumber { get; set; }

    [global::System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage, global::System.CodeDom.Compiler.GeneratedCode("Rocket.Surgery.LaunchPad.Analyzers", "version"), global::System.Runtime.CompilerServices.CompilerGenerated]
    public global::HotChocolate.Optional<int?> Type { get; set; }

    [global::System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage, global::System.CodeDom.Compiler.GeneratedCode("Rocket.Surgery.LaunchPad.Analyzers", "version"), global::System.Runtime.CompilerServices.CompilerGenerated]
    public global::HotChocolate.Optional<string?> Nickname { get; set; }

    [global::System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage, global::System.CodeDom.Compiler.GeneratedCode("Rocket.Surgery.LaunchPad.Analyzers", "version"), global::System.Runtime.CompilerServices.CompilerGenerated]
    public global::PatchRocket Create()
    {
        var value = new global::PatchRocket()
        {
            Id = Id
        };
        if (PlannedDate.HasValue)
        {
            value = value with
            {
                PlannedDate = PlannedDate.Value ?? default
            };
        }

        if (SerialNumber.HasValue)
        {
            value = value with
            {
                SerialNumber = SerialNumber.Value
            };
        }

        if (Type.HasValue)
        {
            value = value with
            {
                Type = Type.Value ?? default
            };
        }

        if (Nickname.HasValue)
        {
            value = value with
            {
                Nickname = Nickname.Value
            };
        }

        return value;
    }
}
#pragma warning restore CA1002, CA1034, CA1822, CS0105, CS0612, CS0618, CS1573, CS1591, CS8602, CS8603, CS8618, CS8669
#nullable restore
