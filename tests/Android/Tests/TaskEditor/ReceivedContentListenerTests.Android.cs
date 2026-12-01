using Android.App;
using Android.Content;
using AndroidX.Core.View;
using Memoria.ToDo.Testing;
using Xunit;
using AndroidUri = Android.Net.Uri;

namespace Memoria.ToDo.Android.TaskEditor.Tests;

/// <summary>
/// What the editor's fields make of pasted, dropped, or keyboard content. A clip's description lists the MIME types of the whole clip,
/// not one per item, so each URI is classified by its own type, or by the clip's type when the clip names only one. The images are
/// never read here: <see cref="ReceivedItem.Image"/> reads lazily and the file URIs don't exist. Runs only in the Android test app.
/// </summary>
[Unit]
public sealed class ReceivedContentListener_classification
{
    private IReadOnlyList<ReceivedItem>? _received;

    private void Receive(ClipData clip)
    {
        var listener = new ReceivedContentListener(Application.Context.ContentResolver!, (_, items) =>
        {
            _received = items;
            return true;
        });
        listener.OnReceiveContent(null, new ContentInfoCompat.Builder(clip, ContentInfoCompat.SourceClipboard).Build());
    }

    private static ClipData ClipOf(string[] clipTypes, params ClipData.Item[] items)
    {
        var clip = new ClipData(new ClipDescription("test", clipTypes), items[0]);
        foreach (var item in items.Skip(1))
        {
            clip.AddItem(item);
        }

        return clip;
    }

    private static ClipData.Item Uri(string name) => new(AndroidUri.Parse($"file:///nowhere/{name}.png"));

    [Fact]
    public void gives_two_image_items_when_two_uris_share_the_clips_one_image_type()
    {
        Receive(ClipOf(["image/png"], Uri("first"), Uri("second")));

        Assert.Equal([true, true], _received!.Select(item => item.ReadImage is not null));
    }

    [Fact]
    public void gives_a_text_item_as_not_an_image_and_a_uri_by_the_clips_one_image_type()
    {
        Receive(ClipOf(["image/png"], new ClipData.Item("some text"), Uri("picture")));

        Assert.Equal([false, true], _received!.Select(item => item.ReadImage is not null));
    }

    [Fact]
    public void gives_no_uri_as_an_image_when_the_clip_names_several_types_and_the_uri_has_none_of_its_own()
    {
        Receive(ClipOf(["text/plain", "image/png"], Uri("first"), Uri("second")));

        Assert.Equal([false, false], _received!.Select(item => item.ReadImage is not null));
    }

    [Fact]
    public void gives_a_uri_with_an_image_type_of_its_own_as_an_image_when_the_clip_names_several_types()
    {
        Receive(ClipOf(["text/plain", "image/png"], new ClipData.Item(TypedUris.With("image/jpeg"))));

        Assert.Equal([true], _received!.Select(item => item.ReadImage is not null));
    }

    [Fact]
    public void gives_a_uri_with_a_non_image_type_of_its_own_as_not_an_image_when_the_clip_names_one_image_type()
    {
        Receive(ClipOf(["image/png"], new ClipData.Item(TypedUris.With("text/plain"))));

        Assert.Equal([false], _received!.Select(item => item.ReadImage is not null));
    }
}
