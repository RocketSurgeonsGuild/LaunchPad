using Microsoft.EntityFrameworkCore;

namespace Rocket.Surgery.LaunchPad.Events.EntityFramework;

/// <summary>
///     The row <see cref="EventsDatabase{TContext}" /> writes and rolls back, in a table of whoever asks for the check: the outbox's lease, or the
///     inbox.
/// </summary>
/// <param name="Entity">The row. Nothing else may have its key, as two instances can check at the same moment.</param>
/// <param name="IsThereAsync">Looks for the row by its key.</param>
internal sealed record CheckRow(object Entity, Func<DbContext, CancellationToken, Task<bool>> IsThereAsync);
