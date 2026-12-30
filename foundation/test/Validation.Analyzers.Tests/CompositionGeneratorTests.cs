using Rocket.Surgery.LaunchPad.Analyzers;
using Rocket.Surgery.LaunchPad.Analyzers.Validation;

namespace Validation.Analyzers.Tests;

/// <summary>
///     What the generator writes for the rules a type has from elsewhere. The members <c>[InheritFrom]</c> and <c>[Mutable]</c> write are
///     declared by hand here: their generators are another assembly's, and this one can't see what they write either.
/// </summary>
public class CompositionGeneratorTests
{
    [Test]
    public async Task Should_Run_The_Rules_Of_Base_Classes_And_Interfaces()
    {
        var result = await TestBuilder.Generate(
            """
            using Rocket.Surgery.LaunchPad.Validation;
            using Rocket.Surgery.LaunchPad.Validation.Rules;

            namespace Sample;

            [Validate]
            public interface IHasName
            {
                [NotEmpty]
                string? Name { get; }
            }

            public interface IPriced
            {
                decimal Price { get; }
            }

            [Validate]
            public abstract class Shape
            {
                [GreaterThan(0d)]
                public double Area { get; init; }
            }

            // No attribute of its own: the rules of Shape's members are read into the validator of the first type that has one.
            public abstract class Polygon : Shape
            {
                public int Sides { get; init; }
            }

            [Validate]
            public sealed class Square : Polygon, IHasName, IPriced
            {
                public string? Name { get; init; }

                [NotEmpty]
                public string? Label { get; init; }

                public decimal Price { get; init; }
            }

            public sealed class Circle : Shape;

            public readonly record struct Point(int X, int Y) : IPriced
            {
                public decimal Price => 1m;
            }

            public static partial class Rules
            {
                private static void Validate(IValidationBuilder<IPriced> v, System.TimeProvider time) =>
                    v.Ensure(x => x.Price).GreaterThan(0m).Must(price => time.GetUtcNow().Year > 2000 || price < 10m);

                private static void Validate(IValidationBuilder<Polygon> v) => v.Ensure(x => x.Sides).GreaterThan(2);
            }

            // Nothing it derives from has rules: no validator.
            public sealed class Plain : System.IDisposable
            {
                public void Dispose() { }
            }
            """,
            true
        );

        await result.ShouldCompileCleanly();
        await Verify(result);
    }

    [Test]
    public async Task Should_Carry_The_Rules_Of_Copied_Members()
    {
        var result = await TestBuilder.Generate(
            """
            using System.Threading.Tasks;
            using Rocket.Surgery.LaunchPad.Foundation;
            using Rocket.Surgery.LaunchPad.Validation;
            using Rocket.Surgery.LaunchPad.Validation.Rules;

            namespace Sample;

            public interface IPostCodes
            {
                bool Exists(string code);
                ValueTask<bool> IsServed(string code);
            }

            [Validate]
            public sealed partial class Address
            {
                [NotEmpty]
                public string? City { get; set; }

                [MaxLength(8)]
                public string? PostCode { get; set; }

                [NotEqual(Member = nameof(City))]
                public string? Country { get; set; }

                [NotEqual(Member = nameof(Notes))]
                public string? Region { get; set; }

                public string? Notes { get; set; }

                public string? Street { get; set; }

                private static void Validate(IValidationBuilder<Address> v, IPostCodes postCodes)
                {
                    v.Ensure(x => x.PostCode).Must(code => code is null || postCodes.Exists(code));
                    v.Ensure(x => x.Street).Must((address, street) => street != address.City);
                }
            }

            // Street's rule reads the whole Address, and Region's compares with Notes, which is left out: neither is carried (LPAD3112).
            [InheritFrom<Address>(Exclude = new[] { "Notes" })]
            [Validate]
            public sealed partial class ShippingAddress
            {
                [NotEmpty]
                public string? Recipient { get; set; }
            }

            public sealed partial class ShippingAddress
            {
                public string? City { get; set; }
                public string? PostCode { get; set; }
                public string? Country { get; set; }
                public string? Region { get; set; }
                public string? Street { get; set; }

                private static void Validate(IValidationBuilder<ShippingAddress> v, IPostCodes postCodes) =>
                    v.Ensure(x => x.PostCode).MustAsync(async (code, cancellationToken) => code is null || await postCodes.IsServed(code));
            }

            // Include: the rules of the members the two types share by name and type. Country is an int here, so its rule stays behind.
            public sealed class Draft
            {
                public string? City { get; set; }
                public int Country { get; set; }
            }

            public static partial class DraftRules
            {
                private static void Validate(IValidationBuilder<Draft> v) => v.Include<Address>();
            }
            """,
            true
        );

        await result.ShouldCompileCleanly();
        await Verify(result);
    }

    [Test]
    public async Task Should_Validate_A_View_Model_As_Its_Type_And_Member_By_Member()
    {
        var result = await TestBuilder.Generate(
            """
            using System.Threading.Tasks;
            using Rocket.Surgery.LaunchPad.Foundation;
            using Rocket.Surgery.LaunchPad.Validation;
            using Rocket.Surgery.LaunchPad.Validation.Rules;

            namespace Sample;

            [Validate]
            public abstract record Body
            {
                [GreaterThan(0d)]
                public double Mass { get; init; }
            }

            [Validate]
            public sealed partial record Planet([property: NotEmpty] string Name, [property: GreaterThanOrEqualTo(0)] int Moons, string? Star = null) : Body
            {
                private static void Validate(IValidationBuilder<Planet> v)
                {
                    v.Ensure(x => x.Star).Must((planet, star) => star != planet.Name);
                    v.Ensure(x => x.Name).MustAsync(async (name, cancellationToken) => { await Task.Yield(); return name != "Pluto"; });
                }
            }

            [Mutable<Planet>]
            [Validate]
            public sealed partial class PlanetModel
            {
                [MaxLength(20)]
                public string? Comment { get; set; }
            }

            // What [Mutable] writes.
            public sealed partial class PlanetModel
            {
                public string Name { get; set; } = "";
                public int Moons { get; set; }
                public string? Star { get; set; }
                public double Mass { get; set; }
                public Planet ToImmutable() => new(Name, Moons, Star) { Mass = Mass };
            }
            """,
            true
        );

        await result.ShouldCompileCleanly();
        await Verify(result);
    }

    [Test]
    public async Task Should_Read_The_Rules_Of_A_Referenced_Assembly()
    {
        var contracts = await TestBuilder
                             .Create(true)
                             .WithProjectName("Contracts")
                             .WithGenerator<ValidatorGenerator>()
                             .AddSources(
                                  """
                                  #nullable enable
                                  using System.Threading.Tasks;
                                  using Rocket.Surgery.LaunchPad.Validation;
                                  using Rocket.Surgery.LaunchPad.Validation.Rules;

                                  namespace Contracts;

                                  [Validate]
                                  public interface IHasName
                                  {
                                      [NotEmpty]
                                      string? Name { get; }
                                  }

                                  public interface IPostCodes
                                  {
                                      bool Exists(string code);
                                  }

                                  [Validate]
                                  public abstract class Vehicle
                                  {
                                      [GreaterThan(0)]
                                      public int Wheels { get; set; }
                                  }

                                  [Validate]
                                  public sealed partial class Address
                                  {
                                      [NotEmpty]
                                      public string? City { get; set; }

                                      public string? PostCode { get; set; }

                                      private static void Validate(IValidationBuilder<Address> v, IPostCodes postCodes) =>
                                          v.Ensure(x => x.PostCode).Must(code => code is null || postCodes.Exists(code));
                                  }

                                  [Validate]
                                  public sealed class Parcel
                                  {
                                      [GreaterThan(0)]
                                      public int Weight { get; set; }

                                      public string? Label { get; set; }
                                  }

                                  public sealed partial class Reservation
                                  {
                                      public string? Code { get; set; }

                                      private static void Validate(IValidationBuilder<Reservation> v) =>
                                          v.Ensure(x => x.Code).MustAsync(async (code, cancellationToken) => { await Task.Yield(); return code != "taken"; });
                                  }
                                  """
                              )
                             .Build()
                             .GenerateAsync(TestContext.Current!.Execution.CancellationToken);
        await contracts.ShouldCompileCleanly();

        var result = await TestBuilder
                          .Create(true)
                          .WithGenerator<ValidatorGenerator>()
                          .AddCompilationReferences(contracts)
                          .AddSources(
                               """
                               #nullable enable
                               using System.Threading.Tasks;
                               using Contracts;
                               using Rocket.Surgery.LaunchPad.Foundation;
                               using Rocket.Surgery.LaunchPad.Validation;
                               using Rocket.Surgery.LaunchPad.Validation.Rules;

                               namespace Sample;

                               [Validate]
                               public sealed class Car : Vehicle, IHasName
                               {
                                   public string? Name { get; set; }

                                   [InclusiveBetween(2, 5)]
                                   public int Doors { get; set; }
                               }

                               // PostCode's rule takes a service, so the validator takes Address's; City's doesn't.
                               [InheritFrom<Address>]
                               public sealed partial class ShippingAddress
                               {
                                   public string? City { get; set; }
                                   public string? PostCode { get; set; }
                               }

                               // Code's rule waits: the type is validated asynchronously only.
                               [InheritFrom<Reservation>]
                               public sealed partial class Hold
                               {
                                   public string? Code { get; set; }
                               }

                               public static partial class Rules
                               {
                                   // The application's rules for a type the library has rules for too: its validator runs both.
                                   private static void Validate(IValidationBuilder<Parcel> v) => v.Ensure(x => x.Label).NotEmpty();

                                   // A rule that waits, added to a type whose own rules do not.
                                   private static void Validate(IValidationBuilder<Address> v) =>
                                       v.Ensure(x => x.City).MustAsync(async (city, cancellationToken) => { await Task.Yield(); return city != "Atlantis"; });
                               }
                               """
                           )
                          .Build()
                          .GenerateAsync(TestContext.Current!.Execution.CancellationToken);

        await Verify(result);
    }

    [Test]
    public async Task Should_Read_The_Members_InheritFrom_And_Mutable_Write()
    {
        var result = await TestBuilder
                          .Create(true)
                          .WithGenerator<ValidatorGenerator>()
                          .WithGenerator<InheritFromGenerator>()
                          .WithGenerator<MutableGenerator>()
                          .AddSources(
                               """
                               #nullable enable
                               using System.Collections.Generic;
                               using Rocket.Surgery.LaunchPad.Foundation;
                               using Rocket.Surgery.LaunchPad.Validation;
                               using Rocket.Surgery.LaunchPad.Validation.Rules;

                               namespace Sample;

                               public sealed partial class Line
                               {
                                   public string? Text { get; set; }
                                   public int Count { get; set; }
                               }

                               public sealed partial class Address
                               {
                                   public string? City { get; set; }
                                   public string? Country { get; set; }
                                   public List<LineCopy> Lines { get; set; } = [];

                                   public static bool IsServed(string? city) => city != "Atlantis";

                                   private static void Validate(IValidationBuilder<Address> v) => v.Ensure(x => x.City).MaxLength(40);
                               }

                               [InheritFrom<Line>]
                               public sealed partial class LineCopy;

                               // Every member the rules name is one [InheritFrom] writes, down to those of the items of a collection.
                               [InheritFrom<Address>]
                               public sealed partial class ShippingAddress
                               {
                                   public bool Express { get; set; }

                                   private static void Validate(IValidationBuilder<ShippingAddress> v)
                                   {
                                       v.Ensure(x => x.City).NotEmpty().Must(IsServed).Must((address, city) => city != address.Country);
                                       v.When(x => x.Express && x.Country is not null, v => v.Ensure(x => x.Country).Length(2, 2).When(x => x.City?.Length > 0));
                                       v.When(x => x is { Country: "NZ" }, v => v.Ensure(x => x.Express).Must(express => !express));
                                       v.EnsureEach(x => x.Lines, line => line.Ensure(x => x.Text).NotEmpty().Must((item, text) => item.Count > 0));
                                   }
                               }

                               [Mutable<Planet>]
                               public sealed partial class PlanetModel;

                               public sealed record Planet(string Name, int Moons);

                               public static partial class PlanetRules
                               {
                                   private static void Validate(IValidationBuilder<PlanetModel> v) => v.Ensure(x => x.Name).NotEmpty().Must((model, name) => model.Moons >= 0);
                               }

                               // Include takes the rules of the members the two types share, whoever wrote them, and [InheritFrom] of the same
                               // type has brought Heading's already: they run once.
                               [InheritFrom<Line>]
                               public sealed partial class Heading;

                               public static partial class HeadingRules
                               {
                                   private static void Validate(IValidationBuilder<Line> v) => v.Ensure(x => x.Text).NotEmpty();
                                   private static void Validate(IValidationBuilder<Heading> v) => v.Include<Line>();
                                   private static void Validate(IValidationBuilder<Caption> v) => v.Include<LineCopy>();
                                   private static void Validate(IValidationBuilder<LineCopy> v) => v.Ensure(x => x.Count).GreaterThan(0);
                               }

                               public sealed class Caption
                               {
                                   public int Count { get; set; }
                               }
                               """
                           )
                          .Build()
                          .GenerateAsync(TestContext.Current!.Execution.CancellationToken);

        await result.ShouldCompileCleanly();
        await Verify(result);
    }

    [Test]
    public async Task Should_Say_Which_Member_Does_Not_Exist()
    {
        // Name is one [InheritFrom] leaves out, and Title one that nothing declares: the compiler says so too.
        var result = await TestBuilder
                          .Create()
                          .WithGenerator<ValidatorGenerator>()
                          .WithGenerator<InheritFromGenerator>()
                          .AddSources(
                               """
                               #nullable enable
                               using Rocket.Surgery.LaunchPad.Foundation;
                               using Rocket.Surgery.LaunchPad.Validation;
                               using Rocket.Surgery.LaunchPad.Validation.Rules;

                               namespace Sample;

                               public sealed class Source
                               {
                                   public string? Name { get; set; }
                                   public string? Code { get; set; }
                               }

                               [InheritFrom<Source>(Exclude = new[] { "Name" })]
                               public sealed partial class Copy
                               {
                                   private static void Validate(IValidationBuilder<Copy> v)
                                   {
                                       v.Ensure(x => x.Code).NotEmpty();
                                       v.Ensure(x => x.Name).NotEmpty();
                                       v.Ensure(x => x.Title).NotEmpty();
                                   }
                               }
                               """
                           )
                          .Build()
                          .GenerateAsync(TestContext.Current!.Execution.CancellationToken);

        await result.TryGetResult<ValidatorGenerator>(out var output).Should().BeTrue();
        await output!.Diagnostics.Select(z => z.Id + " on line " + z.Location.GetLineSpan().StartLinePosition.Line).Distinct().Should().BeEquivalentTo(
            ["LPAD3108 on line 19", "LPAD3108 on line 20"]
        );
    }
}
