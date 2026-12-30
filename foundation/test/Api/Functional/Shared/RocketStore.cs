using System.Collections.Concurrent;

namespace Api.Functional;

/// <summary>The servers' in-memory rockets.</summary>
public sealed class RocketStore
{
    private readonly ConcurrentDictionary<Guid, string> _rockets = new();
    private int _uses;

    /// <summary>How often a handler used the store: every handler of the fixtures does, so a call that never reached one leaves it as it was.</summary>
    public int Uses => Volatile.Read(ref _uses);

    public Guid Add(string name)
    {
        Interlocked.Increment(ref _uses);
        var id = Guid.NewGuid();
        _rockets[id] = name;
        return id;
    }

    public string? Find(Guid id)
    {
        Interlocked.Increment(ref _uses);
        return _rockets.TryGetValue(id, out var name) ? name : null;
    }

    public void Set(Guid id, string name)
    {
        Interlocked.Increment(ref _uses);
        _rockets[id] = name;
    }

    public bool Remove(Guid id)
    {
        Interlocked.Increment(ref _uses);
        return _rockets.TryRemove(id, out _);
    }

    public IEnumerable<(Guid Id, string Name)> All(string? name)
    {
        Interlocked.Increment(ref _uses);
        return _rockets.Where(r => name is null || r.Value == name).Select(r => (r.Key, r.Value));
    }
}
