using Android.Content;
using Android.Provider;

namespace FatoratyApp;

public static class ContactsHelper
{
    private const string ColDisplayName = "display_name";
    private const string ColPhoneNumber = "data1";

    public static List<(string Name, string Phone)> ReadAllContacts(Context context)
    {
        var result = new List<(string Name, string Phone)>();
        var resolver = context.ContentResolver;
        if (resolver == null) return result;

        var uri = ContactsContract.CommonDataKinds.Phone.ContentUri;
        if (uri == null) return result;

        string[] projection = { ColDisplayName, ColPhoneNumber };
        using var cursor = resolver.Query(uri, projection, null, null, null);
        if (cursor == null) return result;

        int nameIdx = cursor.GetColumnIndex(ColDisplayName);
        int numIdx = cursor.GetColumnIndex(ColPhoneNumber);

        while (cursor.MoveToNext())
        {
            string name = nameIdx >= 0 && !cursor.IsNull(nameIdx) ? (cursor.GetString(nameIdx) ?? "").Trim() : "";
            string num = numIdx >= 0 && !cursor.IsNull(numIdx) ? (cursor.GetString(numIdx) ?? "").Trim() : "";
            if (!string.IsNullOrEmpty(num))
                result.Add((name, num));
        }
        return result;
    }

    public static (string Name, string Phone) ReadContactFromUri(Context context, Android.Net.Uri contactUri)
    {
        var resolver = context.ContentResolver;
        if (resolver == null) return ("", "");

        string[] projection = { ColDisplayName, ColPhoneNumber };
        using var cursor = resolver.Query(contactUri, projection, null, null, null);
        if (cursor != null && cursor.MoveToFirst())
        {
            int nameIdx = cursor.GetColumnIndex(ColDisplayName);
            int numIdx = cursor.GetColumnIndex(ColPhoneNumber);
            string name = nameIdx >= 0 && !cursor.IsNull(nameIdx) ? (cursor.GetString(nameIdx) ?? "").Trim() : "";
            string num = numIdx >= 0 && !cursor.IsNull(numIdx) ? (cursor.GetString(numIdx) ?? "").Trim() : "";
            return (name, num);
        }
        return ("", "");
    }
}
