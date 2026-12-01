using System.Net;

namespace Memoria.ToDo.Shared.Rendering;

/// <summary>What every page of the clone's content shares: the check of the clone address and the content security policy.</summary>
internal static class CloneAddress
{
    /// <summary>Throws ArgumentNullException for null, and ArgumentException unless the address is an absolute http or https address ending in "/".</summary>
    public static void Check(Uri cloneAddress)
    {
        ArgumentNullException.ThrowIfNull(cloneAddress);
        if (!cloneAddress.IsAbsoluteUri
            || !BrowserCheck.MayOpen(cloneAddress.AbsoluteUri)
            || !cloneAddress.AbsoluteUri.EndsWith('/'))
        {
            throw new ArgumentException("The clone address must be an absolute http or https address ending in \"/\".", nameof(cloneAddress));
        }
    }

    /// <summary>Writes the policy's meta tag: no script, and images only from the clone.</summary>
    public static void WritePolicy(TextWriter writer, Uri cloneAddress)
    {
        writer.Write("<meta http-equiv=\"Content-Security-Policy\" content=\"default-src 'none'; img-src ");
        writer.Write(WebUtility.HtmlEncode(cloneAddress.AbsoluteUri));
        writer.Write("; style-src 'unsafe-inline'\">");
    }
}
