using Android.Content;
using Android.Database;
using AndroidUri = Android.Net.Uri;

namespace Memoria.ToDo.Android.TaskEditor.Tests;

/// <summary>
/// Gives a test a content URI whose own MIME type is the one the test names. The resolver asks this provider for the type, and the
/// provider reads it back from the URI, so nothing is stored and no content is ever read.
/// </summary>
[ContentProvider([Authority], Exported = false)]
public sealed class TypedUris : ContentProvider
{
    private const string Authority = "com.razmake.memoriatodo.tests.typeduris";

    /// <summary>A URI whose type, as the resolver reports it, is <paramref name="mimeType"/>.</summary>
    public static AndroidUri With(string mimeType) =>
        AndroidUri.Parse($"content://{Authority}/item?type={AndroidUri.Encode(mimeType)}")!;

    public override bool OnCreate() => true;

    public override string? GetType(AndroidUri uri) => uri.GetQueryParameter("type");

    public override ICursor? Query(AndroidUri uri, string[]? projection, string? selection, string[]? selectionArgs, string? sortOrder) =>
        throw new NotSupportedException();

    public override AndroidUri? Insert(AndroidUri uri, ContentValues? values) => throw new NotSupportedException();

    public override int Delete(AndroidUri uri, string? selection, string[]? selectionArgs) => throw new NotSupportedException();

    public override int Update(AndroidUri uri, ContentValues? values, string? selection, string[]? selectionArgs) =>
        throw new NotSupportedException();
}
