using Android.Content;
using Android.Views;
using AndroidX.Core.View;
using IOnReceiveContentListener = AndroidX.Core.View.IOnReceiveContentListener;

namespace Memoria.ToDo.Android.TaskEditor;

/// <summary>
/// Turns content Android hands a field by paste, drop, or keyboard into <see cref="ReceivedItem"/>s for the editor. Images are read
/// with <see cref="PictureReader"/> at once, since a keyboard grants access to its image only for a moment.
/// </summary>
internal sealed class ReceivedContentListener(ContentResolver resolver, Func<string, IReadOnlyList<ReceivedItem>, bool> receive)
    : Java.Lang.Object, IOnReceiveContentListener
{
    /// <summary>The MIME types a field that takes images tells keyboards it accepts.</summary>
    public static readonly string[] ImageTypes = ["image/*"];

    /// <summary>The MIME types a field that takes only text tells keyboards it accepts.</summary>
    public static readonly string[] TextTypes = ["text/*"];

    public ContentInfoCompat? OnReceiveContent(View? view, ContentInfoCompat? payload)
    {
        ArgumentNullException.ThrowIfNull(payload);
        var clip = payload.Clip!;
        var description = clip.Description!;
        var clipType = description.MimeTypeCount == 1 ? description.GetMimeType(0) : null;
        var items = new List<ReceivedItem>(clip.ItemCount);
        for (var index = 0; index < clip.ItemCount; index++)
        {
            // A description lists the clip's types, not one per item, so each item is classified by its own URI.
            var uri = clip.GetItemAt(index)?.Uri;
            items.Add(uri is not null && (resolver.GetType(uri) ?? clipType) is { } type && type.StartsWith("image/", StringComparison.Ordinal)
                ? ReceivedItem.Image(() => PictureReader.Read(resolver, uri))
                : ReceivedItem.NotAnImage);
        }

        var source = payload.Source == ContentInfoCompat.SourceClipboard ? "Paste"
            : payload.Source == ContentInfoCompat.SourceInputMethod ? "the keyboard"
            : payload.Source == ContentInfoCompat.SourceDragAndDrop ? "a drop"
            : "an unknown source";
        return receive(source, items) ? null : payload;
    }
}
