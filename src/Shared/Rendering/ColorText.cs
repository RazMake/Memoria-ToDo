using System.Text;
using Markdig;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;
using Memoria.ToDo.Shared.Platform;
using Memoria.ToDo.Shared.Rendering.ColorDirective;

namespace Memoria.ToDo.Shared.Rendering;

/// <summary>Makes text safe to wrap in <c>:name(…)</c> without corrupting Markdown inside it.</summary>
public static class ColorText
{
    /// <summary>
    /// Returns <paramref name="text"/> with a backslash before each parenthesis that doesn't pair, using the inline
    /// Markdown rules of a title. Inline code, link and image addresses and titles, typed web addresses, and
    /// already-escaped characters stay untouched; an unclosed <c>:name(</c> or <c>:name[</c> has its opener escaped
    /// so it can't block the closing <c>)</c>, and plain text whose escaped form followed by <c>)</c> would turn into
    /// a trailing autolink absorbing the closing <c>)</c> has its scheme separator escaped so it stays plain text.
    /// </summary>
    public static string Escaped(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (text.Length == 0 || text.AsSpan().IndexOfAny(ColorMarkers.Open, ColorMarkers.Close, ColorMarkers.OldOpen) < 0)
        {
            return text;
        }

        var pipeline = StyledSpans.PipelineOf(MarkdownField.Title);
        var document = Markdown.Parse(text, pipeline);
        var escapeAt = new List<int>();
        foreach (var block in document)
        {
            if (block is LeafBlock { Inline: { } root })
            {
                CollectScope(text, root, escapeAt);
            }
        }

        var escaped = escapeAt.Count == 0 ? text : InsertBackslashes(text, escapeAt);
        return PreventTrailingAutolinkSteal(escaped, pipeline);
    }

    private static string InsertBackslashes(string text, List<int> escapeAt)
    {
        escapeAt.Sort();
        var builder = new StringBuilder(text.Length + escapeAt.Count);
        var from = 0;
        foreach (var index in escapeAt)
        {
            if (index > from)
            {
                builder.Append(text, from, index - from);
            }

            builder.Append('\\');
            from = index;
        }

        if (from < text.Length)
        {
            builder.Append(text, from, text.Length - from);
        }

        return builder.ToString();
    }

    // Markdig's autolink parser rejects URLs with an unclosed "(" (so "https://x.org/a(b" is plain text),
    // but allows "\" inside URLs, so appending ")" to "https://x.org/a\(b" turns it into an autolink that steals
    // the color's ")". Escaping the scheme's ":" or "www."'s "." keeps it plain text showing the same characters.
    private static string PreventTrailingAutolinkSteal(string escaped, MarkdownPipeline pipeline)
    {
        if (escaped.AsSpan().IndexOfAny(':', '.') < 0)
        {
            return escaped;
        }

        var withClose = escaped + ColorMarkers.Close;
        var doc = Markdown.Parse(withClose, pipeline);
        if (doc.LastChild is not LeafBlock { Inline.LastChild: LinkInline { IsAutoLink: true } link }
            || link.Span.End != escaped.Length)
        {
            return escaped;
        }

        var separator = AutolinkSeparator(escaped, link.Span.Start, link.Span.End - 1);
        return separator >= 0 ? escaped.Insert(separator, "\\") : escaped;
    }

    private static int AutolinkSeparator(string text, int start, int end)
    {
        var limit = Math.Min(end, text.Length - 1);
        for (var i = start; i <= limit; i++)
        {
            if (text[i] is ':' or '.')
            {
                return i;
            }
        }

        return -1;
    }

    private static void CollectScope(string text, ContainerInline container, List<int> escapeAt)
    {
        var open = new Stack<int>();
        VisitChildren(text, container, open, escapeAt);
        FlushUnclosed(open, escapeAt);
    }

    private static void VisitChildren(string text, ContainerInline container, Stack<int> open, List<int> escapeAt)
    {
        for (var child = container.FirstChild; child is not null; child = child.NextSibling)
        {
            VisitInline(text, child, open, escapeAt);
        }
    }

    private static void VisitInline(string text, Inline inline, Stack<int> open, List<int> escapeAt)
    {
        switch (inline)
        {
            case CodeInline:
            case AutolinkInline:
            case LinkInline { IsAutoLink: true }:
                return;

            case LinkInline link:
                CollectScope(text, link, escapeAt);
                return;

            case ColorInline color when color.IsClosed:
                CollectScope(text, color, escapeAt);
                return;

            case ColorInline color:
                if (!color.Span.IsEmpty)
                {
                    escapeAt.Add(color.Span.End);
                }

                VisitChildren(text, color, open, escapeAt);
                return;

            case LiteralInline literal:
                ScanLiteral(text, literal, open, escapeAt);
                return;

            case ContainerInline container:
                VisitChildren(text, container, open, escapeAt);
                return;
        }
    }

    private static void ScanLiteral(string text, LiteralInline literal, Stack<int> open, List<int> escapeAt)
    {
        if (literal.Span.IsEmpty)
        {
            return;
        }

        var start = literal.IsFirstCharacterEscaped ? literal.Span.Start + 2 : literal.Span.Start;
        var end = Math.Min(literal.Span.End, text.Length - 1);
        for (var i = start; i <= end; i++)
        {
            var c = text[i];
            if (c == ColorMarkers.Open)
            {
                open.Push(i);
            }
            else if (c == ColorMarkers.Close)
            {
                if (open.Count > 0)
                {
                    open.Pop();
                }
                else
                {
                    escapeAt.Add(i);
                }
            }
        }
    }

    private static void FlushUnclosed(Stack<int> open, List<int> escapeAt)
    {
        while (open.Count > 0)
        {
            escapeAt.Add(open.Pop());
        }
    }
}
