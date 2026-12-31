//HintName: Rocket.Surgery.LaunchPad.Analyzers/Rocket.Surgery.LaunchPad.Analyzers.Members.PropertyTrackingGenerator/Sample.Core.Operations.Rockets.PatchRocket.PropertyTracking.badc4b9c.g.cs
#nullable enable
#pragma warning disable CA1002, CA1034, CA1822, CS0105, CS0612, CS0618, CS1573, CS1591, CS8602, CS8603, CS8618, CS8669
namespace Sample.Core.Operations.Rockets
{
    [global::System.CodeDom.Compiler.GeneratedCode("Rocket.Surgery.LaunchPad.Analyzers", "version"), global::System.Runtime.CompilerServices.CompilerGenerated]
    public partial record PatchRocket
    {
        [global::System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage, global::System.CodeDom.Compiler.GeneratedCode("Rocket.Surgery.LaunchPad.Analyzers", "version"), global::System.Runtime.CompilerServices.CompilerGenerated]
        [global::System.Text.Json.Serialization.JsonConverter(typeof(global::Rocket.Surgery.LaunchPad.Foundation.AssignedJsonConverter<string>))]
        public global::Rocket.Surgery.LaunchPad.Foundation.Assigned<string> SerialNumber { get; set; } = global::Rocket.Surgery.LaunchPad.Foundation.Assigned<string>.Empty(default);

        [global::System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage, global::System.CodeDom.Compiler.GeneratedCode("Rocket.Surgery.LaunchPad.Analyzers", "version"), global::System.Runtime.CompilerServices.CompilerGenerated]
        [global::System.Text.Json.Serialization.JsonConverter(typeof(global::Rocket.Surgery.LaunchPad.Foundation.AssignedJsonConverter<global::Sample.Core.Operations.Rockets.RocketType>))]
        public global::Rocket.Surgery.LaunchPad.Foundation.Assigned<global::Sample.Core.Operations.Rockets.RocketType> Type { get; set; } = global::Rocket.Surgery.LaunchPad.Foundation.Assigned<global::Sample.Core.Operations.Rockets.RocketType>.Empty(default);

        [global::System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage, global::System.CodeDom.Compiler.GeneratedCode("Rocket.Surgery.LaunchPad.Analyzers", "version"), global::System.Runtime.CompilerServices.CompilerGenerated]
        [global::System.Text.Json.Serialization.JsonConverter(typeof(global::Rocket.Surgery.LaunchPad.Foundation.AssignedJsonConverter<global::NodaTime.Instant?>))]
        public global::Rocket.Surgery.LaunchPad.Foundation.Assigned<global::NodaTime.Instant?> PlannedDate { get; set; } = global::Rocket.Surgery.LaunchPad.Foundation.Assigned<global::NodaTime.Instant?>.Empty(default);

        [global::System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage, global::System.CodeDom.Compiler.GeneratedCode("Rocket.Surgery.LaunchPad.Analyzers", "version"), global::System.Runtime.CompilerServices.CompilerGenerated]
        public record Changes
        {
            public bool SerialNumber { get; init; }
            public bool Type { get; init; }
            public bool PlannedDate { get; init; }
        }

        [global::System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage, global::System.CodeDom.Compiler.GeneratedCode("Rocket.Surgery.LaunchPad.Analyzers", "version"), global::System.Runtime.CompilerServices.CompilerGenerated]
        public Changes GetChangedState()
        {
            return new Changes()
            {
                SerialNumber = SerialNumber.HasValue,
                Type = Type.HasValue,
                PlannedDate = PlannedDate.HasValue
            };
        }

        [global::System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage, global::System.CodeDom.Compiler.GeneratedCode("Rocket.Surgery.LaunchPad.Analyzers", "version"), global::System.Runtime.CompilerServices.CompilerGenerated]
        public global::Sample.Core.Operations.Rockets.Request ApplyChanges(global::Sample.Core.Operations.Rockets.Request state)
        {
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

            if (PlannedDate.HasValue)
            {
                state = state with
                {
                    PlannedDate = PlannedDate!
                };
            }

            ResetChanges();
            return state;
        }

        [global::System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage, global::System.CodeDom.Compiler.GeneratedCode("Rocket.Surgery.LaunchPad.Analyzers", "version"), global::System.Runtime.CompilerServices.CompilerGenerated]
        public PatchRocket ResetChanges()
        {
            SerialNumber = global::Rocket.Surgery.LaunchPad.Foundation.Assigned<string>.Empty(SerialNumber);
            Type = global::Rocket.Surgery.LaunchPad.Foundation.Assigned<global::Sample.Core.Operations.Rockets.RocketType>.Empty(Type);
            PlannedDate = global::Rocket.Surgery.LaunchPad.Foundation.Assigned<global::NodaTime.Instant?>.Empty(PlannedDate);
            return this;
        }

        [global::System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage, global::System.CodeDom.Compiler.GeneratedCode("Rocket.Surgery.LaunchPad.Analyzers", "version"), global::System.Runtime.CompilerServices.CompilerGenerated]
        void global::Rocket.Surgery.LaunchPad.Foundation.IPropertyTracking<global::Sample.Core.Operations.Rockets.Request>.ResetChanges()
        {
            ResetChanges();
        }

        [global::System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage, global::System.CodeDom.Compiler.GeneratedCode("Rocket.Surgery.LaunchPad.Analyzers", "version"), global::System.Runtime.CompilerServices.CompilerGenerated]
        public static global::Sample.Core.Operations.Rockets.PatchRocket TrackChanges(global::Sample.Core.Operations.Rockets.Request value) => new global::Sample.Core.Operations.Rockets.PatchRocket()
        {
            Id = value.Id,
            SerialNumber = global::Rocket.Surgery.LaunchPad.Foundation.Assigned<string>.Empty(value.SerialNumber),
            Type = global::Rocket.Surgery.LaunchPad.Foundation.Assigned<global::Sample.Core.Operations.Rockets.RocketType>.Empty(value.Type),
            PlannedDate = global::Rocket.Surgery.LaunchPad.Foundation.Assigned<global::NodaTime.Instant?>.Empty(value.PlannedDate)
        };
    }
}
#pragma warning restore CA1002, CA1034, CA1822, CS0105, CS0612, CS0618, CS1573, CS1591, CS8602, CS8603, CS8618, CS8669
#nullable restore
