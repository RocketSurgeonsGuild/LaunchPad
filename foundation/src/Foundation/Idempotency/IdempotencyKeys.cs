using System.Security.Cryptography;
using System.Text;

namespace Rocket.Surgery.LaunchPad.Foundation;

/// <summary>Which idempotency keys are taken, and what one is stored under.</summary>
internal static class IdempotencyKeys
{
    /// <summary>The longest key a caller may send.</summary>
    private const int MaxLength = 255;

    // Fits HybridCache, whose keys have 1024 characters at most, and an index of a database, where 450 of two bytes are the most SQL Server takes.
    private const int MaxStoreLength = 450;

    /// <summary>What is wrong with a key, or null when it is taken.</summary>
    /// <param name="key">The key.</param>
    /// <returns>What to answer.</returns>
    public static string? Problem(string key)
    {
        if (key.Length > MaxLength) return "The idempotency key is too long: it may have 255 characters at most.";

        for (var index = 0; index < key.Length; index++)
        {
            if (char.IsControl(key[index])) return "The idempotency key has a control character in it.";
        }

        return IsBroken(key) ? "The idempotency key is not valid Unicode text." : null;
    }

    /// <summary>Whether a text has half a character in it, which every store would write as the same replacement character.</summary>
    /// <param name="text">The text.</param>
    /// <returns>Whether it has.</returns>
    public static bool IsBroken(string text)
    {
        for (var index = 0; index < text.Length; index++)
        {
            if (!char.IsSurrogate(text[index])) continue;
            if (!char.IsSurrogatePair(text, index)) return true;
            index++;
        }

        return false;
    }

    /// <summary>
    ///     What the entry of a key is stored under: <c>{operation}:{key}</c> for a request with no caller, <c>{operation}@{caller}:{key}</c> for one
    ///     with a caller, and a hash of that where it is longer than 450 characters.
    /// </summary>
    /// <param name="operation">The operation.</param>
    /// <param name="caller">The caller, if there is one.</param>
    /// <param name="key">The key.</param>
    /// <returns>The key of the store.</returns>
    public static string StoreKey(string operation, string? caller, string key)
    {
        // The caller is escaped, so the first ':' after the '@' ends it and no caller and key can make the key of another.
        var full = string.IsNullOrEmpty(caller)
            ? string.Concat(operation, ":", key)
            : string.Concat(operation, "@", Uri.EscapeDataString(caller), ":", key);
        // No operation begins with '#', so a hash is never the key of another operation.
        return full.Length <= MaxStoreLength ? full : "#" + Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(full)));
    }
}
