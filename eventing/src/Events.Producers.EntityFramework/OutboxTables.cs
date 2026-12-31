using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

using Rocket.Surgery.LaunchPad.Events.EntityFramework;

namespace Rocket.Surgery.LaunchPad.Events.Producers.EntityFramework;

/// <summary>
///     The tables of the application's outboxes. Two contexts whose outbox is in the same tables would have one lease, so the events of one of them
///     were never sent.
/// </summary>
internal sealed class OutboxTables(IOptions<EventsDatabaseOptions> options)
{
    private readonly Dictionary<(string? Provider, string Server, string Database, string Table), Type> _tables = [];

    /// <summary>Checks that no other context has the tables of a context's outbox.</summary>
    /// <exception cref="InvalidOperationException">Another context has them.</exception>
    public void ThrowIfShared(DbContext context)
    {
        if (!options.Value.CheckTables) return;
        var connection = context.Database.GetDbConnection();
        foreach (var entity in (Type[])[typeof(OutboxLease), typeof(OutboxMessage)])
        {
            var table = context.Model.FindEntityType(entity)!.GetSchemaQualifiedTableName()!;
            var type = context.GetType();
            lock (_tables)
            {
                if (_tables.TryAdd((context.Database.ProviderName, connection.DataSource, connection.Database, table), type)) continue;
                var other = _tables[(context.Database.ProviderName, connection.DataSource, connection.Database, table)];
                if (other == type) continue;
                throw new InvalidOperationException(
                    $"The outboxes of {other} and {type} are both in the table {table} of one database, and only one of them would be sent. Give the outbox of one of them tables of its own in its OnModelCreating, with HasDefaultSchema, or with ToTable on OutboxMessage and OutboxLease. If their connections choose different schemas, set {nameof(EventsDatabaseOptions)}.{nameof(EventsDatabaseOptions.CheckTables)} to false."
                );
            }
        }
    }
}
