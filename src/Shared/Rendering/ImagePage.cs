using System.Net;

namespace Memoria.ToDo.Shared.Rendering;

public static class ImagePage
{
    /// <summary>
    /// A full HTML page that shows the one image at imageAddress, fitted and centered on black, which the user
    /// can zoom up to five times. It holds no script and carries the description page's content security policy.
    /// Throws ArgumentException when cloneAddress isn't an absolute http or https address ending in "/", or when
    /// imageAddress doesn't begin with cloneAddress.
    /// </summary>
    public static string Of(string imageAddress, Uri cloneAddress)
    {
        ArgumentNullException.ThrowIfNull(imageAddress);
        CloneAddress.Check(cloneAddress);
        if (!imageAddress.StartsWith(cloneAddress.AbsoluteUri, StringComparison.Ordinal))
        {
            throw new ArgumentException("The image address must begin with the clone address.", nameof(imageAddress));
        }

        var writer = new StringWriter();
        writer.Write("<!DOCTYPE html>\n<html><head><meta charset=\"utf-8\">\n");
        writer.Write("<meta name=\"viewport\" content=\"width=device-width, initial-scale=1, maximum-scale=5\">\n");
        CloneAddress.WritePolicy(writer, cloneAddress);
        writer.Write("\n<style>html,body{height:100%;margin:0;background:#000}"
            + "body{display:flex;align-items:center;justify-content:center}"
            + "img{width:100%;height:100%;object-fit:contain}</style>\n</head><body>\n<img src=\"");
        writer.Write(WebUtility.HtmlEncode(imageAddress));
        writer.Write("\">\n</body></html>\n");
        return writer.ToString();
    }
}
