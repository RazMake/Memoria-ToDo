using System.Text;
using Markdig;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;
using Memoria.ToDo.Shared.Platform;

namespace Memoria.ToDo.Shared.Rendering;

/// <summary>A mention: where it sits in the Markdown, "[" through ")", the contact address, the template, and the stored text: the link's text exactly as written, Markdown and backslashes included.</summary>
public sealed record Mention(int Start, int Length, string Address, string Template, string StoredText);

public static class Mentions
{
    private readonly record struct Found(Mention Mention, int LabelEnd);

    /// <summary>Every mention in the Markdown, in order.</summary>
    public static IReadOnlyList<Mention> In(string markdown, bool title)
    {
        ArgumentNullException.ThrowIfNull(markdown);
        return Scan(markdown, title).ConvertAll(f => f.Mention);
    }

    /// <summary>The mentions that show as chips, in order: each of <see cref="In"/>'s whose own Markdown holds no line break, since a chip is one piece of one line. A mention across a line break stays Markdown.</summary>
    public static IReadOnlyList<Mention> Chips(string markdown, bool title)
    {
        var mentions = In(markdown, title);
        return [.. mentions.Where(mention => markdown.AsSpan(mention.Start, mention.Length).IndexOfAny('\r', '\n') < 0)];
    }

    /// <summary>The Markdown with each mention's text swapped for the callback's, put in unchanged: the callback's text must already fit a link's text, so its Markdown styles the mention. Null keeps the stored text.</summary>
    public static string WithTexts(string markdown, bool title, Func<Mention, string?> textOf)
    {
        ArgumentNullException.ThrowIfNull(markdown);
        ArgumentNullException.ThrowIfNull(textOf);

        StringBuilder? result = null;
        var copied = 0;
        foreach (var found in Scan(markdown, title))
        {
            if (textOf(found.Mention) is not { } text)
            {
                continue;
            }

            var labelStart = found.Mention.Start + 1;
            result ??= new StringBuilder(markdown.Length + text.Length);
            result.Append(markdown, copied, labelStart - copied);
            result.Append(text);
            copied = found.LabelEnd;
        }

        return result?.Append(markdown, copied, markdown.Length - copied).ToString() ?? markdown;
    }

    /// <summary>The range from <paramref name="start"/> to <paramref name="end"/>, widened to cover each mention it touches, so a deletion that touches a chip removes the whole mention. A range touches a mention when they share a character, or when it is empty and strictly inside the mention; one that only meets a mention's edge doesn't touch it.</summary>
    /// <exception cref="ArgumentOutOfRangeException">start is negative, or end is before start.</exception>
    public static (int Start, int End) Widened(IReadOnlyList<Mention> mentions, int start, int end)
    {
        ArgumentNullException.ThrowIfNull(mentions);
        ArgumentOutOfRangeException.ThrowIfNegative(start);
        ArgumentOutOfRangeException.ThrowIfLessThan(end, start);

        var (from, to) = (start, end);
        foreach (var mention in mentions)
        {
            var mentionEnd = mention.Start + mention.Length;
            var touches = start == end
                ? mention.Start < start && start < mentionEnd
                : start < mentionEnd && mention.Start < end;
            if (touches)
            {
                from = Math.Min(from, mention.Start);
                to = Math.Max(to, mentionEnd);
            }
        }

        return (from, to);
    }

    /// <summary>An offset strictly inside a mention moved to the mention's nearer edge, or its end on a tie, so a cursor never sits inside a chip. Any other offset comes back unchanged.</summary>
    public static int Outside(IReadOnlyList<Mention> mentions, int offset)
    {
        ArgumentNullException.ThrowIfNull(mentions);
        foreach (var mention in mentions)
        {
            var mentionEnd = mention.Start + mention.Length;
            if (mention.Start < offset && offset < mentionEnd)
            {
                return offset - mention.Start < mentionEnd - offset ? mention.Start : mentionEnd;
            }
        }

        return offset;
    }

    /// <summary>A link is a mention when it is an inline link (its address is written beside its text, not in a reference definition) to a contact, names a template in its title, and its text holds no image.</summary>
    internal static bool IsMention(LinkInline link) =>
        !link.IsImage
        && link.Reference is null
        && !string.IsNullOrEmpty(link.Title)
        && link.Url is { } url
        && ContactAddress.AliasOf(url) is not null
        && !link.Descendants<LinkInline>().Any(inner => inner.IsImage);

    private static List<Found> Scan(string markdown, bool title)
    {
        var found = new List<Found>();
        var document = Markdown.Parse(markdown, StyledSpans.PipelineOf(title ? MarkdownField.Title : MarkdownField.Description));
        foreach (var link in document.Descendants<LinkInline>())
        {
            if (!IsMention(link))
            {
                continue;
            }

            // The label ends at the "]" before the address, which only spaces, "(", or "<" can follow.
            var labelEnd = link.UrlSpan.Start - 1;
            while (markdown[labelEnd] != ']')
            {
                labelEnd--;
            }

            var start = link.Span.Start;
            var label = markdown.AsSpan(start + 1, labelEnd - start - 1);
            found.Add(new Found(
                new Mention(start, link.Span.End + 1 - start, link.Url!, link.Title!, label.ToString()),
                labelEnd));
        }

        return found;
    }

}
