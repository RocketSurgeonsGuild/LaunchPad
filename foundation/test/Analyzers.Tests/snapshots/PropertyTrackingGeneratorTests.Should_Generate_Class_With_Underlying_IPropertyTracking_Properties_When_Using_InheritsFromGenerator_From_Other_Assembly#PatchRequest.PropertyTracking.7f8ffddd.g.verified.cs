//HintName: Rocket.Surgery.LaunchPad.Analyzers/Rocket.Surgery.LaunchPad.Analyzers.Members.PropertyTrackingGenerator/PatchRequest.PropertyTracking.7f8ffddd.g.cs
#nullable enable
#pragma warning disable CA1002, CA1034, CA1822, CS0105, CS0612, CS0618, CS1573, CS1591, CS8602, CS8603, CS8618, CS8669
[global::System.CodeDom.Compiler.GeneratedCode("Rocket.Surgery.LaunchPad.Analyzers", "version"), global::System.Runtime.CompilerServices.CompilerGenerated]
public partial class PatchRequest
{
    [global::System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage, global::System.CodeDom.Compiler.GeneratedCode("Rocket.Surgery.LaunchPad.Analyzers", "version"), global::System.Runtime.CompilerServices.CompilerGenerated]
    [global::System.Text.Json.Serialization.JsonConverter(typeof(global::Rocket.Surgery.LaunchPad.Foundation.AssignedJsonConverter<int>))]
    public global::Rocket.Surgery.LaunchPad.Foundation.Assigned<int> Type { get; set; } = global::Rocket.Surgery.LaunchPad.Foundation.Assigned<int>.Empty(default);

    [global::System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage, global::System.CodeDom.Compiler.GeneratedCode("Rocket.Surgery.LaunchPad.Analyzers", "version"), global::System.Runtime.CompilerServices.CompilerGenerated]
    [global::System.Text.Json.Serialization.JsonConverter(typeof(global::Rocket.Surgery.LaunchPad.Foundation.AssignedJsonConverter<string>))]
    public global::Rocket.Surgery.LaunchPad.Foundation.Assigned<string> SerialNumber { get; set; } = global::Rocket.Surgery.LaunchPad.Foundation.Assigned<string>.Empty(default);

    [global::System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage, global::System.CodeDom.Compiler.GeneratedCode("Rocket.Surgery.LaunchPad.Analyzers", "version"), global::System.Runtime.CompilerServices.CompilerGenerated]
    [global::System.Text.Json.Serialization.JsonConverter(typeof(global::Rocket.Surgery.LaunchPad.Foundation.AssignedJsonConverter<string>))]
    public global::Rocket.Surgery.LaunchPad.Foundation.Assigned<string?> Nickname { get; set; } = global::Rocket.Surgery.LaunchPad.Foundation.Assigned<string?>.Empty(default);

    [global::System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage, global::System.CodeDom.Compiler.GeneratedCode("Rocket.Surgery.LaunchPad.Analyzers", "version"), global::System.Runtime.CompilerServices.CompilerGenerated]
    public record Changes
    {
        public bool Type { get; init; }
        public bool SerialNumber { get; init; }
        public bool Nickname { get; init; }
    }

    [global::System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage, global::System.CodeDom.Compiler.GeneratedCode("Rocket.Surgery.LaunchPad.Analyzers", "version"), global::System.Runtime.CompilerServices.CompilerGenerated]
    public Changes GetChangedState()
    {
        return new Changes()
        {
            Type = Type.HasValue,
            SerialNumber = SerialNumber.HasValue,
            Nickname = Nickname.HasValue
        };
    }

    [global::System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage, global::System.CodeDom.Compiler.GeneratedCode("Rocket.Surgery.LaunchPad.Analyzers", "version"), global::System.Runtime.CompilerServices.CompilerGenerated]
    public global::Request ApplyChanges(global::Request state)
    {
        if (Type.HasValue)
        {
            state.Type = Type!;
        }

        if (SerialNumber.HasValue)
        {
            state.SerialNumber = SerialNumber!;
        }

        if (Nickname.HasValue)
        {
            state.Nickname = Nickname!;
        }

        ResetChanges();
        return state;
    }

    [global::System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage, global::System.CodeDom.Compiler.GeneratedCode("Rocket.Surgery.LaunchPad.Analyzers", "version"), global::System.Runtime.CompilerServices.CompilerGenerated]
    public PatchRequest ResetChanges()
    {
        Type = global::Rocket.Surgery.LaunchPad.Foundation.Assigned<int>.Empty(Type);
        SerialNumber = global::Rocket.Surgery.LaunchPad.Foundation.Assigned<string>.Empty(SerialNumber);
        Nickname = global::Rocket.Surgery.LaunchPad.Foundation.Assigned<string?>.Empty(Nickname);
        return this;
    }

    [global::System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage, global::System.CodeDom.Compiler.GeneratedCode("Rocket.Surgery.LaunchPad.Analyzers", "version"), global::System.Runtime.CompilerServices.CompilerGenerated]
    void global::Rocket.Surgery.LaunchPad.Foundation.IPropertyTracking<global::Request>.ResetChanges()
    {
        ResetChanges();
    }

    [global::System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage, global::System.CodeDom.Compiler.GeneratedCode("Rocket.Surgery.LaunchPad.Analyzers", "version"), global::System.Runtime.CompilerServices.CompilerGenerated]
    public static global::PatchRequest TrackChanges(global::Request value, global::System.Guid id) => new global::PatchRequest()
    {
        Id = id,
        Type = global::Rocket.Surgery.LaunchPad.Foundation.Assigned<int>.Empty(value.Type),
        SerialNumber = global::Rocket.Surgery.LaunchPad.Foundation.Assigned<string>.Empty(value.SerialNumber),
        Nickname = global::Rocket.Surgery.LaunchPad.Foundation.Assigned<string?>.Empty(value.Nickname)
    };
}
#pragma warning restore CA1002, CA1034, CA1822, CS0105, CS0612, CS0618, CS1573, CS1591, CS8602, CS8603, CS8618, CS8669
#nullable restore
