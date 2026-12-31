//HintName: Rocket.Surgery.LaunchPad.Analyzers/Rocket.Surgery.LaunchPad.Analyzers.Members.InheritFromGenerator/Sample.Core.Operations.Rockets.CreateRocket.Request.InheritFrom.15a2d782.g.cs
#nullable enable
#pragma warning disable CA1002, CA1034, CA1822, CS0105, CS0612, CS0618, CS1573, CS1591, CS8602, CS8603, CS8618, CS8669
namespace Sample.Core.Operations.Rockets
{
    static partial class CreateRocket
    {
        [global::System.CodeDom.Compiler.GeneratedCode("Rocket.Surgery.LaunchPad.Analyzers", "version"), global::System.Runtime.CompilerServices.CompilerGenerated]
        public partial record Request
        {
            public string SerialNumber { get; set; }
            public global::System.Collections.Immutable.ImmutableArray<string> Items { get; set; }

            public Request With(global::Sample.Core.Operations.Rockets.CreateRocket.Model value) => this with
            {
                SerialNumber = value.SerialNumber,
                Items = value.Items
            };

            public string OtherNumber { get; set; }

            public Request With(global::Sample.Core.Operations.Rockets.CreateRocket.Other value) => this with
            {
                OtherNumber = value.OtherNumber
            };
        }
    }
}
#pragma warning restore CA1002, CA1034, CA1822, CS0105, CS0612, CS0618, CS1573, CS1591, CS8602, CS8603, CS8618, CS8669
#nullable restore
