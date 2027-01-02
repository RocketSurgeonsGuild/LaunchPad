namespace Rocket.Surgery.LaunchPad.Foundation;

internal static class PageItems
{
    // protobuf-net writes a repeated member only through a collection it could add to: an array or another read-only list is copied.
    public static IReadOnlyList<T> Writable<T>(IReadOnlyList<T> items) => items is ICollection<T> { IsReadOnly: false } ? items : new List<T>(items);
}
