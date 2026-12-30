//HintName: Rocket.Surgery.LaunchPad.Analyzers/Rocket.Surgery.LaunchPad.Analyzers.InheritFromGenerator/Sample.ShippingAddress.GenericInheritFrom.8fabcf4c.g.cs
#nullable enable
#pragma warning disable CA1002, CA1034, CA1822, CS0105, CS0612, CS0618, CS1573, CS1591, CS8602, CS8603, CS8618, CS8669
using System.Collections.Generic;
using Rocket.Surgery.LaunchPad.Foundation;
using Rocket.Surgery.LaunchPad.Validation;
using Rocket.Surgery.LaunchPad.Validation.Rules;

namespace Sample
{
    [System.CodeDom.Compiler.GeneratedCode("Rocket.Surgery.LaunchPad.Analyzers", "version"), System.Runtime.CompilerServices.CompilerGenerated]
    public sealed partial class ShippingAddress
    {
        public string? City { get; set; }
        public string? Country { get; set; }
        public List<LineCopy> Lines { get; set; } = [];

        public static bool IsServed(string? city) => city != "Atlantis";
        private static void Validate(IValidationBuilder<Address> v) => v.Ensure(x => x.City).MaxLength(40);
        public ShippingAddress With(Address value) => new ShippingAddress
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
