namespace Memoria.ToDo.Android.TaskEditor;

/// <summary>One item of content Android handed a field by paste, drop, or keyboard: an image, which can be read, or anything else.</summary>
internal sealed class ReceivedItem
{
    private readonly Func<byte[]>? _read;

    private ReceivedItem(Func<byte[]>? read) => _read = read;

    /// <summary>An item that isn't an image, such as text.</summary>
    public static ReceivedItem NotAnImage { get; } = new(null);

    /// <param name="read">Returns the image's bytes. It runs at once, when the editor receives the item.</param>
    public static ReceivedItem Image(Func<byte[]> read)
    {
        ArgumentNullException.ThrowIfNull(read);
        return new ReceivedItem(read);
    }

    /// <summary>The image's bytes reader, or null when the item isn't an image.</summary>
    public Func<byte[]>? ReadImage => _read;
}
