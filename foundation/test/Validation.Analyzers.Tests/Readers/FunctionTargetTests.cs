using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Rocket.Surgery.LaunchPad.Analyzers.Validation.Model;
using Rocket.Surgery.LaunchPad.Generation;

namespace Validation.Analyzers.Tests.Readers;

/// <summary>What a <c>Validate</c> may declare rules for.</summary>
public class FunctionTargetTests : FunctionReaderTest
{
    private static (FunctionTarget? Target, DiagnosticInfo? Problem) Read(string source)
    {
        var model = Compile(source);
        var method = model.GetDeclaredSymbol(Validate(model))!;
        return FunctionTarget.Read(method, ( (INamedTypeSymbol)method.Parameters[0].Type ).TypeArguments[0], Location.None, model.Compilation);
    }

    [Test]
    [Arguments("public static partial class Rules { private static void Validate(IValidationBuilder<Request> v) { } }", "Request", false, false)]
    [Arguments("public partial class Rules : IValidatorDefinition<Request> { public void Validate(IValidationBuilder<Request> v) { } }", "Request", true, false)]
    [Arguments("public partial interface IRules { private static void Validate(IValidationBuilder<Uri> v) { } }", "Uri", false, true)]
    // Static, so not the one the interface asks for.
    [Arguments("public partial class Rules { public static void Validate(IValidationBuilder<Engine> v, TimeProvider time) { } }", "Engine", false, false)]
    public async Task Should_Read_What_A_Function_Or_Class_Validates(string source, string type, bool isClassValidator, bool isForeign)
    {
        var (target, problem) = Read(source);

        await problem.Should().BeNull();
        await target!.Type.Name.Should().BeEqualTo(type);
        await target.IsClassValidator.Should().BeEqualTo(isClassValidator);
        await target.IsForeign.Should().BeEqualTo(isForeign);
    }

    [Test]
    [Arguments("public partial class Rules { private void Validate(IValidationBuilder<Request> v) { } }", "LPAD3108: Validate declares rules only as a static method")]
    [Arguments("public static class Rules { private static void Validate(IValidationBuilder<Request> v) { } }", "LPAD3109: 'Rules' must be partial")]
    [Arguments("public class Outer { public static partial class Rules { private static void Validate(IValidationBuilder<Request> v) { } } }", "LPAD3109: 'Rules' must be partial")]
    [Arguments("public static partial class Rules<T> { private static void Validate(IValidationBuilder<Request> v) { } }", "LPAD3109: 'Rules' must be partial")]
    [Arguments("public partial class Outer { private static partial class Rules { private static void Validate(IValidationBuilder<Request> v) { } } }", "LPAD3109: 'Rules' must be partial")]
    // A struct can have rule methods, but no class validator: it isn't made by the container.
    [Arguments("public partial struct Rules : IValidatorDefinition<Request> { public void Validate(IValidationBuilder<Request> v) { } }", "LPAD3109: 'Rules' must be partial")]
    [Arguments("public static partial class Rules { private static void Validate(IValidationBuilder<DayOfWeek> v) { } }", "LPAD3110: Validate declares rules for 'DayOfWeek', which is not a class")]
    [Arguments("public static partial class Rules { private static void Validate(IValidationBuilder<int[]> v) { } }", "LPAD3110: Validate declares rules for 'int[]', which is not a class")]
    [Arguments("public static partial class Rules { private static void Validate(IValidationBuilder<List<int>> v) { } }", "LPAD3101: 'List<int>' has rules")]
    [Arguments("public static partial class Rules { private sealed class Hidden; private static void Validate(IValidationBuilder<Hidden> v) { } }", "LPAD3102: 'Hidden' and the types that contain it must be public or internal")]
    // Its validator is LaunchPad's own, which runs the event's.
    [Arguments("public static partial class Rules { private static void Validate(IValidationBuilder<Launched> v) { } } public sealed class Launched : Rocket.Surgery.LaunchPad.Events.IReceivedEvent;", "LPAD3110: Validate declares rules for 'Launched', which is the request of a received event")]
    public async Task Should_Say_Why_Rules_Can_Not_Be_Declared(string source, string expected)
    {
        var (target, problem) = Read(source);

        await target.Should().BeNull();
        await Messages([problem!]).Single().Should().StartWith(expected);
    }
}
