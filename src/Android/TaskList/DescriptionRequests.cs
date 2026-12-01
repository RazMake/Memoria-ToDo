using Memoria.ToDo.Shared.Tasks;

namespace Memoria.ToDo.Android.TaskList;

/// <summary>
/// What the description web view answers to each request: the page itself is Android's to load, the clone's
/// address serves what page images find, and nothing else loads. Safe to call from any thread at once.
/// </summary>
public sealed class DescriptionRequests
{
    private readonly PageImages _images;
    private readonly string _origin;

    /// <summary>Answers requests to addresses that begin with cloneAddress as written, from images.</summary>
    /// <exception cref="ArgumentNullException">An argument is null.</exception>
    /// <exception cref="ArgumentException">cloneAddress isn't absolute.</exception>
    public DescriptionRequests(PageImages images, Uri cloneAddress)
    {
        ArgumentNullException.ThrowIfNull(images);
        ArgumentNullException.ThrowIfNull(cloneAddress);
        if (!cloneAddress.IsAbsoluteUri)
        {
            throw new ArgumentException("The clone address must be absolute.", nameof(cloneAddress));
        }

        _images = images;
        _origin = cloneAddress.GetLeftPart(UriPartial.Authority) + "/";
    }

    /// <summary>
    /// The answer to a request with this method for address, the full address as the web view gives it.
    /// Null when forMainFrame, so the web view loads the page itself. For an address that begins with cloneAddress
    /// as written and has no query or fragment: what images find for its path, as the address spells it, undecoded.
    /// For anything else, an address that isn't absolute included: 404 with no content.
    /// </summary>
    /// <exception cref="ArgumentNullException">method or address is null.</exception>
    public PageImage? Answer(string method, string address, bool forMainFrame)
    {
        ArgumentNullException.ThrowIfNull(method);
        ArgumentNullException.ThrowIfNull(address);
        if (forMainFrame)
        {
            return null;
        }

        return address.StartsWith(_origin, StringComparison.Ordinal) && address.AsSpan().IndexOfAny('?', '#') < 0
            ? _images.Find(method, string.Concat("/", address.AsSpan(_origin.Length)))
            : new PageImage(404, null, null);
    }
}
