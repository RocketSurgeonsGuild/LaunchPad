using Rocket.Surgery.LaunchPad.Foundation;

namespace Sample.Graphql.Tests;

/// <summary>
///     The hand-written query fields answer an error case with the code a generated field gives it (the table of
///     <c>foundation/src/Analyzers/Mediator/UnionResults.cs</c>), the case name and the case's message.
/// </summary>
public class ProblemErrorsTests
{
    public static IEnumerable<Func<(IProblemDetailsData Problem, string Code)>> Cases()
    {
        yield return () => (new NotFound("Rocket 1 was not found"), "NOT_FOUND");
        yield return () => (new Invalid("Bad"), "BAD_USER_INPUT");
        yield return () => (new UnprocessableEntity("Bad"), "BAD_USER_INPUT");
        yield return () => (new Unauthorized("Who?"), "UNAUTHENTICATED");
        yield return () => (new Forbidden("No"), "FORBIDDEN");
        yield return () => (new Conflict("Taken"), "CONFLICT");
        yield return () => (new PreconditionFailed("Stale"), "PRECONDITION_FAILED");
    }

    [Test]
    [MethodDataSource(nameof(Cases))]
    public async Task Should_Answer_Each_Case_With_Its_Code(IProblemDetailsData problem, string code)
    {
        var error = ProblemErrors.ToGraphQLException(problem).Errors.Single();

        await error.Code.Should().BeEqualTo(code);
        await error.Message.Should().BeEqualTo(problem.Detail);
        await error.Extensions!["case"].Should().BeEqualTo(problem.GetType().Name);
    }

    [Test]
    public async Task Should_List_The_Failures_Of_A_Validation_Case()
    {
        var problem = new UnprocessableEntity("Invalid") { Errors = new Dictionary<string, ValidationError[]> { ["PageSize"] = [new("InclusiveBetween", "PageSize must be between 1 and 100")] } };

        var error = ProblemErrors.ToGraphQLException(problem).Errors.Single();

        var errors = (IReadOnlyDictionary<string, object?>)error.Extensions!["errors"]!;
        var failure = (IReadOnlyDictionary<string, object?>)( (object[])errors["PageSize"]! ).Single();
        await failure["code"].Should().BeEqualTo("InclusiveBetween");
        await failure["message"].Should().BeEqualTo("PageSize must be between 1 and 100");
    }
}
