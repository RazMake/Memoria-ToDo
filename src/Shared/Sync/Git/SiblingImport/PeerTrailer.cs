namespace Memoria.ToDo.Shared.Sync;

/// <summary>
/// The <c>Memoria-Synced-Peer: &lt;branch&gt; &lt;sha&gt;</c> trailer an import commit carries, naming the other app's commit
/// it imported, and the commit message that holds it.
/// </summary>
internal static class PeerTrailer
{
    private const string Key = "Memoria-Synced-Peer: ";
    private const int ShaLength = 40;

    /// <summary>The message of an import commit: a subject, a blank line, then the trailer naming the sibling's commit.</summary>
    public static string ImportMessage(string siblingBranch, string sha) =>
        $"Import .autocomplete/ from {siblingBranch}\n\n{Key}{siblingBranch} {sha}";

    /// <summary>
    /// The sha the message's trailer block names for <paramref name="branch"/>, or null. Only the last paragraph counts, and
    /// only a line of exactly this form; with several lines for the branch the last wins.
    /// </summary>
    public static string? ShaOf(string message, string branch)
    {
        if (!message.Contains(Key, StringComparison.Ordinal))
        {
            return null;
        }

        var text = message.Replace("\r\n", "\n", StringComparison.Ordinal).TrimEnd('\n');
        var blank = text.LastIndexOf("\n\n", StringComparison.Ordinal);
        if (blank < 0)
        {
            return null;
        }

        string? found = null;
        foreach (var line in text[(blank + 2)..].Split('\n'))
        {
            if (line.StartsWith(Key, StringComparison.Ordinal) && Named(line.AsSpan(Key.Length), branch) is { } sha)
            {
                found = sha;
            }
        }

        return found;
    }

    // The value is exactly "<branch> <40 lowercase hex>".
    private static string? Named(ReadOnlySpan<char> value, string branch)
    {
        if (value.Length != branch.Length + 1 + ShaLength
            || !value[..branch.Length].SequenceEqual(branch)
            || value[branch.Length] != ' ')
        {
            return null;
        }

        var sha = value[(branch.Length + 1)..];
        foreach (var c in sha)
        {
            if (c is not ((>= '0' and <= '9') or (>= 'a' and <= 'f')))
            {
                return null;
            }
        }

        return sha.ToString();
    }
}
