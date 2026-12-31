//HintName: Rocket.Surgery.LaunchPad.Analyzers/Rocket.Surgery.LaunchPad.Analyzers.Members.InheritFromGenerator/Sample.LineCopy.GenericInheritFrom.e1e1e443.g.cs
#nullable enable
#pragma warning disable CA1002, CA1034, CA1822, CS0105, CS0612, CS0618, CS1573, CS1591, CS8602, CS8603, CS8618, CS8669
namespace Sample
{
    [global::System.CodeDom.Compiler.GeneratedCode("Rocket.Surgery.LaunchPad.Analyzers", "version"), global::System.Runtime.CompilerServices.CompilerGenerated]
    public sealed partial class LineCopy
    {
        public string? Text { get; set; }
        public int Count { get; set; }

        public LineCopy With(global::Sample.Line value) => new LineCopy
        {
            Text = value.Text,
            Count = value.Count
        };
    }
}
#pragma warning restore CA1002, CA1034, CA1822, CS0105, CS0612, CS0618, CS1573, CS1591, CS8602, CS8603, CS8618, CS8669
#nullable restore
