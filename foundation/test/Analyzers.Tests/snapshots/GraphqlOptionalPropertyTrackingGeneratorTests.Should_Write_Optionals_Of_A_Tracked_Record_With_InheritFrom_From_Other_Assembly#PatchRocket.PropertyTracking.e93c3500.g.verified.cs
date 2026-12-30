//HintName: Rocket.Surgery.LaunchPad.Analyzers/Rocket.Surgery.LaunchPad.Analyzers.Members.PropertyTrackingGenerator/PatchRocket.PropertyTracking.e93c3500.g.cs
#nullable enable
#pragma warning disable CA1002, CA1034, CA1822, CS0105, CS0612, CS0618, CS1573, CS1591, CS8602, CS8603, CS8618, CS8669
[global::System.CodeDom.Compiler.GeneratedCode("Rocket.Surgery.LaunchPad.Analyzers", "version"), global::System.Runtime.CompilerServices.CompilerGenerated]
public partial record PatchRocket
{
    [global::System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage, global::System.CodeDom.Compiler.GeneratedCode("Rocket.Surgery.LaunchPad.Analyzers", "version"), global::System.Runtime.CompilerServices.CompilerGenerated]
    [global::System.Text.Json.Serialization.JsonConverter(typeof(global::Rocket.Surgery.LaunchPad.Foundation.AssignedJsonConverter<global::NodaTime.Instant>))]
    public global::Rocket.Surgery.LaunchPad.Foundation.Assigned<global::NodaTime.Instant> PlannedDate { get; set; } = global::Rocket.Surgery.LaunchPad.Foundation.Assigned<global::NodaTime.Instant>.Empty(default);

    [global::System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage, global::System.CodeDom.Compiler.GeneratedCode("Rocket.Surgery.LaunchPad.Analyzers", "version"), global::System.Runtime.CompilerServices.CompilerGenerated]
    [global::System.Text.Json.Serialization.JsonConverter(typeof(global::Rocket.Surgery.LaunchPad.Foundation.AssignedJsonConverter<string>))]
    public global::Rocket.Surgery.LaunchPad.Foundation.Assigned<string> SerialNumber { get; set; } = global::Rocket.Surgery.LaunchPad.Foundation.Assigned<string>.Empty(default);

    [global::System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage, global::System.CodeDom.Compiler.GeneratedCode("Rocket.Surgery.LaunchPad.Analyzers", "version"), global::System.Runtime.CompilerServices.CompilerGenerated]
    [global::System.Text.Json.Serialization.JsonConverter(typeof(global::Rocket.Surgery.LaunchPad.Foundation.AssignedJsonConverter<int>))]
    public global::Rocket.Surgery.LaunchPad.Foundation.Assigned<int> Type { get; set; } = global::Rocket.Surgery.LaunchPad.Foundation.Assigned<int>.Empty(default);

    [global::System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage, global::System.CodeDom.Compiler.GeneratedCode("Rocket.Surgery.LaunchPad.Analyzers", "version"), global::System.Runtime.CompilerServices.CompilerGenerated]
    [global::System.Text.Json.Serialization.JsonConverter(typeof(global::Rocket.Surgery.LaunchPad.Foundation.AssignedJsonConverter<string>))]
    public global::Rocket.Surgery.LaunchPad.Foundation.Assigned<string?> Nickname { get; set; } = global::Rocket.Surgery.LaunchPad.Foundation.Assigned<string?>.Empty(default);

    [global::System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage, global::System.CodeDom.Compiler.GeneratedCode("Rocket.Surgery.LaunchPad.Analyzers", "version"), global::System.Runtime.CompilerServices.CompilerGenerated]
    public record Changes
    {
        public bool PlannedDate { get; init; }
        public bool SerialNumber { get; init; }
        public bool Type { get; init; }
        public bool Nickname { get; init; }
    }

    [global::System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage, global::System.CodeDom.Compiler.GeneratedCode("Rocket.Surgery.LaunchPad.Analyzers", "version"), global::System.Runtime.CompilerServices.CompilerGenerated]
    public Changes GetChangedState()
    {
        return new Changes()
        {
            PlannedDate = PlannedDate.HasValue,
            SerialNumber = SerialNumber.HasValue,
            Type = Type.HasValue,
            Nickname = Nickname.HasValue
        };
    }

    [global::System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage, global::System.CodeDom.Compiler.GeneratedCode("Rocket.Surgery.LaunchPad.Analyzers", "version"), global::System.Runtime.CompilerServices.CompilerGenerated]
    public global::Request ApplyChanges(global::Request state)
    {
        if (PlannedDate.HasValue)
        {
            state = state with
            {
                PlannedDate = PlannedDate!
            };
        }

        if (SerialNumber.HasValue)
        {
            state = state with
            {
                SerialNumber = SerialNumber!
            };
        }

        if (Type.HasValue)
        {
            state = state with
            {
                Type = Type!
            };
        }

        if (Nickname.HasValue)
        {
            state = state with
            {
                Nickname = Nickname!
            };
        }

        ResetChanges();
        return state;
    }

    [global::System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage, global::System.CodeDom.Compiler.GeneratedCode("Rocket.Surgery.LaunchPad.Analyzers", "version"), global::System.Runtime.CompilerServices.CompilerGenerated]
    public PatchRocket ResetChanges()
    {
        PlannedDate = global::Rocket.Surgery.LaunchPad.Foundation.Assigned<global::NodaTime.Instant>.Empty(PlannedDate);
        SerialNumber = global::Rocket.Surgery.LaunchPad.Foundation.Assigned<string>.Empty(SerialNumber);
        Type = global::Rocket.Surgery.LaunchPad.Foundation.Assigned<int>.Empty(Type);
        Nickname = global::Rocket.Surgery.LaunchPad.Foundation.Assigned<string?>.Empty(Nickname);
        return this;
    }

    [global::System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage, global::System.CodeDom.Compiler.GeneratedCode("Rocket.Surgery.LaunchPad.Analyzers", "version"), global::System.Runtime.CompilerServices.CompilerGenerated]
    void global::Rocket.Surgery.LaunchPad.Foundation.IPropertyTracking<global::Request>.ResetChanges()
    {
        ResetChanges();
    }

    [global::System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage, global::System.CodeDom.Compiler.GeneratedCode("Rocket.Surgery.LaunchPad.Analyzers", "version"), global::System.Runtime.CompilerServices.CompilerGenerated]
    public static global::PatchRocket TrackChanges(global::Request value, global::System.Guid id) => new global::PatchRocket()
    {
        Id = id,
        PlannedDate = global::Rocket.Surgery.LaunchPad.Foundation.Assigned<global::NodaTime.Instant>.Empty(value.PlannedDate),
        SerialNumber = global::Rocket.Surgery.LaunchPad.Foundation.Assigned<string>.Empty(value.SerialNumber),
        Type = global::Rocket.Surgery.LaunchPad.Foundation.Assigned<int>.Empty(value.Type),
        Nickname = global::Rocket.Surgery.LaunchPad.Foundation.Assigned<string?>.Empty(value.Nickname)
    };
}
#pragma warning restore CA1002, CA1034, CA1822, CS0105, CS0612, CS0618, CS1573, CS1591, CS8602, CS8603, CS8618, CS8669
#nullable restore
