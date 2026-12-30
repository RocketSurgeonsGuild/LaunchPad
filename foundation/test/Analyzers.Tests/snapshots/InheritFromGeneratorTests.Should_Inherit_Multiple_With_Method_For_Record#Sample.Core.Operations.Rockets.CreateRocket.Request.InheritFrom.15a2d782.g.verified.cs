//HintName: Rocket.Surgery.LaunchPad.Analyzers/Rocket.Surgery.LaunchPad.Analyzers.InheritFromGenerator/Sample.Core.Operations.Rockets.CreateRocket.Request.InheritFrom.15a2d782.g.cs
#nullable enable
#pragma warning disable CA1002, CA1034, CA1822, CS0105, CS0612, CS0618, CS1573, CS1591, CS8602, CS8603, CS8618, CS8669
using System;
using Keryx;
using Rocket.Surgery.LaunchPad.Foundation;
using System.Collections.Immutable;

namespace Sample.Core.Operations.Rockets
{
    public static partial class CreateRocket
    {
        [System.CodeDom.Compiler.GeneratedCode("Rocket.Surgery.LaunchPad.Analyzers", "version"), System.Runtime.CompilerServices.CompilerGenerated]
        public partial record Request
        {
            public string SerialNumber { get; set; }
            public ImmutableArray<string> Items { get; set; }

            public Request With(Model value) => this with
            {
                SerialNumber = value.SerialNumber,
                Items = value.Items
            };
            public string OtherNumber { get; set; }

            public Request With(Other value) => this with
            {
                OtherNumber = value.OtherNumber
            };
        }
    }
}
#pragma warning restore CA1002, CA1034, CA1822, CS0105, CS0612, CS0618, CS1573, CS1591, CS8602, CS8603, CS8618, CS8669
#nullable restore
