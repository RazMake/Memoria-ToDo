using Markdig.Helpers;
using Markdig.Parsers;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;
using Memoria.ToDo.Shared.Platform;

namespace Memoria.ToDo.Shared.Rendering.ColorDirective;

/// <summary>
/// Reads <c>:name(text)</c> and the older <c>:name[text]</c> for a palette name. Matching runs on <c>:</c> to emit an
/// opener marker and on <c>]</c> only to shield an older <c>:name[...]</c> opened inside a link label from closing that
/// link; pairing happens in <see cref="PostProcess"/> after Markdig has resolved every real link and image, so link
/// labels (including nested brackets and reference links) are already atomic and ordinary links pay no per-parenthesis
/// cost. Colors nest in either form without crossing, and an unclosed color stays plain text.
/// </summary>
internal sealed class ColorDirectiveParser : InlineParser, IPostInlineProcessor
{
    private static readonly object HasBracketColorInLinkKey = new();
    private static readonly object BracketColorCountKey = new();
    private static readonly object BoxedTrue = true;

    private sealed class ColorOpenInline(string name, char openChar) : LeafInline
    {
        public string Name { get; } = name;
        public char OpenChar { get; } = openChar;
        public char CloseChar => OpenChar == ColorMarkers.Open ? ColorMarkers.Close : ColorMarkers.OldClose;
    }

    private sealed class OpenColor(ColorOpenInline open)
    {
        public ColorOpenInline Open { get; } = open;
        public List<Inline> Children { get; } = [];
        public int Depth { get; set; }
    }

    public ColorDirectiveParser()
    {
        OpeningCharacters = [ColorMarkers.Colon, ColorMarkers.OldClose];
    }

    public override bool Match(InlineProcessor processor, ref StringSlice slice) =>
        slice.CurrentChar == ColorMarkers.Colon
            ? MatchOpen(processor, ref slice)
            : MatchBracketClose(processor, ref slice);

    private static bool MatchOpen(InlineProcessor processor, ref StringSlice slice)
    {
        if (slice.Start > 0 && char.IsLetterOrDigit(slice.Text[slice.Start - 1]))
        {
            return false;
        }

        var nameStart = slice.Start + 1;
        var nameEnd = nameStart;
        while (nameEnd <= slice.End && ColorMarkers.IsNameCharacter(slice.Text[nameEnd]))
        {
            nameEnd++;
        }

        if (nameEnd > slice.End)
        {
            return false;
        }

        var openChar = slice.Text[nameEnd];
        if (openChar != ColorMarkers.Open && openChar != ColorMarkers.OldOpen)
        {
            return false;
        }

        var name = PaletteName(slice.Text.AsSpan(nameStart, nameEnd - nameStart));
        if (name is null)
        {
            return false;
        }

        if (openChar == ColorMarkers.OldOpen && FindEnclosingLinkDelimiter(processor.Inline) is { } link)
        {
            var pending = link.GetData(BracketColorCountKey) is int count ? count : 0;
            link.SetData(BracketColorCountKey, pending + 1);
            processor.Block?.SetData(HasBracketColorInLinkKey, BoxedTrue);
        }

        var start = processor.GetSourcePosition(slice.Start, out var line, out var column);
        slice.Start = nameEnd + 1;
        processor.Inline = new ColorOpenInline(name, openChar)
        {
            Span = new SourceSpan(start, processor.GetSourcePosition(nameEnd)),
            Line = line,
            Column = column,
        };
        return true;
    }

    // Shields the closing `]` of a legacy `:name[...]` opened inside a link label from LinkInlineParser,
    // so `[Ana :red[Pop]](url)` stays a valid link and PostProcess pairs the color inside the link label.
    private static bool MatchBracketClose(InlineProcessor processor, ref StringSlice slice)
    {
        if (processor.Block is { } block && block.GetData(HasBracketColorInLinkKey) is null)
        {
            return false;
        }

        var link = FindEnclosingLinkDelimiter(processor.Inline);
        if (link is null || link.GetData(BracketColorCountKey) is not int pending || pending <= 0)
        {
            return false;
        }

        link.SetData(BracketColorCountKey, pending - 1);
        var pos = processor.GetSourcePosition(slice.Start, out var line, out var column);
        slice.SkipChar();
        processor.Inline = new LiteralInline(new StringSlice("]"))
        {
            Span = new SourceSpan(pos, pos),
            Line = line,
            Column = column,
        };
        return true;
    }

    private static LinkDelimiterInline? FindEnclosingLinkDelimiter(Inline? inline)
    {
        for (var current = inline; current is not null; current = current.Parent)
        {
            if (current is LinkDelimiterInline linkDelimiter)
            {
                return linkDelimiter;
            }
        }

        return null;
    }

    public bool PostProcess(
        InlineProcessor state,
        Inline? root,
        Inline? lastChild,
        int postInlineProcessorIndex,
        bool isFinalProcessing)
    {
        if (root is not ContainerInline container || !ContainsColorOpen(container))
        {
            return true;
        }

        var tokens = new List<Inline>();
        FlattenPendingDelimiters(container, tokens);

        var output = new List<Inline>();
        var stack = new Stack<OpenColor>();
        foreach (var token in tokens)
        {
            if (token is ColorOpenInline open)
            {
                stack.Push(new OpenColor(open));
                continue;
            }

            if (token is LiteralInline literal && stack.Count > 0)
            {
                ConsumeLiteral(literal, stack, output, state, postInlineProcessorIndex);
                continue;
            }

            CurrentList(stack, output).Add(token);
        }

        if (stack.Count > 0)
        {
            UnwindUnclosed(stack, output);
        }

        Rebuild(container, output);
        return true;
    }

    private static bool ContainsColorOpen(ContainerInline container)
    {
        for (var child = container.FirstChild; child is not null; child = child.NextSibling)
        {
            if (child is ColorOpenInline)
            {
                return true;
            }

            if (child is DelimiterInline delimiter && ContainsColorOpen(delimiter))
            {
                return true;
            }
        }

        return false;
    }

    // Before EmphasisInlineParser runs, EmphasisDelimiterInline and unclosed LinkDelimiterInline form a right-nested
    // chain of pending delimiters; valid LinkInlines have already been finalized and stay atomic.
    private static void FlattenPendingDelimiters(ContainerInline container, List<Inline> tokens)
    {
        var child = container.FirstChild;
        while (child is not null)
        {
            var next = child.NextSibling;
            child.Remove();
            if (child is EmphasisDelimiterInline emphasis)
            {
                tokens.Add(emphasis);
                FlattenPendingDelimiters(emphasis, tokens);
            }
            else if (child is LinkDelimiterInline linkDelimiter)
            {
                tokens.Add(new LiteralInline(linkDelimiter.ToLiteral())
                {
                    Span = linkDelimiter.Span,
                    Line = linkDelimiter.Line,
                    Column = linkDelimiter.Column,
                });
                FlattenPendingDelimiters(linkDelimiter, tokens);
            }
            else
            {
                tokens.Add(child);
            }

            child = next;
        }
    }

    private static void ConsumeLiteral(
        LiteralInline literal,
        Stack<OpenColor> stack,
        List<Inline> output,
        InlineProcessor state,
        int postInlineProcessorIndex)
    {
        LiteralInline? current = literal;
        while (current is not null && stack.Count > 0)
        {
            var top = stack.Peek();
            var openChar = top.Open.OpenChar;
            var closeChar = top.Open.CloseChar;
            var slice = current.Content;
            var start = current.IsFirstCharacterEscaped ? 1 : 0;
            var closedAt = -1;

            for (var k = start; k < slice.Length; k++)
            {
                var c = slice.Text[slice.Start + k];
                if (c == openChar)
                {
                    top.Depth++;
                }
                else if (c == closeChar)
                {
                    if (top.Depth > 0)
                    {
                        top.Depth--;
                    }
                    else
                    {
                        closedAt = k;
                        break;
                    }
                }
            }

            if (closedAt < 0)
            {
                top.Children.Add(current);
                return;
            }

            var (before, closePosition, after) = SplitAt(current, closedAt);
            if (before is not null)
            {
                top.Children.Add(before);
            }

            stack.Pop();
            var color = new ColorInline(top.Open.Name, top.Open.OpenChar)
            {
                Span = top.Open.Span.IsEmpty ? SourceSpan.Empty : new SourceSpan(top.Open.Span.Start, closePosition),
                Line = top.Open.Line,
                Column = top.Open.Column,
                IsClosed = true,
            };
            Rebuild(color, top.Children);
            state.PostProcessInlines(postInlineProcessorIndex + 1, color, null, false);
            CurrentList(stack, output).Add(color);
            current = after;
        }

        if (current is not null)
        {
            output.Add(current);
        }
    }

    private static (LiteralInline? Before, int ClosePosition, LiteralInline? After) SplitAt(LiteralInline literal, int index)
    {
        var slice = literal.Content;
        var escapeOffset = literal.IsFirstCharacterEscaped ? 1 : 0;
        var hasSpan = !literal.Span.IsEmpty;
        var closePosition = hasSpan ? literal.Span.Start + escapeOffset + index : 0;

        LiteralInline? before = null;
        if (index > 0)
        {
            before = new LiteralInline(new StringSlice(slice.Text, slice.Start, slice.Start + index - 1))
            {
                Span = hasSpan ? new SourceSpan(literal.Span.Start, closePosition - 1) : SourceSpan.Empty,
                Line = literal.Line,
                Column = literal.Column,
                IsFirstCharacterEscaped = literal.IsFirstCharacterEscaped,
            };
        }

        LiteralInline? after = null;
        if (index + 1 < slice.Length)
        {
            after = new LiteralInline(new StringSlice(slice.Text, slice.Start + index + 1, slice.End))
            {
                Span = hasSpan ? new SourceSpan(closePosition + 1, literal.Span.End) : SourceSpan.Empty,
                Line = literal.Line,
                Column = literal.Column + escapeOffset + index + 1,
            };
        }

        return (before, closePosition, after);
    }

    private static void UnwindUnclosed(Stack<OpenColor> stack, List<Inline> output)
    {
        var unclosed = stack.ToArray();
        for (var i = unclosed.Length - 1; i >= 0; i--)
        {
            var frame = unclosed[i];
            output.Add(new ColorInline(frame.Open.Name, frame.Open.OpenChar)
            {
                Span = frame.Open.Span,
                Line = frame.Open.Line,
                Column = frame.Open.Column,
                IsClosed = false,
            });
            output.AddRange(frame.Children);
        }
    }

    private static List<Inline> CurrentList(Stack<OpenColor> stack, List<Inline> output) =>
        stack.Count > 0 ? stack.Peek().Children : output;

    private static void Rebuild(ContainerInline target, List<Inline> nodes)
    {
        var current = target;
        foreach (var node in nodes)
        {
            node.Remove();
            current.AppendChild(node);
            if (node is EmphasisDelimiterInline emphasis)
            {
                current = emphasis;
            }
        }
    }

    private static string? PaletteName(ReadOnlySpan<char> name)
    {
        foreach (var color in Palette.Colors)
        {
            if (name.SequenceEqual(color.Name))
            {
                return color.Name;
            }
        }

        return null;
    }
}
