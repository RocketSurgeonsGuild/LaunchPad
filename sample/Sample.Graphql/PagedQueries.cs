using HotChocolate;

using Keryx;

using Rocket.Surgery.LaunchPad.Foundation;

using Sample.Core.Domain;
using Sample.Core.Models;
using Sample.Core.Operations;
using Sample.Core.Operations.LaunchRecords;
using Sample.Core.Operations.Rockets;

namespace Sample.Graphql;

// The list operations, one page at a time, as queries. The generators write mutations only, so these fields send the requests through the
// mediator by hand and answer the page as it is; the error case is a GraphQL error, as a generated field answers it. The rockets and
// launchRecords fields of QueryType are Hot Chocolate's own connections over the database, with its filtering, sorting and projections.
// No doc comment on the class: Hot Chocolate would describe the Query type with it.
[ExtendObjectType(OperationTypeNames.Query)]
public class PagedQueries
{
    /// <summary>The rockets one page at a time, in serial number order.</summary>
    /// <param name="rocketType">The type of the rocket</param>
    /// <param name="page">The number of the page, from 1; the first page when it is null</param>
    /// <param name="pageSize">How many rockets a page holds, from 1 to 100; 10 when it is null</param>
    /// <param name="sender">The mediator.</param>
    /// <param name="cancellationToken">The request's cancellation.</param>
    public async Task<OffsetPage<RocketModel>> ListRockets(
        RocketType? rocketType,
        int? page,
        int? pageSize,
        [Service] ISender sender,
        CancellationToken cancellationToken
    ) => ValueOrError<OffsetPage<RocketModel>>(( await sender.Send(new ListRockets.Request(rocketType, page, pageSize), cancellationToken) ).Value);

    /// <summary>The launch records one page at a time.</summary>
    /// <param name="rocketType">The type of the rocket that launched them</param>
    /// <param name="page">The number of the page, from 1; the first page when it is null</param>
    /// <param name="pageSize">How many launch records a page holds, from 1 to 100; 10 when it is null</param>
    /// <param name="sender">The mediator.</param>
    /// <param name="cancellationToken">The request's cancellation.</param>
    public async Task<OffsetPage<LaunchRecordModel>> ListLaunchRecords(
        RocketType? rocketType,
        int? page,
        int? pageSize,
        [Service] ISender sender,
        CancellationToken cancellationToken
    ) => ValueOrError<OffsetPage<LaunchRecordModel>>(( await sender.Send(new ListLaunchRecords.Request(rocketType, page, pageSize), cancellationToken) ).Value);

    // The value case, or a GraphQL error for the problem: BAD_USER_INPUT with the case name and each failing member's messages.
    private static T ValueOrError<T>(object? value)
    {
        if (value.TryGetValue<T>(out var result, out var problem)) return result;
        var error = ErrorBuilder.New().SetMessage(problem.Message()).SetCode("BAD_USER_INPUT").SetExtension("case", problem.GetType().Name);
        if (problem is UnprocessableEntity { Errors.Count: > 0 } rejected)
        {
            error.SetExtension("errors", rejected.Errors.ToDictionary(z => z.Key, object? (z) => z.Value, StringComparer.Ordinal));
        }

        throw new GraphQLException(error.Build());
    }
}
