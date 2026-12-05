using Markdig.Syntax.Inlines;
using Memoria.ToDo.Shared.Platform;

namespace Memoria.ToDo.Shared.Rendering.ColorDirective;

/// <summary>The inlines of <c>:name(…)</c> or the older <c>:name[…]</c>. Its span runs from the colon to its closing character; it is closed only when that character was found.</summary>
internal sealed class ColorInline(string name, char openChar) : ContainerInline
{
    public string Name { get; } = name;
    public char OpenChar { get; } = openChar;
}
