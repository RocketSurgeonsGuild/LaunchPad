namespace Sample.Core.Domain;

/// <summary>
///     An entity whose version changes every time it is saved: its models carry it as their entity tag (<c>[ETag]</c>), and the requests that
///     change it send back the version they read (<c>[IfMatch]</c>), so a change made since answers PreconditionFailed
///     (docs/adr/0015-entity-tags-are-explicit-members.md).
/// </summary>
/// <remarks>
///     SQLite has no row version, so <see cref="RocketDbContext" /> gives the entity a new version when it is added or changed, and the version
///     is a concurrency token: a save whose version changed since the entity was read throws <c>DbUpdateConcurrencyException</c>.
/// </remarks>
public interface IVersioned
{
    /// <summary>The version of the entity, new every time it is saved.</summary>
    Guid Version { get; set; }
}
