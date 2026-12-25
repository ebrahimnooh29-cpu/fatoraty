#pragma warning disable CA1416
#pragma warning disable CA1422

using Android.Content;
using Android.OS;
using Android.Provider;

namespace FatoratyApp;

public static class BackupStorageHelper
{
    public const string FolderName = "Fatoraty";

    public static string GetCrashLogPath(Context context) =>
        System.IO.Path.Combine(context.FilesDir?.AbsolutePath ?? "", "crash_log.txt");

    public static bool HasCrashLog(Context context)
    {
        try
        {
            string p = GetCrashLogPath(context);
            return File.Exists(p) && new FileInfo(p).Length > 0;
        }
        catch { return false; }
    }

    public static void ClearCrashLog(Context context)
    {
        try
        {
            string p = GetCrashLogPath(context);
            if (File.Exists(p)) File.Delete(p);
        }
        catch { }
    }

    public static string? PrepareCrashLogForShare(Context context, string shareDir)
    {
        try
        {
            string src = GetCrashLogPath(context);
            if (!File.Exists(src) || new FileInfo(src).Length == 0) return null;
            Directory.CreateDirectory(shareDir);
            string dest = System.IO.Path.Combine(shareDir, $"fatoraty_crash_log_{DateTime.Now:yyyyMMdd_HHmm}.txt");
            File.Copy(src, dest, true);
            return dest;
        }
        catch { return null; }
    }

    public static (bool Ok, string Message) SaveToDownloadsFatoraty(Context context, string sourceFilePath, string targetFileName)
    {
        if (!File.Exists(sourceFilePath))
            return (false, "الملف المصدر غير موجود");

        try
        {
            if (Build.VERSION.SdkInt >= BuildVersionCodes.Q)
            {
                var resolver = context.ContentResolver;
                if (resolver == null) return (false, "تعذر الوصول إلى ContentResolver");

                var values = new ContentValues();
                values.Put("_display_name", targetFileName);
                values.Put("mime_type", "application/octet-stream");
                values.Put("relative_path", "Download/" + FolderName + "/");

                var collection = MediaStore.Downloads.ExternalContentUri;
                if (collection == null) return (false, "تعذر الوصول لمجلد التنزيلات");

                var uri = resolver.Insert(collection, values);
                if (uri == null) return (false, "تعذر إنشاء الملف داخل Download/Fatoraty");

                using (var outStream = resolver.OpenOutputStream(uri))
                using (var inStream = File.OpenRead(sourceFilePath))
                {
                    if (outStream == null) return (false, "تعذر فتح مسار الكتابة");
                    inStream.CopyTo(outStream);
                }

                return (true, $"تم حفظ النسخة في Download/{FolderName}/{targetFileName}");
            }
            else
            {
                var dlDir = Android.OS.Environment.GetExternalStoragePublicDirectory(Android.OS.Environment.DirectoryDownloads);
                if (dlDir == null) return (false, "تعذر الوصول إلى مجلد التنزيلات");
                string targetDir = System.IO.Path.Combine(dlDir.AbsolutePath, FolderName);
                Directory.CreateDirectory(targetDir);
                string destPath = System.IO.Path.Combine(targetDir, targetFileName);
                File.Copy(sourceFilePath, destPath, true);
                return (true, $"تم حفظ النسخة في Download/{FolderName}/{targetFileName}");
            }
        }
        catch (Exception ex)
        {
            return (false, "تعذر الحفظ في Download/Fatoraty: " + ex.Message);
        }
    }

    public static void AppendCrashLog(Context context, string source, Exception? ex)
    {
        try
        {
            string logText = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] ({source})\n{ex}\n--------------------\n";
            string localLog = GetCrashLogPath(context);
            File.AppendAllText(localLog, logText);
        }
        catch { }
    }

    public static List<BackupEntry> ListDownloadsFatoratyBackups(Context context)
    {
        var list = new List<BackupEntry>();
        try
        {
            if (Build.VERSION.SdkInt >= BuildVersionCodes.Q)
            {
                var resolver = context.ContentResolver;
                var collection = MediaStore.Downloads.ExternalContentUri;
                if (resolver == null || collection == null) return list;

                string[] proj = { "_id", "_display_name", "_size", "date_modified", "relative_path" };
                using var c = resolver.Query(
                    collection,
                    proj,
                    "relative_path LIKE ? AND _display_name LIKE ?",
                    new[] { "%Download/" + FolderName + "%", "%.db" },
                    "date_modified DESC");

                if (c == null) return list;
                while (c.MoveToNext())
                {
                    long id = c.GetLong(0);
                    string name = c.IsNull(1) ? "" : (c.GetString(1) ?? "");
                    long size = c.IsNull(2) ? 0 : c.GetLong(2);
                    long modSec = c.IsNull(3) ? 0 : c.GetLong(3);
                    var uri = ContentUris.WithAppendedId(collection, id);
                    string dtStr = modSec > 0
                        ? DateTimeOffset.FromUnixTimeSeconds(modSec).LocalDateTime.ToString("yyyy-MM-dd HH:mm")
                        : "";
                    bool isExtra = name.StartsWith("local_extra", StringComparison.OrdinalIgnoreCase);
                    list.Add(new BackupEntry
                    {
                        FileName = name,
                        Reason = "Download/Fatoraty",
                        CreatedAt = dtStr,
                        SizeBytes = size,
                        IsExternalDownload = true,
                        IsLocalExtra = isExtra,
                        ExternalUriOrPath = uri?.ToString() ?? ""
                    });
                }
            }
            else
            {
                var dlDir = Android.OS.Environment.GetExternalStoragePublicDirectory(Android.OS.Environment.DirectoryDownloads);
                if (dlDir == null) return list;
                string targetDir = System.IO.Path.Combine(dlDir.AbsolutePath, FolderName);
                if (!Directory.Exists(targetDir)) return list;
                foreach (var fi in new DirectoryInfo(targetDir).GetFiles("*.db").OrderByDescending(f => f.LastWriteTime))
                {
                    bool isExtra = fi.Name.StartsWith("local_extra", StringComparison.OrdinalIgnoreCase);
                    list.Add(new BackupEntry
                    {
                        FileName = fi.Name,
                        Reason = "Download/Fatoraty",
                        CreatedAt = fi.LastWriteTime.ToString("yyyy-MM-dd HH:mm"),
                        SizeBytes = fi.Length,
                        IsExternalDownload = true,
                        IsLocalExtra = isExtra,
                        ExternalUriOrPath = fi.FullName
                    });
                }
            }
        }
        catch { }
        return list;
    }

    public static (bool Ok, string TempPathOrError) CopyExternalBackupToTemp(Context context, BackupEntry entry)
    {
        try
        {
            string tmp = System.IO.Path.Combine(context.CacheDir?.AbsolutePath ?? "", $"ext_restore_{Guid.NewGuid():N}.db");
            if (entry.ExternalUriOrPath.StartsWith("content://", StringComparison.OrdinalIgnoreCase))
            {
                var uri = Android.Net.Uri.Parse(entry.ExternalUriOrPath);
                if (uri == null) return (false, "رابط الملف غير صالح");
                using var input = context.ContentResolver?.OpenInputStream(uri);
                if (input == null) return (false, "تعذر قراءة النسخة من Download/Fatoraty");
                using var output = new FileStream(tmp, FileMode.Create, FileAccess.Write);
                input.CopyTo(output);
                return (true, tmp);
            }
            else
            {
                if (!File.Exists(entry.ExternalUriOrPath)) return (false, "ملف النسخة غير موجود");
                File.Copy(entry.ExternalUriOrPath, tmp, true);
                return (true, tmp);
            }
        }
        catch (Exception ex)
        {
            return (false, "تعذر قراءة النسخة الخارجية: " + ex.Message);
        }
    }

    public static (bool Ok, string Message) DeleteExternalBackup(Context context, BackupEntry entry)
    {
        try
        {
            if (entry.ExternalUriOrPath.StartsWith("content://", StringComparison.OrdinalIgnoreCase))
            {
                var uri = Android.Net.Uri.Parse(entry.ExternalUriOrPath);
                if (uri == null) return (false, "رابط الملف غير صالح");
                int deleted = context.ContentResolver?.Delete(uri, null, null) ?? 0;
                return deleted > 0
                    ? (true, "تم حذف النسخة من Download/Fatoraty")
                    : (false, "تعذر حذف الملف (قد يكون مملوكاً لتطبيق آخر؛ احذفه من مدير الملفات)");
            }
            else
            {
                if (File.Exists(entry.ExternalUriOrPath))
                    File.Delete(entry.ExternalUriOrPath);
                return (true, "تم حذف النسخة من Download/Fatoraty");
            }
        }
        catch (Exception ex)
        {
            return (false, "تعذر حذف النسخة: " + ex.Message);
        }
    }
}
