namespace Memoria.ToDo.Shared.Contacts;

/// <summary>Finds contacts by the words typed, best matches first. The contacts must already be in the order equal matches come in.</summary>
internal sealed class ContactIndex
{
    private const int StartsName = 1;
    private const int InsideName = 2;
    private const int OtherField = 3;
    private const int NoMatch = 0;

    // A word at the start of one of these fields ranks best.
    private static readonly string[] StartFieldNames = ["firstName", "nickname", "alias", "id"];

    private readonly Entry[] entries;

    public ContactIndex(IEnumerable<Contact> sorted) =>
        entries = [.. sorted.Select(contact => new Entry(contact.FullName,
            ValuesOf(contact, ContactFields.All.Where(field => StartFieldNames.Contains(field.Name))),
            ValuesOf(contact, ContactFields.All.Where(field => field.Name != "fullName" && !StartFieldNames.Contains(field.Name))),
            contact))];

    /// <summary>
    /// The contacts with every word of the text in some field, ignoring case: first those whose worst word starts a name,
    /// then those whose worst word is inside a name, then the rest, each in the order given. Everyone for blank text.
    /// </summary>
    public IReadOnlyList<Contact> Find(string text)
    {
        var words = text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        List<Contact> starts = [], inside = [], other = [];
        foreach (var entry in entries)
        {
            switch (entry.WorstRank(words))
            {
                case StartsName: starts.Add(entry.Contact); break;
                case InsideName: inside.Add(entry.Contact); break;
                case OtherField: other.Add(entry.Contact); break;
            }
        }

        starts.AddRange(inside);
        starts.AddRange(other);
        return starts;
    }

    private static string[] ValuesOf(Contact contact, IEnumerable<ContactField> fields) =>
        [.. fields.Select(field => field.TextOf(contact)).OfType<string>().Where(value => value.Length > 0)];

    private sealed record Entry(string FullName, string[] StartFields, string[] OtherFields, Contact Contact)
    {
        /// <summary>The highest rank number among the words, or <see cref="NoMatch"/> when some word matches nowhere.</summary>
        public int WorstRank(string[] words)
        {
            var worst = StartsName;
            foreach (var word in words)
            {
                var rank = RankOf(word);
                if (rank == NoMatch)
                {
                    return NoMatch;
                }

                worst = Math.Max(worst, rank);
            }

            return worst;
        }

        private int RankOf(string word)
        {
            if (StartsAWordOf(FullName, word) || StartFields.Any(field => field.StartsWith(word, StringComparison.OrdinalIgnoreCase)))
            {
                return StartsName;
            }

            if (FullName.Contains(word, StringComparison.OrdinalIgnoreCase)
                || StartFields.Any(field => field.Contains(word, StringComparison.OrdinalIgnoreCase)))
            {
                return InsideName;
            }

            return OtherFields.Any(field => field.Contains(word, StringComparison.OrdinalIgnoreCase)) ? OtherField : NoMatch;
        }

        private static bool StartsAWordOf(string text, string word)
        {
            for (var at = text.IndexOf(word, StringComparison.OrdinalIgnoreCase); at >= 0;
                at = at + 1 < text.Length ? text.IndexOf(word, at + 1, StringComparison.OrdinalIgnoreCase) : -1)
            {
                if (at == 0 || char.IsWhiteSpace(text[at - 1]))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
