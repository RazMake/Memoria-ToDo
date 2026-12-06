using LibGit2Sharp;
using Memoria.ToDo.Shared.Contacts;

namespace Memoria.ToDo.Shared.Sync;

/// <summary>Reads the contact files a commit holds. Only the contact folder is walked, and only held files are read.</summary>
internal static class HeldContactFiles
{
    /// <summary>The held files of the commit's tree by path, none for a null commit.</summary>
    public static Dictionary<string, byte[]> Read(Commit? commit, IContactFileRules contacts)
    {
        var files = new Dictionary<string, byte[]>(StringComparer.Ordinal);
        if (commit?.Tree[contacts.FolderName]?.Target is Tree folder)
        {
            Walk(folder, contacts, files);
        }

        return files;
    }

    private static void Walk(Tree tree, IContactFileRules contacts, Dictionary<string, byte[]> files)
    {
        foreach (var entry in tree)
        {
            switch (entry.Target)
            {
                case Tree child:
                    Walk(child, contacts, files);
                    break;
                case Blob blob:
                    var path = entry.Path.Replace('\\', '/');
                    if (contacts.Holds(path))
                    {
                        files[path] = Bytes(blob);
                    }

                    break;
            }
        }
    }

    private static byte[] Bytes(Blob blob)
    {
        using var content = blob.GetContentStream();
        using var buffer = new MemoryStream((int)blob.Size);
        content.CopyTo(buffer);
        return buffer.ToArray();
    }
}
