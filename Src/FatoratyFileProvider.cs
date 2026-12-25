using Android.Content;
using Android.Database;
using Android.OS;

namespace FatoratyApp;

[ContentProvider(new[] { Authority }, Exported = false, GrantUriPermissions = true)]
public sealed class FatoratyFileProvider : ContentProvider
{
    public const string Authority = "com.fatoraty.water.fileprovider";
    private const string ColDisplayName = "_display_name";
    private const string ColSize = "_size";

    public static Android.Net.Uri GetUriForSharedFile(string fileName)
    {
        string safe = Path.GetFileName(fileName);
        return Android.Net.Uri.Parse($"content://{Authority}/share/{Android.Net.Uri.Encode(safe)}")!;
    }

    private Java.IO.File? ResolveFile(Android.Net.Uri uri)
    {
        string? last = uri.LastPathSegment;
        if (string.IsNullOrWhiteSpace(last)) return null;
        string safe = Path.GetFileName(last);
        string dir = Path.Combine(Context?.CacheDir?.AbsolutePath ?? "", "share");
        string full = Path.Combine(dir, safe);
        return File.Exists(full) ? new Java.IO.File(full) : null;
    }

    public override bool OnCreate() => true;

    public override string? GetType(Android.Net.Uri uri)
    {
        string name = (uri.LastPathSegment ?? "").ToLowerInvariant();
        if (name.EndsWith(".pdf")) return "application/pdf";
        if (name.EndsWith(".txt")) return "text/plain";
        return "application/octet-stream";
    }

    public override ParcelFileDescriptor? OpenFile(Android.Net.Uri uri, string mode)
    {
        var file = ResolveFile(uri);
        if (file == null || !file.Exists())
            throw new Java.IO.FileNotFoundException("Shared file not found");
        return ParcelFileDescriptor.Open(file, ParcelFileMode.ReadOnly);
    }

    public override ICursor? Query(Android.Net.Uri uri, string[]? projection, string? selection, string[]? selectionArgs, string? sortOrder)
    {
        var file = ResolveFile(uri);
        if (file == null) return null;

        string[] cols = projection ?? new[] { ColDisplayName, ColSize };
        var cursor = new MatrixCursor(cols, 1);
        var values = new Java.Lang.Object[cols.Length];
        for (int i = 0; i < cols.Length; i++)
        {
            if (cols[i] == ColDisplayName)
                values[i] = new Java.Lang.String(file.Name);
            else if (cols[i] == ColSize)
                values[i] = Java.Lang.Long.ValueOf(file.Length());
            else
                values[i] = new Java.Lang.String("");
        }
        cursor.AddRow(values);
        return cursor;
    }

    public override Android.Net.Uri? Insert(Android.Net.Uri uri, ContentValues? values) => null;
    public override int Delete(Android.Net.Uri uri, string? selection, string[]? selectionArgs) => 0;
    public override int Update(Android.Net.Uri uri, ContentValues? values, string? selection, string[]? selectionArgs) => 0;
}
