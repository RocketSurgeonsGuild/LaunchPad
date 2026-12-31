//HintName: Rocket.Surgery.LaunchPad.Analyzers/Rocket.Surgery.LaunchPad.Analyzers.Members.InheritFromGenerator/Sample.ShippingAddress.GenericInheritFrom.8fabcf4c.g.cs
#nullable enable
#pragma warning disable CA1002, CA1034, CA1822, CS0105, CS0612, CS0618, CS1573, CS1591, CS8602, CS8603, CS8618, CS8669
using global::System.Collections.Generic;
using global::Rocket.Surgery.LaunchPad.Foundation;
using global::Rocket.Surgery.LaunchPad.Validation;
using global::Rocket.Surgery.LaunchPad.Validation.Rules;

namespace Sample
{
    [global::System.CodeDom.Compiler.GeneratedCode("Rocket.Surgery.LaunchPad.Analyzers", "version"), global::System.Runtime.CompilerServices.CompilerGenerated]
    public sealed partial class ShippingAddress
    {
        public string? City { get; set; }
        public string? Country { get; set; }
        public global::System.Collections.Generic.List<global::Sample.LineCopy> Lines { get; set; } = [];
        public static bool IsServed(string? city) => city != "Atlantis";
        private static void Validate(global::Rocket.Surgery.LaunchPad.Validation.IValidationBuilder<global::Sample.Address> v) => v.Ensure(x => x.City).MaxLength(40);

        public ShippingAddress With(global::Sample.Address value) => new ShippingAddress
        {
            Express = this.Express,
            City = value.City,
            Country = value.Country,
            Lines = value.Lines
        };
    }
}
#pragma warning restore CA1002, CA1034, CA1822, CS0105, CS0612, CS0618, CS1573, CS1591, CS8602, CS8603, CS8618, CS8669
#nullable restore
