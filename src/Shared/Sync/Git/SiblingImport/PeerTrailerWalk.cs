using LibGit2Sharp;

namespace Memoria.ToDo.Shared.Sync;

/// <summary>Finds the peer trailers on a branch's history. Reads commits only, never files.</summary>
internal static class PeerTrailerWalk
{
    /// <summary>
    /// Walks back from <paramref name="tip"/> through every parent, stopping each path at its first commit with a trailer for
    /// <paramref name="peerBranch"/>. Returns each commit those trailers name, with every commit that carries a trailer naming it.
    /// </summary>
    public static Dictionary<string, List<string>> Find(Commit? tip, string peerBranch)
    {
        var named = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        if (tip is null)
        {
            return named;
        }

        var seen = new HashSet<ObjectId> { tip.Id };
        var pending = new Stack<Commit>();
        pending.Push(tip);
        while (pending.Count > 0)
        {
            var commit = pending.Pop();
            if (PeerTrailer.ShaOf(commit.Message, peerBranch) is { } sha)
            {
                if (!named.TryGetValue(sha, out var carriers))
                {
                    named[sha] = carriers = [];
                }

                carriers.Add(commit.Sha);
                continue;
            }

            foreach (var parent in commit.Parents)
            {
                if (seen.Add(parent.Id))
                {
                    pending.Push(parent);
                }
            }
        }

        return named;
    }
}
