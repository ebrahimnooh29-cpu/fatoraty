#pragma warning disable CS8602
using Android.Content;
using Android.Database;
using Android.Database.Sqlite;

namespace FatoratyApp;

public sealed class DatabaseManager
{
    private readonly object _lock = new();

    public string MainDbPath { get; }
    public string ExtraDbPath { get; }
    public string BackupsDir { get; }
    public string ShareDir { get; }

    private static readonly HashSet<string> AllowedMainTables = new(StringComparer.OrdinalIgnoreCase)
    {
        "android_metadata",
        "customers_reading",
        "customers_collecting",
        "customers_collecting_bydate",
        "positiont1",
        "positiont2",
        "today",
        "sqlite_sequence"
    };

    public DatabaseManager(Context context)
    {
        string filesDir = context.FilesDir?.AbsolutePath ?? throw new InvalidOperationException("FilesDir unavailable");
        MainDbPath = System.IO.Path.Combine(filesDir, "fatoraty.db");
        ExtraDbPath = System.IO.Path.Combine(filesDir, "local_extra.db");
        BackupsDir = System.IO.Path.Combine(filesDir, "backups");
        ShareDir = System.IO.Path.Combine(context.CacheDir?.AbsolutePath ?? filesDir, "share");

        Directory.CreateDirectory(BackupsDir);
        Directory.CreateDirectory(ShareDir);

        lock (_lock)
        {
            EnsureMainSchema();
            EnsureExtraSchema();
        }
    }

    private static SQLiteDatabase OpenDb(string path)
    {
        var db = SQLiteDatabase.OpenDatabase(path, null, DatabaseOpenFlags.OpenReadwrite | DatabaseOpenFlags.CreateIfNecessary);
        try { db.DisableWriteAheadLogging(); } catch { }
        try
        {
            using var c1 = db.RawQuery("PRAGMA journal_mode=DELETE;", null);
            c1.MoveToFirst();
        }
        catch { }
        try
        {
            using var c2 = db.RawQuery("PRAGMA synchronous=FULL;", null);
            c2.MoveToFirst();
        }
        catch { }
        return db!;
    }

    private void EnsureMainSchema()
    {
        using var db = OpenDb(MainDbPath);
        db.BeginTransaction();
        try
        {
            db.ExecSQL("CREATE TABLE IF NOT EXISTS android_metadata (locale TEXT)");
            using (var c = db.RawQuery("SELECT COUNT(*) FROM android_metadata", null))
            {
                if (c.MoveToFirst() && c.GetInt(0) == 0)
                {
                    using var cv = new ContentValues();
                    cv.Put("locale", "ar_YE");
                    db.Insert("android_metadata", null, cv);
                }
            }

            db.ExecSQL("CREATE TABLE IF NOT EXISTS customers_reading (idsl INTEGER UNIQUE,namesl TEXT,meter_numsl TEXT,yearsl INTEGER,mon_namesl TEXT,now_vsl INTEGER,phnsl TEXT,nullv INTEGER,vill TEXT,state TEXT)");
            db.ExecSQL("CREATE TABLE IF NOT EXISTS customers_collecting (idsl INTEGER UNIQUE,namesl TEXT,meter_numsl TEXT,yearsl INTEGER,mon_namesl TEXT,arearssl INTEGER,mot_nosl TEXT,phnsl TEXT,nullv INTEGER,date TEXT,dev INTEGER,vill TEXT,state TEXT)");
            db.ExecSQL("CREATE TABLE IF NOT EXISTS positiont1 (listvp INTEGER)");
            db.ExecSQL("CREATE TABLE IF NOT EXISTS positiont2 (listvp INTEGER)");
            db.ExecSQL("CREATE TABLE IF NOT EXISTS today (today TEXT)");
            db.ExecSQL("CREATE TABLE IF NOT EXISTS customers_collecting_bydate (id0 INTEGER PRIMARY KEY AUTOINCREMENT NOT NULL,idsl TEXT,namesl TEXT,yearsl TEXT,mon_namesl TEXT,mot_nosl TEXT,nullv TEXT,date TEXT UNIQUE)");

            using (var c = db.RawQuery("SELECT COUNT(*) FROM positiont1", null))
            {
                if (c.MoveToFirst() && c.GetInt(0) == 0)
                {
                    using var cv = new ContentValues();
                    cv.Put("listvp", 0);
                    db.Insert("positiont1", null, cv);
                }
            }
            using (var c = db.RawQuery("SELECT COUNT(*) FROM positiont2", null))
            {
                if (c.MoveToFirst() && c.GetInt(0) == 0)
                {
                    using var cv = new ContentValues();
                    cv.Put("listvp", 0);
                    db.Insert("positiont2", null, cv);
                }
            }
            using (var c = db.RawQuery("SELECT COUNT(*) FROM today", null))
            {
                if (c.MoveToFirst() && c.GetInt(0) == 0)
                {
                    using var cv = new ContentValues();
                    cv.Put("today", ArabicUtils.FormatArabicDate(DateTime.Now));
                    db.Insert("today", null, cv);
                }
            }

            db.SetTransactionSuccessful();
        }
        finally
        {
            db.EndTransaction();
        }
    }

    private void EnsureExtraSchema()
    {
        using var db = OpenDb(ExtraDbPath);
        db.BeginTransaction();
        try
        {
            db.ExecSQL("CREATE TABLE IF NOT EXISTS app_settings (k TEXT PRIMARY KEY, v TEXT)");
            db.ExecSQL(@"CREATE TABLE IF NOT EXISTS subscriber_extras (
                idsl INTEGER PRIMARY KEY,
                custom_order INTEGER NOT NULL DEFAULT 0,
                local_note TEXT DEFAULT '',
                linked_contact_name TEXT DEFAULT '',
                linked_contact_phone TEXT DEFAULT '',
                match_type TEXT DEFAULT 'unlinked',
                match_score INTEGER NOT NULL DEFAULT 0
            )");
            try { db.ExecSQL("ALTER TABLE subscriber_extras ADD COLUMN match_score INTEGER NOT NULL DEFAULT 0"); } catch { }

            db.ExecSQL(@"CREATE TABLE IF NOT EXISTS settlement_entries (
                idsl INTEGER PRIMARY KEY,
                sub_name TEXT DEFAULT '',
                village TEXT DEFAULT '',
                kind TEXT NOT NULL DEFAULT 'مفصول',
                amount INTEGER NOT NULL DEFAULT 0,
                note TEXT DEFAULT '',
                created_at TEXT DEFAULT ''
            )");

            db.ExecSQL(@"CREATE TABLE IF NOT EXISTS cycle_settlements (
                yearsl INTEGER NOT NULL,
                mon_namesl TEXT NOT NULL,
                idsl INTEGER NOT NULL,
                sub_name TEXT DEFAULT '',
                village TEXT DEFAULT '',
                kind TEXT NOT NULL DEFAULT 'مفصول',
                amount INTEGER NOT NULL DEFAULT 0,
                note TEXT DEFAULT '',
                created_at TEXT DEFAULT '',
                PRIMARY KEY (yearsl, mon_namesl, idsl)
            )");

            db.ExecSQL(@"CREATE TABLE IF NOT EXISTS archive_months (
                archive_id INTEGER PRIMARY KEY AUTOINCREMENT,
                yearsl INTEGER,
                mon_namesl TEXT,
                archived_at TEXT,
                subscriber_count INTEGER,
                active_count INTEGER,
                total_bill INTEGER,
                total_collected INTEGER
            )");
            db.ExecSQL(@"CREATE TABLE IF NOT EXISTS archive_collecting (
                archive_id INTEGER,
                idsl INTEGER, namesl TEXT, meter_numsl TEXT, yearsl INTEGER, mon_namesl TEXT,
                arearssl INTEGER, mot_nosl TEXT, phnsl TEXT, nullv INTEGER, date TEXT, dev INTEGER, vill TEXT, state TEXT
            )");
            db.ExecSQL(@"CREATE TABLE IF NOT EXISTS archive_reading (
                archive_id INTEGER,
                idsl INTEGER, namesl TEXT, meter_numsl TEXT, yearsl INTEGER, mon_namesl TEXT,
                now_vsl INTEGER, phnsl TEXT, nullv INTEGER, vill TEXT, state TEXT
            )");
            db.ExecSQL(@"CREATE TABLE IF NOT EXISTS archive_collecting_bydate (
                archive_id INTEGER,
                idsl TEXT, namesl TEXT, yearsl TEXT, mon_namesl TEXT, mot_nosl TEXT, nullv TEXT, date TEXT
            )");
            db.ExecSQL(@"CREATE TABLE IF NOT EXISTS backups_log (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                file_name TEXT,
                reason TEXT,
                created_at TEXT,
                size_bytes INTEGER
            )");
            db.SetTransactionSuccessful();
        }
        finally
        {
            db.EndTransaction();
        }
    }

    private static string SafeStr(ICursor c, int idx) => c.IsNull(idx) ? "" : (c.GetString(idx) ?? "");
    private static int SafeInt(ICursor c, int idx) => c.IsNull(idx) ? 0 : c.GetInt(idx);
    private static int? SafeNullableInt(ICursor c, int idx) => c.IsNull(idx) ? null : c.GetInt(idx);

    public AppSettingsModel GetSettings()
    {
        lock (_lock) return GetSettingsInternal();
    }

    private AppSettingsModel GetSettingsInternal()
    {
        var s = new AppSettingsModel();
        using var db = OpenDb(ExtraDbPath);
        using var c = db.RawQuery("SELECT k, v FROM app_settings", null);
        while (c.MoveToNext())
        {
            string k = SafeStr(c, 0);
            string v = SafeStr(c, 1);
            switch (k)
            {
                case "dark_mode": s.DarkMode = v == "1"; break;
                case "view_mode": if (v == "table" || v == "cards") s.ViewMode = v; break;
                case "sort_mode": if (!string.IsNullOrEmpty(v)) s.SortMode = v; break;
                case "project_name": if (!string.IsNullOrEmpty(v)) s.ProjectName = v; break;
                case "high_limit": if (int.TryParse(v, out int hl) && hl > 0) s.HighConsumptionLimit = hl; break;
                case "tpl_paid": if (!string.IsNullOrEmpty(v)) s.TplPaid = v; break;
                case "tpl_partial": if (!string.IsNullOrEmpty(v)) s.TplPartial = v; break;
                case "tpl_unpaid": if (!string.IsNullOrEmpty(v)) s.TplUnpaid = v; break;
                case "supervisor_phones": s.SupervisorPhones = v; break;
                case "arabic_digits": s.ArabicDigits = v == "1"; break;
                case "allow_edit_data": s.AllowEditData = v == "1"; break;
                case "enable_fast_scroll": s.EnableFastScroll = v == "1"; break;
            }
        }
        return s;
    }

    public void SaveSettings(AppSettingsModel s)
    {
        lock (_lock)
        {
            using var db = OpenDb(ExtraDbPath);
            db.BeginTransaction();
            try
            {
                void Set(string k, string v)
                {
                    using var cv = new ContentValues();
                    cv.Put("k", k);
                    cv.Put("v", v ?? "");
                    db.InsertWithOnConflict("app_settings", null, cv, Conflict.Replace);
                }
                Set("dark_mode", s.DarkMode ? "1" : "0");
                Set("view_mode", s.ViewMode);
                Set("sort_mode", s.SortMode);
                Set("project_name", s.ProjectName);
                Set("high_limit", s.HighConsumptionLimit.ToString());
                Set("tpl_paid", s.TplPaid);
                Set("tpl_partial", s.TplPartial);
                Set("tpl_unpaid", s.TplUnpaid);
                Set("supervisor_phones", s.SupervisorPhones);
                Set("arabic_digits", s.ArabicDigits ? "1" : "0");
                Set("allow_edit_data", s.AllowEditData ? "1" : "0");
                Set("enable_fast_scroll", s.EnableFastScroll ? "1" : "0");
                db.SetTransactionSuccessful();
            }
            finally { db.EndTransaction(); }
        }
    }

    private static Dictionary<int, (int Order, string Note, string CName, string CPhone, string MatchType, int Score)> LoadExtrasMap(SQLiteDatabase extraDb)
    {
        var map = new Dictionary<int, (int, string, string, string, string, int)>();
        using var c = extraDb.RawQuery("SELECT idsl, custom_order, local_note, linked_contact_name, linked_contact_phone, match_type, match_score FROM subscriber_extras", null);
        while (c.MoveToNext())
        {
            map[c.GetInt(0)] = (SafeInt(c, 1), SafeStr(c, 2), SafeStr(c, 3), SafeStr(c, 4), SafeStr(c, 5), Math.Clamp(SafeInt(c, 6), 0, 100));
        }
        return map;
    }

    private static Dictionary<int, List<int>> LoadHistoricalUsagesMap(SQLiteDatabase extraDb)
    {
        var map = new Dictionary<int, List<int>>();
        var rawRecords = new List<(int SubId, int CycleKey, int Usage)>();
        using var c = extraDb.RawQuery(
            "SELECT idsl, yearsl, mon_namesl, now_vsl, nullv FROM archive_reading WHERE nullv IS NOT NULL",
            null);
        while (c.MoveToNext())
        {
            int sid = SafeInt(c, 0);
            int ck = ArabicUtils.CycleSortKey(SafeInt(c, 1), SafeStr(c, 2));
            int prev = SafeInt(c, 3);
            int cur = SafeInt(c, 4);
            if (cur < prev) continue;
            rawRecords.Add((sid, ck, cur - prev));
        }

        var seen = new HashSet<(int SubId, int CycleKey)>();
        foreach (var rec in rawRecords.OrderByDescending(r => r.CycleKey))
        {
            if (rec.CycleKey > 0 && !seen.Add((rec.SubId, rec.CycleKey))) continue;
            if (!map.TryGetValue(rec.SubId, out var list))
            {
                list = new List<int>();
                map[rec.SubId] = list;
            }
            if (list.Count < 12) list.Add(rec.Usage);
        }
        return map;
    }

    private static int ResolveSyncedSettlementAmount(CollectingRow col)
    {
        if (col.Paid > 0) return Math.Max(0, col.Remaining);
        return Math.Max(0, col.Remaining > 0 ? col.Remaining : col.Bill);
    }

    private List<SettlementEntry> SyncAndLoadSettlementsInternal(
        SQLiteDatabase extraDb,
        List<CollectingRow> collecting,
        int cycleYear,
        string cycleMonth)
    {
        var colMap = collecting.ToDictionary(x => x.Id);
        var list = new List<SettlementEntry>();

        using (var c = extraDb.RawQuery("SELECT idsl, sub_name, village, kind, amount, note, created_at FROM settlement_entries ORDER BY rowid DESC", null))
        {
            while (c.MoveToNext())
            {
                int id = SafeInt(c, 0);
                string nm = SafeStr(c, 1);
                string vl = SafeStr(c, 2);
                string kd = SafeStr(c, 3) == "تسوية" ? "تسوية" : "مفصول";
                int amt = SafeInt(c, 4);
                string nt = SafeStr(c, 5);
                string dt = SafeStr(c, 6);

                if (colMap.TryGetValue(id, out var col))
                {
                    if (!string.IsNullOrEmpty(col.Name)) nm = col.Name;
                    if (!string.IsNullOrEmpty(col.Village)) vl = col.Village;
                    amt = ResolveSyncedSettlementAmount(col);
                }

                list.Add(new SettlementEntry
                {
                    SubscriberId = id,
                    Name = nm,
                    Village = vl,
                    Kind = kd,
                    Amount = amt,
                    Note = nt,
                    CreatedAt = dt,
                    Year = cycleYear,
                    Month = cycleMonth
                });
            }
        }

        if (list.Count > 0 && cycleYear > 0 && !string.IsNullOrEmpty(cycleMonth))
        {
            extraDb.BeginTransaction();
            try
            {
                foreach (var s in list)
                {
                    using var cv = new ContentValues();
                    cv.Put("sub_name", s.Name);
                    cv.Put("village", s.Village);
                    cv.Put("amount", s.Amount);
                    extraDb.Update("settlement_entries", cv, "idsl = ?", new[] { s.SubscriberId.ToString() });

                    using var cvCycle = new ContentValues();
                    cvCycle.Put("yearsl", cycleYear);
                    cvCycle.Put("mon_namesl", cycleMonth);
                    cvCycle.Put("idsl", s.SubscriberId);
                    cvCycle.Put("sub_name", s.Name);
                    cvCycle.Put("village", s.Village);
                    cvCycle.Put("kind", s.Kind);
                    cvCycle.Put("amount", s.Amount);
                    cvCycle.Put("note", s.Note);
                    cvCycle.Put("created_at", s.CreatedAt);
                    extraDb.InsertWithOnConflict("cycle_settlements", null, cvCycle, Conflict.Replace);
                }
                extraDb.SetTransactionSuccessful();
            }
            finally { extraDb.EndTransaction(); }
        }

        return list;
    }

    public BootstrapPayload GetBootstrapData()
    {
        lock (_lock)
        {
            var payload = new BootstrapPayload
            {
                TodayDate = DateTime.Now.ToString("yyyy-MM-dd"),
                Settings = GetSettingsInternal()
            };

            using var extraDb = OpenDb(ExtraDbPath);
            var extras = LoadExtrasMap(extraDb);
            var histUsagesMap = LoadHistoricalUsagesMap(extraDb);

            using var mainDb = OpenDb(MainDbPath);
            int fallbackOrder = 1;
            var villageSet = new HashSet<string>();

            var readingMap = new Dictionary<int, (int Prev, int? Cur, string Phone)>();
            int rFallback = 1;
            using (var c = mainDb.RawQuery(
                "SELECT idsl, namesl, meter_numsl, yearsl, mon_namesl, now_vsl, phnsl, nullv, vill, state FROM customers_reading ORDER BY rowid ASC",
                null))
            {
                while (c.MoveToNext())
                {
                    int id = SafeInt(c, 0);
                    string name = SafeStr(c, 1).Trim();
                    string vill = SafeStr(c, 8).Trim();
                    string state = SafeStr(c, 9).Trim();
                    if (string.IsNullOrEmpty(state)) state = "0";
                    int prevR = SafeInt(c, 5);
                    int? curR = SafeNullableInt(c, 7);
                    string rph = SafeStr(c, 6).Trim();

                    readingMap[id] = (prevR, curR, rph);

                    extras.TryGetValue(id, out var ex);
                    int order = ex.Order > 0 ? ex.Order : rFallback;
                    rFallback++;

                    histUsagesMap.TryGetValue(id, out var hList);

                    var row = new ReadingRow
                    {
                        Id = id,
                        Name = name,
                        MeterNum = SafeStr(c, 2).Trim(),
                        Year = SafeInt(c, 3),
                        Month = SafeStr(c, 4).Trim(),
                        PrevReading = prevR,
                        Phone = rph,
                        CurrentReading = curR,
                        Village = vill,
                        State = state,
                        CustomOrder = order,
                        Note = ex.Note ?? "",
                        HistoricalUsages = hList ?? new List<int>(),
                        NormName = ArabicUtils.NormalizeArabicName(name),
                        IdStr = id.ToString()
                    };
                    if (!string.IsNullOrEmpty(vill)) villageSet.Add(vill);
                    if (payload.CycleYear == 0 && row.Year > 0) payload.CycleYear = row.Year;
                    if (string.IsNullOrEmpty(payload.CycleMonth) && !string.IsNullOrEmpty(row.Month)) payload.CycleMonth = row.Month;
                    payload.Readings.Add(row);
                }
            }

            using (var c = mainDb.RawQuery(
                "SELECT idsl, namesl, meter_numsl, yearsl, mon_namesl, arearssl, mot_nosl, phnsl, nullv, date, dev, vill, state FROM customers_collecting ORDER BY rowid ASC",
                null))
            {
                while (c.MoveToNext())
                {
                    int id = SafeInt(c, 0);
                    string name = SafeStr(c, 1).Trim();
                    int bill = SafeInt(c, 5);
                    bool hasPay = !c.IsNull(8) && c.GetInt(8) > 0;
                    int paid = hasPay ? c.GetInt(8) : 0;
                    int rem = c.IsNull(10) ? Math.Max(0, bill - paid) : c.GetInt(10);
                    string vill = SafeStr(c, 11).Trim();
                    string state = SafeStr(c, 12).Trim();
                    if (string.IsNullOrEmpty(state)) state = "0";
                    string colPh = SafeStr(c, 7).Trim();

                    readingMap.TryGetValue(id, out var rm);
                    string dbPhone = ArabicUtils.IsValidPhone(colPh)
                        ? colPh
                        : (ArabicUtils.IsValidPhone(rm.Phone) ? rm.Phone : colPh);

                    extras.TryGetValue(id, out var ex);
                    int order = ex.Order > 0 ? ex.Order : fallbackOrder;
                    fallbackOrder++;

                    var row = new CollectingRow
                    {
                        Id = id,
                        Name = name,
                        MeterNum = SafeStr(c, 2).Trim(),
                        Year = SafeInt(c, 3),
                        Month = SafeStr(c, 4).Trim(),
                        Bill = bill,
                        CollectorNo = SafeStr(c, 6).Trim(),
                        Phone = dbPhone,
                        Paid = paid,
                        HasPayment = hasPay,
                        Date = SafeStr(c, 9).Trim(),
                        Remaining = rem,
                        Village = vill,
                        State = state,
                        CustomOrder = order,
                        Note = ex.Note ?? "",
                        LinkedContactName = ex.CName ?? "",
                        LinkedContactPhone = ex.CPhone ?? "",
                        MatchType = (!string.IsNullOrEmpty(ex.MatchType) && ex.MatchType != "unlinked")
                            ? ex.MatchType
                            : (ArabicUtils.IsValidPhone(dbPhone) ? "db_only" : "unlinked"),
                        MatchScore = Math.Clamp(ex.Score, 0, 100),
                        PrevReading = rm.Prev,
                        CurrentReading = rm.Cur,
                        NormName = ArabicUtils.NormalizeArabicName(name),
                        IdStr = id.ToString()
                    };

                    if (payload.CycleYear == 0 && row.Year > 0) payload.CycleYear = row.Year;
                    if (string.IsNullOrEmpty(payload.CycleMonth) && !string.IsNullOrEmpty(row.Month)) payload.CycleMonth = row.Month;
                    if (!string.IsNullOrEmpty(vill)) villageSet.Add(vill);

                    if (state == "0")
                    {
                        payload.ActiveCount++;
                        payload.ActiveBillSum += bill;
                    }
                    else
                    {
                        payload.StoppedCount++;
                    }
                    payload.CollectedSum += paid;
                    payload.Collecting.Add(row);
                }
            }

            string todayIso = DateTime.Now.ToString("yyyy-MM-dd");
            using (var c = mainDb.RawQuery("SELECT idsl, namesl, nullv, date FROM customers_collecting_bydate ORDER BY id0 DESC", null))
            {
                while (c.MoveToNext())
                {
                    string rawDt = SafeStr(c, 3);
                    string dIso = ArabicUtils.ExtractIsoDate(rawDt);
                    if (dIso == todayIso && int.TryParse(ArabicUtils.ToAsciiDigits(SafeStr(c, 2)), out int amt))
                    {
                        int.TryParse(ArabicUtils.ToAsciiDigits(SafeStr(c, 0)), out int sid);
                        payload.TodayCollectedSum += amt;
                        payload.TodayReceiptCount++;
                        payload.TodayReceipts.Add(new TodayReceiptItem
                        {
                            SubscriberId = sid,
                            Name = SafeStr(c, 1).Trim(),
                            Amount = amt,
                            TimeText = ArabicUtils.ExtractTimePart(rawDt)
                        });
                    }
                }
            }

            payload.HasData = payload.Collecting.Count > 0 || payload.Readings.Count > 0;
            if (payload.CycleYear == 0) payload.CycleYear = DateTime.Now.Year;
            if (string.IsNullOrEmpty(payload.CycleMonth)) payload.CycleMonth = DateTime.Now.Month.ToString();
            payload.Villages = villageSet.OrderBy(v => v).ToList();
            payload.Settlements = SyncAndLoadSettlementsInternal(extraDb, payload.Collecting, payload.CycleYear, payload.CycleMonth);
            payload.Archives = LoadArchivesInternal(extraDb);
            payload.Backups = LoadBackupsInternal(extraDb);
            return payload;
        }
    }

    public (bool Ok, string Message) UpsertSettlement(SettlementEntry entry, int cycleYear, string cycleMonth)
    {
        lock (_lock)
        {
            if (entry.SubscriberId <= 0) return (false, "يرجى اختيار مشترك صحيح");
            string kind = entry.Kind == "تسوية" ? "تسوية" : "مفصول";

            int syncedAmount = Math.Max(0, entry.Amount);
            string subName = entry.Name ?? "";
            string village = entry.Village ?? "";
            using (var mainDb = OpenDb(MainDbPath))
            using (var c = mainDb.RawQuery(
                "SELECT namesl, vill, arearssl, nullv, dev FROM customers_collecting WHERE idsl = ? LIMIT 1",
                new[] { entry.SubscriberId.ToString() }))
            {
                if (c.MoveToFirst())
                {
                    subName = SafeStr(c, 0).Trim();
                    village = SafeStr(c, 1).Trim();
                    int bill = SafeInt(c, 2);
                    int paid = c.IsNull(3) ? 0 : c.GetInt(3);
                    int rem = c.IsNull(4) ? Math.Max(0, bill - paid) : c.GetInt(4);
                    syncedAmount = paid > 0 ? Math.Max(0, rem) : Math.Max(0, rem > 0 ? rem : bill);
                }
            }

            string nowStr = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
            using var extraDb = OpenDb(ExtraDbPath);
            extraDb.BeginTransaction();
            try
            {
                using var cv = new ContentValues();
                cv.Put("idsl", entry.SubscriberId);
                cv.Put("sub_name", subName);
                cv.Put("village", village);
                cv.Put("kind", kind);
                cv.Put("amount", syncedAmount);
                cv.Put("note", entry.Note ?? "");
                cv.Put("created_at", nowStr);
                extraDb.InsertWithOnConflict("settlement_entries", null, cv, Conflict.Replace);

                if (cycleYear > 0 && !string.IsNullOrEmpty(cycleMonth))
                {
                    using var cvCycle = new ContentValues();
                    cvCycle.Put("yearsl", cycleYear);
                    cvCycle.Put("mon_namesl", cycleMonth);
                    cvCycle.Put("idsl", entry.SubscriberId);
                    cvCycle.Put("sub_name", subName);
                    cvCycle.Put("village", village);
                    cvCycle.Put("kind", kind);
                    cvCycle.Put("amount", syncedAmount);
                    cvCycle.Put("note", entry.Note ?? "");
                    cvCycle.Put("created_at", nowStr);
                    extraDb.InsertWithOnConflict("cycle_settlements", null, cvCycle, Conflict.Replace);
                }
                extraDb.SetTransactionSuccessful();
            }
            finally { extraDb.EndTransaction(); }

            return (true, $"تم حفظ المشترك ضمن قائمة ({kind}) وتحديث مبلغه تلقائياً");
        }
    }

    public (bool Ok, string Message) DeleteSettlement(int subscriberId, int cycleYear, string cycleMonth)
    {
        lock (_lock)
        {
            using var extraDb = OpenDb(ExtraDbPath);
            extraDb.BeginTransaction();
            try
            {
                extraDb.Delete("settlement_entries", "idsl = ?", new[] { subscriberId.ToString() });
                if (cycleYear > 0 && !string.IsNullOrEmpty(cycleMonth))
                {
                    extraDb.Delete("cycle_settlements", "yearsl = ? AND mon_namesl = ? AND idsl = ?",
                        new[] { cycleYear.ToString(), cycleMonth, subscriberId.ToString() });
                }
                extraDb.SetTransactionSuccessful();
            }
            finally { extraDb.EndTransaction(); }
            return (true, "تمت إزالة المشترك من القائمة الحالية (مع حفظ تاريخه في الشهور السابقة)");
        }
    }

    private List<ArchiveMonthSummary> LoadArchivesInternal(SQLiteDatabase extraDb)
    {
        var list = new List<ArchiveMonthSummary>();
        using var c = extraDb.RawQuery(
            "SELECT archive_id, yearsl, mon_namesl, archived_at, subscriber_count, active_count, total_bill, total_collected FROM archive_months",
            null);
        while (c.MoveToNext())
        {
            int y = SafeInt(c, 1);
            string m = SafeStr(c, 2).Trim();
            list.Add(new ArchiveMonthSummary
            {
                ArchiveId = SafeInt(c, 0),
                Year = y,
                Month = m,
                ArchivedAt = SafeStr(c, 3),
                SubscriberCount = SafeInt(c, 4),
                ActiveCount = SafeInt(c, 5),
                TotalBill = c.IsNull(6) ? 0 : c.GetLong(6),
                TotalCollected = c.IsNull(7) ? 0 : c.GetLong(7),
                Label = $"دورة {m} - {y}"
            });
        }
        return list
            .OrderByDescending(a => ArabicUtils.CycleSortKey(a.Year, a.Month))
            .ThenByDescending(a => a.ArchiveId)
            .ToList();
    }

    private List<BackupEntry> LoadBackupsInternal(SQLiteDatabase extraDb)
    {
        var list = new List<BackupEntry>();
        using var c = extraDb.RawQuery("SELECT file_name, reason, created_at, size_bytes FROM backups_log ORDER BY id DESC LIMIT 30", null);
        while (c.MoveToNext())
        {
            string fn = SafeStr(c, 0);
            if (!File.Exists(System.IO.Path.Combine(BackupsDir, fn))) continue;
            list.Add(new BackupEntry
            {
                FileName = fn,
                Reason = SafeStr(c, 1),
                CreatedAt = SafeStr(c, 2),
                SizeBytes = c.IsNull(3) ? 0 : c.GetLong(3),
                IsExternalDownload = false,
                IsLocalExtra = fn.StartsWith("local_extra", StringComparison.OrdinalIgnoreCase)
            });
        }
        return list;
    }

    public string InspectBackupFile(string dbPath, bool isLocalExtra, bool arabicDigits)
    {
        try
        {
            if (!File.Exists(dbPath)) return "الملف غير متاح للمعاينة";
            using var db = SQLiteDatabase.OpenDatabase(dbPath, null, DatabaseOpenFlags.OpenReadonly);
            if (isLocalExtra)
            {
                int archCount = 0, noteCount = 0, linkedCount = 0;
                try
                {
                    using var c1 = db.RawQuery("SELECT COUNT(*) FROM archive_months", null);
                    if (c1.MoveToFirst()) archCount = c1.GetInt(0);
                }
                catch { }
                try
                {
                    using var c2 = db.RawQuery("SELECT COUNT(*) FROM subscriber_extras WHERE local_note <> ''", null);
                    if (c2.MoveToFirst()) noteCount = c2.GetInt(0);
                }
                catch { }
                try
                {
                    using var c3 = db.RawQuery("SELECT COUNT(*) FROM subscriber_extras WHERE linked_contact_phone <> ''", null);
                    if (c3.MoveToFirst()) linkedCount = c3.GetInt(0);
                }
                catch { }
                return ArabicUtils.FormatDisplay(
                    $"أرشيف: {ArabicUtils.FormatNum(archCount, arabicDigits)} شهر | هواتف: {ArabicUtils.FormatNum(linkedCount, arabicDigits)} | ملاحظات: {ArabicUtils.FormatNum(noteCount, arabicDigits)}",
                    arabicDigits);
            }
            else
            {
                int count = 0, year = 0;
                string month = "";
                long collected = 0;
                using var c = db.RawQuery("SELECT yearsl, mon_namesl, COUNT(*), COALESCE(SUM(nullv), 0) FROM customers_collecting", null);
                if (c.MoveToFirst())
                {
                    year = SafeInt(c, 0);
                    month = SafeStr(c, 1);
                    count = SafeInt(c, 2);
                    collected = c.IsNull(3) ? 0 : c.GetLong(3);
                }
                return ArabicUtils.FormatDisplay(
                    $"دورة {month}/{year} | {ArabicUtils.FormatNum(count, arabicDigits)} مشترك | المحصل: {ArabicUtils.FormatNum(collected, arabicDigits, true)} ريال",
                    arabicDigits);
            }
        }
        catch
        {
            return "تعذرت المعاينة";
        }
    }

    public (bool Ok, string Message) DeleteInternalBackup(string fileName)
    {
        lock (_lock)
        {
            string safe = System.IO.Path.GetFileName(fileName);
            string full = System.IO.Path.Combine(BackupsDir, safe);
            try { if (File.Exists(full)) File.Delete(full); } catch { }
            using var extraDb = OpenDb(ExtraDbPath);
            extraDb.BeginTransaction();
            try
            {
                extraDb.Delete("backups_log", "file_name = ?", new[] { safe });
                extraDb.SetTransactionSuccessful();
            }
            finally { extraDb.EndTransaction(); }
            return (true, "تم حذف النسخة الاحتياطية الداخلية");
        }
    }

    public (bool Ok, string Message) RestoreExtraDatabaseFromFile(string tempFilePath)
    {
        lock (_lock)
        {
            try
            {
                using var testDb = SQLiteDatabase.OpenDatabase(tempFilePath, null, DatabaseOpenFlags.OpenReadonly);
                var tables = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                using var c = testDb.RawQuery("SELECT name FROM sqlite_master WHERE type='table'", null);
                while (c.MoveToNext()) tables.Add(SafeStr(c, 0));

                if (!tables.Contains("app_settings") && !tables.Contains("subscriber_extras"))
                    return (false, "الملف المختار ليس نسخة صالحة لـ local_extra.db");
            }
            catch (Exception ex)
            {
                return (false, "ملف غير صالح: " + ex.Message);
            }

            foreach (string ext in new[] { "-wal", "-shm", "-journal" })
            {
                string p = ExtraDbPath + ext;
                if (File.Exists(p)) try { File.Delete(p); } catch { }
            }

            File.Copy(tempFilePath, ExtraDbPath, true);
            EnsureExtraSchema();
            return (true, "تم استرجاع البيانات المحلية (الهواتف والملاحظات والأرشيف والمفصولين) بنجاح");
        }
    }

    public (bool Ok, string Message, int NewPaid, int NewRemaining, string Timestamp) RecordPayment(PayRequest req)
    {
        lock (_lock)
        {
            var settings = GetSettingsInternal();
            if (!settings.AllowEditData)
                return (false, "وضع الإدخال والتعديل مغلق حالياً من الإعدادات", 0, 0, "");

            using var mainDb = OpenDb(MainDbPath);
            using var extraDb = OpenDb(ExtraDbPath);

            string name = "", month = "", collectorNo = "3";
            int year = DateTime.Now.Year, bill = 0, prevPaid = 0;
            bool found = false;

            using (var c = mainDb.RawQuery(
                "SELECT namesl, yearsl, mon_namesl, arearssl, mot_nosl, nullv FROM customers_collecting WHERE idsl = ?",
                new[] { req.Id.ToString() }))
            {
                if (c.MoveToFirst())
                {
                    found = true;
                    name = SafeStr(c, 0);
                    year = SafeInt(c, 1);
                    month = SafeStr(c, 2);
                    bill = SafeInt(c, 3);
                    collectorNo = SafeStr(c, 4);
                    if (string.IsNullOrEmpty(collectorNo)) collectorNo = "3";
                    prevPaid = c.IsNull(5) ? 0 : c.GetInt(5);
                }
            }

            if (!found) return (false, "المشترك غير موجود في كشف التحصيل", 0, 0, "");
            if (req.AmountAdded <= 0)
                return (false, "يرجى إدخال مبلغ تحصيل أكبر من صفر", prevPaid, Math.Max(0, bill - prevPaid), "");

            int newTotalPaid = prevPaid + req.AmountAdded;
            int newDev = bill - newTotalPaid;
            DateTime now = DateTime.Now;
            string ts = GetUniqueTimestamp(mainDb, now);

            mainDb.BeginTransaction();
            try
            {
                using var cv = new ContentValues();
                cv.Put("nullv", newTotalPaid);
                cv.Put("date", ts);
                cv.Put("dev", newDev);
                mainDb.Update("customers_collecting", cv, "idsl = ?", new[] { req.Id.ToString() });

                using var cvTx = new ContentValues();
                cvTx.Put("idsl", req.Id.ToString());
                cvTx.Put("namesl", name);
                cvTx.Put("yearsl", year.ToString());
                cvTx.Put("mon_namesl", month);
                cvTx.Put("mot_nosl", collectorNo);
                cvTx.Put("nullv", req.AmountAdded.ToString());
                cvTx.Put("date", ts);
                mainDb.InsertOrThrow("customers_collecting_bydate", null, cvTx);

                using var cvToday = new ContentValues();
                cvToday.Put("today", ArabicUtils.FormatArabicDate(now));
                int updatedToday = mainDb.Update("today", cvToday, null, null);
                if (updatedToday == 0) mainDb.Insert("today", null, cvToday);

                mainDb.SetTransactionSuccessful();
            }
            finally { mainDb.EndTransaction(); }

            if (req.Note != null) SaveLocalNoteInternal(extraDb, req.Id, req.Note);
            string msg = prevPaid > 0
                ? $"تمت إضافة {req.AmountAdded} فوق السابق ليصبح إجمالي المحصل {newTotalPaid} لـ {name}"
                : $"تم حفظ المبلغ ({newTotalPaid}) لـ {name}";
            return (true, msg, newTotalPaid, newDev, ts);
        }
    }

    public void SaveLocalNoteOnly(int subscriberId, string note)
    {
        lock (_lock)
        {
            using var extraDb = OpenDb(ExtraDbPath);
            SaveLocalNoteInternal(extraDb, subscriberId, note ?? "");
        }
    }

    private static string GetUniqueTimestamp(SQLiteDatabase mainDb, DateTime start)
    {
        DateTime candidate = start;
        for (int i = 0; i < 120; i++)
        {
            string ts = ArabicUtils.FormatArabicTimestamp(candidate);
            using var c = mainDb.RawQuery("SELECT 1 FROM customers_collecting_bydate WHERE date = ? LIMIT 1", new[] { ts });
            if (!c.MoveToFirst()) return ts;
            candidate = candidate.AddSeconds(1);
        }
        return ArabicUtils.FormatArabicTimestamp(DateTime.Now.AddSeconds(121));
    }

    private static void SaveLocalNoteInternal(SQLiteDatabase extraDb, int idsl, string note)
    {
        extraDb.BeginTransaction();
        try
        {
            using var check = extraDb.RawQuery("SELECT 1 FROM subscriber_extras WHERE idsl = ?", new[] { idsl.ToString() });
            if (check.MoveToFirst())
            {
                using var cv = new ContentValues();
                cv.Put("local_note", note);
                extraDb.Update("subscriber_extras", cv, "idsl = ?", new[] { idsl.ToString() });
            }
            else
            {
                using var cv = new ContentValues();
                cv.Put("idsl", idsl);
                cv.Put("custom_order", 0);
                cv.Put("local_note", note);
                extraDb.Insert("subscriber_extras", null, cv);
            }
            extraDb.SetTransactionSuccessful();
        }
        finally { extraDb.EndTransaction(); }
    }

    public (bool Ok, string Message) SaveReading(ReadRequest req)
    {
        lock (_lock)
        {
            var settings = GetSettingsInternal();
            if (!settings.AllowEditData)
                return (false, "وضع الإدخال والتعديل مغلق حالياً من الإعدادات");

            using var mainDb = OpenDb(MainDbPath);
            using var extraDb = OpenDb(ExtraDbPath);

            int prevReading = 0;
            bool found = false;
            using (var c = mainDb.RawQuery("SELECT now_vsl FROM customers_reading WHERE idsl = ? LIMIT 1", new[] { req.Id.ToString() }))
            {
                if (c.MoveToFirst())
                {
                    found = true;
                    prevReading = SafeInt(c, 0);
                }
            }

            if (!found) return (false, "المشترك غير موجود في كشف القراءة");
            if (req.CurrentReading.HasValue && req.CurrentReading.Value < prevReading)
                return (false, $"مرفوض: لا يمكن حفظ قراءة ({req.CurrentReading.Value}) أقل من القراءة السابقة ({prevReading})");

            mainDb.BeginTransaction();
            try
            {
                using var cv = new ContentValues();
                if (req.CurrentReading.HasValue) cv.Put("nullv", req.CurrentReading.Value);
                else cv.PutNull("nullv");

                mainDb.Update("customers_reading", cv, "idsl = ?", new[] { req.Id.ToString() });
                mainDb.SetTransactionSuccessful();
            }
            finally { mainDb.EndTransaction(); }

            if (req.Note != null) SaveLocalNoteInternal(extraDb, req.Id, req.Note);
            return (true, "تم حفظ القراءة بنجاح");
        }
    }

    public void SaveCustomOrders(List<OrderUpdateItem> items)
    {
        lock (_lock)
        {
            using var extraDb = OpenDb(ExtraDbPath);
            extraDb.BeginTransaction();
            try
            {
                foreach (var item in items)
                {
                    using var check = extraDb.RawQuery("SELECT 1 FROM subscriber_extras WHERE idsl = ?", new[] { item.Id.ToString() });
                    if (check.MoveToFirst())
                    {
                        using var cv = new ContentValues();
                        cv.Put("custom_order", item.Order);
                        extraDb.Update("subscriber_extras", cv, "idsl = ?", new[] { item.Id.ToString() });
                    }
                    else
                    {
                        using var cv = new ContentValues();
                        cv.Put("idsl", item.Id);
                        cv.Put("custom_order", item.Order);
                        extraDb.Insert("subscriber_extras", null, cv);
                    }
                }
                extraDb.SetTransactionSuccessful();
            }
            finally { extraDb.EndTransaction(); }
        }
    }

    private static void WritePhoneToMainDbInternal(SQLiteDatabase mainDb, int subscriberId, string phone)
    {
        using var cv = new ContentValues();
        cv.Put("phnsl", phone);
        string[] arg = { subscriberId.ToString() };
        mainDb.Update("customers_collecting", cv, "idsl = ?", arg);
        mainDb.Update("customers_reading", cv, "idsl = ?", arg);
    }

    public (bool Ok, string Message) UpdateSubscriberPhone(UpdatePhoneRequest req)
    {
        lock (_lock)
        {
            string cleanPhone = ArabicUtils.NormalizePhoneLast9(req.Phone);
            string phoneToSave = string.IsNullOrEmpty(cleanPhone) ? (req.Phone ?? "").Trim() : cleanPhone;

            using var extraDb = OpenDb(ExtraDbPath);
            extraDb.BeginTransaction();
            try
            {
                using var chk = extraDb.RawQuery("SELECT 1 FROM subscriber_extras WHERE idsl = ?", new[] { req.Id.ToString() });
                using var cv = new ContentValues();
                cv.Put("linked_contact_name", req.ContactName ?? "");
                cv.Put("linked_contact_phone", phoneToSave);
                cv.Put("match_type", string.IsNullOrEmpty(req.MatchType) ? "manual" : req.MatchType);
                cv.Put("match_score", 100);

                if (chk.MoveToFirst())
                    extraDb.Update("subscriber_extras", cv, "idsl = ?", new[] { req.Id.ToString() });
                else
                {
                    cv.Put("idsl", req.Id);
                    cv.Put("custom_order", 0);
                    cv.Put("local_note", "");
                    extraDb.Insert("subscriber_extras", null, cv);
                }
                extraDb.SetTransactionSuccessful();
            }
            finally { extraDb.EndTransaction(); }

            if (req.SaveToMainDb && !string.IsNullOrEmpty(phoneToSave))
            {
                using var mainDb = OpenDb(MainDbPath);
                mainDb.BeginTransaction();
                try
                {
                    WritePhoneToMainDbInternal(mainDb, req.Id, phoneToSave);
                    mainDb.SetTransactionSuccessful();
                }
                finally { mainDb.EndTransaction(); }
                return (true, "تم حفظ الرقم محلياً وداخل قاعدة المسؤول (fatoraty.db)");
            }

            return (true, "تم حفظ ربط الهاتف محلياً في local_extra.db فقط");
        }
    }

    public (bool Ok, string Message) UnlinkSubscriberPhone(int subscriberId, bool alsoClearMainDb = false)
    {
        lock (_lock)
        {
            using var extraDb = OpenDb(ExtraDbPath);
            extraDb.BeginTransaction();
            try
            {
                using var cv = new ContentValues();
                cv.Put("linked_contact_name", "");
                cv.Put("linked_contact_phone", "");
                cv.Put("match_type", "unlinked");
                cv.Put("match_score", 0);
                extraDb.Update("subscriber_extras", cv, "idsl = ?", new[] { subscriberId.ToString() });
                extraDb.SetTransactionSuccessful();
            }
            finally { extraDb.EndTransaction(); }

            if (alsoClearMainDb)
            {
                using var mainDb = OpenDb(MainDbPath);
                mainDb.BeginTransaction();
                try
                {
                    WritePhoneToMainDbInternal(mainDb, subscriberId, "");
                    mainDb.SetTransactionSuccessful();
                }
                finally { mainDb.EndTransaction(); }
                return (true, "تم فك الربط وإزالة الرقم من قاعدة المسؤول");
            }
            return (true, "تم فك الربط محلياً");
        }
    }

    public (bool Ok, string Message) AcceptSingleContactSuggestion(int subscriberId, bool saveToMainDb)
    {
        lock (_lock)
        {
            string phone = "";
            using var extraDb = OpenDb(ExtraDbPath);
            using (var c = extraDb.RawQuery("SELECT linked_contact_phone FROM subscriber_extras WHERE idsl = ?", new[] { subscriberId.ToString() }))
            {
                if (c.MoveToFirst()) phone = SafeStr(c, 0).Trim();
            }
            if (string.IsNullOrEmpty(phone)) return (false, "لا يوجد رقم مقترح لهذا المشترك");

            extraDb.BeginTransaction();
            try
            {
                using var cv = new ContentValues();
                cv.Put("match_type", "manual");
                extraDb.Update("subscriber_extras", cv, "idsl = ?", new[] { subscriberId.ToString() });
                extraDb.SetTransactionSuccessful();
            }
            finally { extraDb.EndTransaction(); }

            if (saveToMainDb)
            {
                using var mainDb = OpenDb(MainDbPath);
                mainDb.BeginTransaction();
                try
                {
                    WritePhoneToMainDbInternal(mainDb, subscriberId, phone);
                    mainDb.SetTransactionSuccessful();
                }
                finally { mainDb.EndTransaction(); }
                return (true, "تم الاعتماد وحفظ الرقم في قاعدة المسؤول (fatoraty.db)");
            }
            return (true, "تم الاعتماد محلياً في local_extra.db");
        }
    }

    public (bool Ok, string Message) AcceptAllContactSuggestions(bool saveToMainDb)
    {
        lock (_lock)
        {
            var approved = new List<(int Id, string Phone)>();
            using var extraDb = OpenDb(ExtraDbPath);
            using (var c = extraDb.RawQuery("SELECT idsl, linked_contact_phone FROM subscriber_extras WHERE match_type = 'suggested_name' AND linked_contact_phone <> ''", null))
            {
                while (c.MoveToNext())
                {
                    string ph = SafeStr(c, 1).Trim();
                    if (!string.IsNullOrEmpty(ph))
                        approved.Add((SafeInt(c, 0), ph));
                }
            }

            if (approved.Count == 0) return (false, "لا توجد اقتراحات بانتظار الاعتماد");

            extraDb.BeginTransaction();
            try
            {
                using var cv = new ContentValues();
                cv.Put("match_type", "manual");
                extraDb.Update("subscriber_extras", cv, "match_type = 'suggested_name' AND linked_contact_phone <> ''", null);
                extraDb.SetTransactionSuccessful();
            }
            finally { extraDb.EndTransaction(); }

            if (saveToMainDb)
            {
                using var mainDb = OpenDb(MainDbPath);
                mainDb.BeginTransaction();
                try
                {
                    foreach (var item in approved)
                        WritePhoneToMainDbInternal(mainDb, item.Id, item.Phone);
                    mainDb.SetTransactionSuccessful();
                }
                finally { mainDb.EndTransaction(); }
                return (true, $"تم اعتماد {approved.Count} اقتراح وحفظها في قاعدة المسؤول (fatoraty.db)");
            }

            return (true, $"تم اعتماد {approved.Count} اقتراح محلياً في local_extra.db");
        }
    }

    public (bool Ok, string Message) SyncAllLinkedPhonesToMainDb()
    {
        lock (_lock)
        {
            var toSync = new List<(int Id, string Phone)>();
            using var extraDb = OpenDb(ExtraDbPath);
            using (var c = extraDb.RawQuery(
                "SELECT idsl, linked_contact_phone FROM subscriber_extras WHERE match_type IN ('manual', 'exact_phone') AND linked_contact_phone <> ''",
                null))
            {
                while (c.MoveToNext())
                {
                    string ph = SafeStr(c, 1).Trim();
                    if (ArabicUtils.IsValidPhone(ph))
                        toSync.Add((SafeInt(c, 0), ph));
                }
            }

            if (toSync.Count == 0)
                return (false, "لا توجد أرقام معتمدة جاهزة للحفظ في قاعدة المسؤول");

            using var mainDb = OpenDb(MainDbPath);
            mainDb.BeginTransaction();
            try
            {
                foreach (var item in toSync)
                    WritePhoneToMainDbInternal(mainDb, item.Id, item.Phone);
                mainDb.SetTransactionSuccessful();
            }
            finally { mainDb.EndTransaction(); }

            return (true, $"تم حفظ {toSync.Count} رقم هاتف في قاعدة المسؤول (fatoraty.db) بنجاح");
        }
    }

    // Strict 1-to-1 global best-match contact linking (clamped 0..100, no duplicate auto-assignment)
    public ContactMatchResult ApplyContactLinks(List<(string Name, string Phone)> phoneContacts)
    {
        lock (_lock)
        {
            var stats = new ContactMatchResult { TotalPhoneContacts = phoneContacts.Count };
            var byLast9 = new Dictionary<string, (string Name, string Phone)>();
            var uniqueContacts = new List<(string Name, string Phone, string[] Tokens)>();
            var seenPhone = new HashSet<string>();
            var tokenIndex = new Dictionary<string, List<int>>(StringComparer.Ordinal);

            foreach (var c in phoneContacts)
            {
                string last9 = ArabicUtils.NormalizePhoneLast9(c.Phone);
                if (string.IsNullOrEmpty(last9) || !ArabicUtils.IsValidPhone(last9)) continue;
                if (!byLast9.ContainsKey(last9)) byLast9[last9] = (c.Name, last9);
                if (!seenPhone.Add(last9 + "|" + c.Name)) continue;

                var tokens = ArabicUtils.TokenizeNameForMatch(c.Name);
                if (tokens.Length == 0) continue;
                int cIdx = uniqueContacts.Count;
                uniqueContacts.Add((c.Name, last9, tokens));

                foreach (var t in tokens)
                {
                    string key = t.Length >= 3 ? t.Substring(0, 3) : t;
                    if (!tokenIndex.TryGetValue(key, out var bucket))
                    {
                        bucket = new List<int>();
                        tokenIndex[key] = bucket;
                    }
                    bucket.Add(cIdx);
                }
            }

            using var mainDb = OpenDb(MainDbPath);
            using var extraDb = OpenDb(ExtraDbPath);
            var existingExtras = LoadExtrasMap(extraDb);

            var readPhones = new Dictionary<int, string>();
            using (var cr = mainDb.RawQuery("SELECT idsl, phnsl FROM customers_reading", null))
            {
                while (cr.MoveToNext())
                {
                    string rp = SafeStr(cr, 1).Trim();
                    if (ArabicUtils.IsValidPhone(rp)) readPhones[SafeInt(cr, 0)] = rp;
                }
            }

            var subscribers = new List<(int Id, string Name, string Phone)>();
            using (var c = mainDb.RawQuery("SELECT idsl, namesl, phnsl FROM customers_collecting", null))
            {
                while (c.MoveToNext())
                {
                    int id = SafeInt(c, 0);
                    string p = SafeStr(c, 2).Trim();
                    if (!ArabicUtils.IsValidPhone(p) && readPhones.TryGetValue(id, out var rp)) p = rp;
                    subscribers.Add((id, SafeStr(c, 1).Trim(), p));
                }
            }

            stats.TotalSubscribers = subscribers.Count;
            var assignedPhones = new HashSet<string>(StringComparer.Ordinal);
            var resolved = new Dictionary<int, (string Name, string Phone, string MatchType, int Score)>();
            var needNameMatch = new List<(int Id, string Name)>();

            foreach (var s in subscribers)
            {
                existingExtras.TryGetValue(s.Id, out var ex);
                if (ex.MatchType == "manual" && ArabicUtils.IsValidPhone(ex.CPhone))
                {
                    assignedPhones.Add(ArabicUtils.NormalizePhoneLast9(ex.CPhone));
                    stats.MatchedByPhone++;
                    continue;
                }

                string last9 = ArabicUtils.NormalizePhoneLast9(s.Phone);
                if (ArabicUtils.IsValidPhone(s.Phone) && byLast9.TryGetValue(last9, out var exact))
                {
                    assignedPhones.Add(last9);
                    resolved[s.Id] = (exact.Name, exact.Phone, "exact_phone", 100);
                    stats.MatchedByPhone++;
                }
                else if (ArabicUtils.IsValidPhone(s.Phone))
                {
                    assignedPhones.Add(last9);
                    resolved[s.Id] = ("", last9, "db_only", 100);
                    stats.MatchedByPhone++;
                }
                else
                {
                    needNameMatch.Add((s.Id, s.Name));
                }
            }

            var candidatePairs = new List<(int SubId, string ContactName, string Phone, double Score)>();
            var candidateIdxSet = new HashSet<int>();

            foreach (var s in needNameMatch)
            {
                var subTokens = ArabicUtils.TokenizeNameForMatch(s.Name);
                if (subTokens.Length == 0) continue;

                candidateIdxSet.Clear();
                foreach (var st in subTokens)
                {
                    string key = st.Length >= 3 ? st.Substring(0, 3) : st;
                    if (tokenIndex.TryGetValue(key, out var bucket))
                    {
                        foreach (int idx in bucket) candidateIdxSet.Add(idx);
                    }
                }

                foreach (int idx in candidateIdxSet)
                {
                    var ct = uniqueContacts[idx];
                    if (assignedPhones.Contains(ct.Phone)) continue;
                    double sc = ArabicUtils.NameSimilarityFromTokens(subTokens, ct.Tokens);
                    if (sc >= 0.62)
                        candidatePairs.Add((s.Id, ct.Name, ct.Phone, sc));
                }
            }

            foreach (var pair in candidatePairs.OrderByDescending(p => p.Score))
            {
                if (resolved.ContainsKey(pair.SubId)) continue;
                if (assignedPhones.Contains(pair.Phone)) continue;

                int pct = Math.Clamp((int)Math.Round(pair.Score * 100.0), 0, 100);
                assignedPhones.Add(pair.Phone);
                resolved[pair.SubId] = (pair.ContactName, pair.Phone, "suggested_name", pct);
                stats.SuggestedByName++;
            }

            foreach (var s in needNameMatch)
            {
                if (!resolved.ContainsKey(s.Id))
                {
                    resolved[s.Id] = ("", "", "unlinked", 0);
                    stats.Unlinked++;
                }
            }

            extraDb.BeginTransaction();
            try
            {
                foreach (var kv in resolved)
                {
                    string sidStr = kv.Key.ToString();
                    using var chk = extraDb.RawQuery("SELECT 1 FROM subscriber_extras WHERE idsl = ?", new[] { sidStr });
                    using var cv = new ContentValues();
                    cv.Put("linked_contact_name", kv.Value.Name);
                    cv.Put("linked_contact_phone", kv.Value.Phone);
                    cv.Put("match_type", kv.Value.MatchType);
                    cv.Put("match_score", Math.Clamp(kv.Value.Score, 0, 100));
                    if (chk.MoveToFirst())
                        extraDb.Update("subscriber_extras", cv, "idsl = ?", new[] { sidStr });
                    else
                    {
                        cv.Put("idsl", kv.Key);
                        cv.Put("custom_order", 0);
                        cv.Put("local_note", "");
                        extraDb.Insert("subscriber_extras", null, cv);
                    }
                }
                extraDb.SetTransactionSuccessful();
            }
            finally { extraDb.EndTransaction(); }

            return stats;
        }
    }

    private static int ParseCycleParam(string cycleStr)
    {
        if (string.IsNullOrWhiteSpace(cycleStr) || cycleStr == "all" || cycleStr == "current") return 0;
        var parts = cycleStr.Split('|');
        if (parts.Length >= 2) return ArabicUtils.CycleSortKey(parts[0], parts[1]);
        return 0;
    }

    public ReportResult BuildReport(ReportRequest req)
    {
        lock (_lock)
        {
            using var mainDb = OpenDb(MainDbPath);
            using var extraDb = OpenDb(ExtraDbPath);
            var extrasMap = LoadExtrasMap(extraDb);

            var curReadMap = new Dictionary<int, (int Prev, int? Cur)>();
            using (var cr = mainDb.RawQuery("SELECT idsl, now_vsl, nullv FROM customers_reading", null))
            {
                while (cr.MoveToNext())
                    curReadMap[SafeInt(cr, 0)] = (SafeInt(cr, 1), cr.IsNull(2) ? null : cr.GetInt(2));
            }

            var currentRows = new List<ReportRowItem>();
            var currentColList = new List<CollectingRow>();
            var subProfileMap = new Dictionary<int, SubscriberProfile>();
            int currentCycleKey = 0;
            int currentYear = DateTime.Now.Year;
            string currentMonth = "";
            long activeBillTotal = 0;
            long activeCollectedTotal = 0;
            int fallbackOrder = 1;

            using (var c = mainDb.RawQuery(
                "SELECT idsl, namesl, meter_numsl, yearsl, mon_namesl, arearssl, mot_nosl, phnsl, nullv, date, dev, vill, state FROM customers_collecting ORDER BY rowid ASC",
                null))
            {
                while (c.MoveToNext())
                {
                    int id = SafeInt(c, 0);
                    string name = SafeStr(c, 1).Trim();
                    string meter = SafeStr(c, 2).Trim();
                    int year = SafeInt(c, 3);
                    string month = SafeStr(c, 4).Trim();
                    int bill = SafeInt(c, 5);
                    string collector = SafeStr(c, 6).Trim();
                    string phone = SafeStr(c, 7).Trim();
                    int paid = c.IsNull(8) ? 0 : c.GetInt(8);
                    string rawDate = SafeStr(c, 9).Trim();
                    int rem = c.IsNull(10) ? Math.Max(0, bill - paid) : c.GetInt(10);
                    string vill = SafeStr(c, 11).Trim();
                    string st = SafeStr(c, 12).Trim();
                    if (string.IsNullOrEmpty(st)) st = "0";

                    if (currentCycleKey == 0 && year > 0)
                    {
                        currentYear = year;
                        currentMonth = month;
                        currentCycleKey = ArabicUtils.CycleSortKey(year, month);
                    }

                    if (st == "0")
                    {
                        activeBillTotal += bill;
                        activeCollectedTotal += paid;
                    }

                    curReadMap.TryGetValue(id, out var rd);
                    extrasMap.TryGetValue(id, out var ex);
                    int ord = ex.Order > 0 ? ex.Order : fallbackOrder;
                    fallbackOrder++;

                    currentColList.Add(new CollectingRow
                    {
                        Id = id, Name = name, Village = vill, Bill = bill, Paid = paid, Remaining = rem, State = st
                    });

                    currentRows.Add(new ReportRowItem
                    {
                        SubscriberId = id,
                        Name = name,
                        Village = vill,
                        Year = year,
                        Month = month,
                        Bill = bill,
                        Paid = paid,
                        Remaining = rem,
                        PrevReading = rd.Prev,
                        CurrentReading = rd.Cur,
                        DateIso = ArabicUtils.ExtractIsoDate(rawDate),
                        State = st,
                        Note = ex.Note ?? "",
                        CustomOrder = ord,
                        Source = "الحالي"
                    });

                    subProfileMap[id] = new SubscriberProfile
                    {
                        SubscriberId = id,
                        Name = name,
                        MeterNo = meter,
                        Phone = phone,
                        LinkedContactName = ex.CName ?? "",
                        LinkedContactPhone = ex.CPhone ?? "",
                        Village = vill,
                        State = st,
                        CollectorNo = collector,
                        LastDate = ArabicUtils.ExtractIsoDate(rawDate),
                        Year = year,
                        Month = month,
                        Bill = bill,
                        Collected = paid,
                        Remaining = rem,
                        PrevReading = rd.Prev,
                        CurrentReading = rd.Cur,
                        Note = ex.Note ?? ""
                    };
                }
            }

            var currentSettlements = SyncAndLoadSettlementsInternal(extraDb, currentColList, currentYear, currentMonth);
            int selCycleKey = ParseCycleParam(req.SelectedCycle);

            var cycleSetMap = new Dictionary<(int CycleKey, int SubId), SettlementEntry>();
            using (var cs = extraDb.RawQuery("SELECT yearsl, mon_namesl, idsl, sub_name, village, kind, amount, note, created_at FROM cycle_settlements", null))
            {
                while (cs.MoveToNext())
                {
                    int cy = SafeInt(cs, 0);
                    string cm = SafeStr(cs, 1).Trim();
                    int sid = SafeInt(cs, 2);
                    int ck = ArabicUtils.CycleSortKey(cy, cm);
                    cycleSetMap[(ck, sid)] = new SettlementEntry
                    {
                        Year = cy,
                        Month = cm,
                        SubscriberId = sid,
                        Name = SafeStr(cs, 3).Trim(),
                        Village = SafeStr(cs, 4).Trim(),
                        Kind = SafeStr(cs, 5) == "تسوية" ? "تسوية" : "مفصول",
                        Amount = SafeInt(cs, 6),
                        Note = SafeStr(cs, 7),
                        CreatedAt = SafeStr(cs, 8)
                    };
                }
            }

            long settlementTotal = currentSettlements.Sum(s => (long)s.Amount);
            long netAfterDeduction = Math.Max(0, activeBillTotal - settlementTotal);
            double rateAfterDeduction = netAfterDeduction > 0
                ? Math.Round((double)activeCollectedTotal * 100.0 / netAfterDeduction, 1)
                : 0.0;

            if (req.ReportType == "settlements")
            {
                List<SettlementEntry> sourceList;
                string periodTxt;
                long cycleActiveBill = activeBillTotal;
                long cycleActiveCol = activeCollectedTotal;

                if (req.SelectedCycle == "current" || selCycleKey == 0 || selCycleKey == currentCycleKey)
                {
                    sourceList = currentSettlements;
                    periodTxt = $"الدورة الحالية: {currentMonth} / {currentYear}";
                }
                else if (req.SelectedCycle == "all")
                {
                    sourceList = cycleSetMap.Values
                        .OrderByDescending(x => ArabicUtils.CycleSortKey(x.Year, x.Month))
                        .ThenBy(x => x.SubscriberId)
                        .ToList();
                    periodTxt = "جميع الشهور (سجل المفصولين والتسوية)";
                }
                else
                {
                    sourceList = cycleSetMap
                        .Where(kv => kv.Key.CycleKey == selCycleKey)
                        .Select(kv => kv.Value)
                        .ToList();
                    var p = req.SelectedCycle.Split('|');
                    periodTxt = p.Length >= 2 ? $"دورة شهر {p[1]} / {p[0]}" : req.SelectedCycle;

                    if (p.Length >= 2)
                    {
                        using var ca = extraDb.RawQuery(
                            "SELECT total_bill, total_collected FROM archive_months WHERE yearsl = ? AND mon_namesl = ? LIMIT 1",
                            new[] { p[0], p[1] });
                        if (ca.MoveToFirst())
                        {
                            cycleActiveBill = ca.IsNull(0) ? 0 : ca.GetLong(0);
                            cycleActiveCol = ca.IsNull(1) ? 0 : ca.GetLong(1);
                        }
                    }
                }

                var setRows = sourceList.Select(s =>
                {
                    subProfileMap.TryGetValue(s.SubscriberId, out var sp);
                    return new ReportRowItem
                    {
                        SubscriberId = s.SubscriberId,
                        Name = !string.IsNullOrEmpty(s.Name) ? s.Name : (sp?.Name ?? s.SubscriberId.ToString()),
                        Village = !string.IsNullOrEmpty(s.Village) ? s.Village : (sp?.Village ?? ""),
                        Year = s.Year,
                        Month = s.Month,
                        Bill = s.Amount,
                        Paid = 0,
                        Remaining = s.Amount,
                        KindLabel = s.Kind,
                        Note = s.Note,
                        DateIso = s.CreatedAt,
                        PrevReading = sp?.PrevReading ?? 0,
                        CurrentReading = sp?.CurrentReading
                    };
                }).ToList();

                if (!string.IsNullOrEmpty(req.Village) && req.Village != "الكل")
                    setRows = setRows.Where(r => r.Village == req.Village).ToList();

                setRows = ApplyReportSort(setRows, req.SortMode);
                long setSum = setRows.Sum(r => (long)r.Bill);
                long netForCycle = Math.Max(0, cycleActiveBill - setSum);
                double rateForCycle = netForCycle > 0 ? Math.Round((double)cycleActiveCol * 100.0 / netForCycle, 1) : 0.0;

                return new ReportResult
                {
                    ReportType = "settlements",
                    Title = "تقرير المفصولين والتسوية",
                    PeriodText = periodTxt,
                    SelectedVillage = req.Village,
                    SelectedCycle = req.SelectedCycle,
                    FixedHeaderSubtitle = (!string.IsNullOrEmpty(req.Village) && req.Village != "الكل") ? $"المنطقة: {req.Village}" : "جميع المناطق",
                    TotalBill = setSum,
                    TotalCollected = 0,
                    TotalRemaining = setSum,
                    TotalUsage = setRows.Sum(r => (long)r.Usage),
                    RowCount = setRows.Count,
                    ActiveBillTotal = cycleActiveBill,
                    SettlementTotal = setSum,
                    NetBillAfterDeduction = netForCycle,
                    CollectionRateAfterDeduction = rateForCycle,
                    Rows = setRows
                };
            }

            bool wantCurrent = req.SelectedCycle == "current" || req.SelectedCycle == "all" || (selCycleKey > 0 && selCycleKey == currentCycleKey);
            bool wantArchives = req.ReportType == "single" || req.SelectedCycle == "all" || (selCycleKey > 0 && selCycleKey != currentCycleKey);

            var dedup = new Dictionary<(int Cycle, int SubId), ReportRowItem>();
            if (wantCurrent)
            {
                foreach (var r in currentRows)
                {
                    int ck = ArabicUtils.CycleSortKey(r.Year, r.Month);
                    if (cycleSetMap.TryGetValue((ck, r.SubscriberId), out var csHit))
                        r.KindLabel = csHit.Kind;
                    dedup[(ck, r.SubscriberId)] = r;
                }
            }

            if (wantArchives)
            {
                var archReadMap = new Dictionary<(int ArchId, int SubId), (int Prev, int? Cur)>();
                using (var car = extraDb.RawQuery("SELECT archive_id, idsl, now_vsl, nullv FROM archive_reading", null))
                {
                    while (car.MoveToNext())
                        archReadMap[(SafeInt(car, 0), SafeInt(car, 1))] = (SafeInt(car, 2), car.IsNull(3) ? null : car.GetInt(3));
                }

                using (var cac = extraDb.RawQuery(
                    "SELECT archive_id, idsl, namesl, yearsl, mon_namesl, arearssl, nullv, dev, vill, state, date FROM archive_collecting ORDER BY archive_id DESC, rowid ASC",
                    null))
                {
                    while (cac.MoveToNext())
                    {
                        int archId = SafeInt(cac, 0);
                        int sid = SafeInt(cac, 1);
                        int ay = SafeInt(cac, 3);
                        string am = SafeStr(cac, 4).Trim();
                        int ck = ArabicUtils.CycleSortKey(ay, am);
                        if (selCycleKey > 0 && ck != selCycleKey) continue;
                        if (dedup.ContainsKey((ck, sid))) continue;

                        int bill = SafeInt(cac, 5);
                        int paid = cac.IsNull(6) ? 0 : cac.GetInt(6);
                        int rem = cac.IsNull(7) ? Math.Max(0, bill - paid) : cac.GetInt(7);
                        archReadMap.TryGetValue((archId, sid), out var rd);
                        extrasMap.TryGetValue(sid, out var ex);
                        cycleSetMap.TryGetValue((ck, sid), out var csHit);

                        dedup[(ck, sid)] = new ReportRowItem
                        {
                            SubscriberId = sid,
                            Name = SafeStr(cac, 2).Trim(),
                            Village = SafeStr(cac, 8).Trim(),
                            Year = ay,
                            Month = am,
                            Bill = bill,
                            Paid = paid,
                            Remaining = rem,
                            PrevReading = rd.Prev,
                            CurrentReading = rd.Cur,
                            DateIso = ArabicUtils.ExtractIsoDate(SafeStr(cac, 10)),
                            State = string.IsNullOrEmpty(SafeStr(cac, 9).Trim()) ? "0" : SafeStr(cac, 9).Trim(),
                            KindLabel = csHit?.Kind ?? "",
                            Note = ex.Note ?? "",
                            CustomOrder = ex.Order > 0 ? ex.Order : 999999,
                            Source = "الأرشيف"
                        };
                    }
                }
            }

            IEnumerable<ReportRowItem> query = dedup.Values;

            if (req.ReportType == "single")
            {
                query = query.Where(r => r.SubscriberId == req.SubscriberId)
                             .OrderByDescending(r => ArabicUtils.CycleSortKey(r.Year, r.Month));
            }
            else
            {
                if (!req.IncludeStopped)
                    query = query.Where(r => r.State == "0");

                if (!string.IsNullOrEmpty(req.Village) && req.Village != "الكل")
                    query = query.Where(r => r.Village == req.Village);

                query = req.ReportType switch
                {
                    "paid" => query.Where(r => r.Paid > 0),
                    "deferred" => query.Where(r => r.Paid > 0 && r.Remaining > 0),
                    "unpaid" => query.Where(r => r.Paid == 0),
                    _ => query
                };

                query = ApplyReportSort(query.ToList(), req.SortMode);
            }

            var finalRows = query.ToList();

            string title = req.ReportType switch
            {
                "paid" => "تقرير المتحصل",
                "deferred" => "تقرير المؤجل (المسدد جزئياً)",
                "unpaid" => "تقرير غير المسددين",
                "village" => $"تقرير منطقة: {(string.IsNullOrEmpty(req.Village) || req.Village == "الكل" ? "جميع المناطق" : req.Village)}",
                "single" => subProfileMap.TryGetValue(req.SubscriberId, out var sp0) ? $"تقرير مشترك: {sp0.Name}" : $"تقرير مشترك ({req.SubscriberId})",
                _ => "تقرير التحصيل الشامل"
            };

            string periodText;
            if (req.SelectedCycle == "all")
                periodText = "جميع الشهور (الحالي + الأرشيف)";
            else if (req.SelectedCycle == "current" || selCycleKey == 0)
                periodText = $"الدورة الحالية: {currentMonth} / {currentYear}";
            else
            {
                var p = req.SelectedCycle.Split('|');
                periodText = p.Length >= 2 ? $"دورة شهر {p[1]} / {p[0]}" : req.SelectedCycle;
            }

            string fixedSub = "";
            if (req.ReportType == "village" || (!string.IsNullOrEmpty(req.Village) && req.Village != "الكل"))
                fixedSub = $"المنطقة: {req.Village}  |  {periodText}";
            else if (req.ReportType == "single" && subProfileMap.TryGetValue(req.SubscriberId, out var sp1))
                fixedSub = $"رقم: {sp1.SubscriberId}  |  المنطقة: {sp1.Village}  |  العداد: {sp1.MeterNo}";

            subProfileMap.TryGetValue(req.SubscriberId, out var subscriberProfile);

            return new ReportResult
            {
                ReportType = req.ReportType,
                Title = title,
                PeriodText = periodText,
                SelectedVillage = req.Village,
                SelectedCycle = req.SelectedCycle,
                FixedHeaderSubtitle = fixedSub,
                TotalBill = finalRows.Sum(r => (long)r.Bill),
                TotalCollected = finalRows.Sum(r => (long)r.Paid),
                TotalRemaining = finalRows.Sum(r => (long)r.Remaining),
                TotalUsage = finalRows.Sum(r => (long)r.Usage),
                RowCount = finalRows.Count,
                ActiveBillTotal = activeBillTotal,
                SettlementTotal = settlementTotal,
                NetBillAfterDeduction = netAfterDeduction,
                CollectionRateAfterDeduction = rateAfterDeduction,
                Subscriber = req.ReportType == "single" ? subscriberProfile : null,
                Rows = finalRows
            };
        }
    }

    private static List<ReportRowItem> ApplyReportSort(List<ReportRowItem> rows, string sortMode)
    {
        return sortMode switch
        {
            "id" => rows.OrderBy(r => r.SubscriberId).ThenByDescending(r => ArabicUtils.CycleSortKey(r.Year, r.Month)).ToList(),
            "name" => rows.OrderBy(r => r.Name, StringComparer.CurrentCulture).ToList(),
            "remaining_desc" => rows.OrderByDescending(r => r.Remaining).ThenBy(r => r.SubscriberId).ToList(),
            "paid_desc" => rows.OrderByDescending(r => r.Paid).ThenBy(r => r.SubscriberId).ToList(),
            "bill_desc" => rows.OrderByDescending(r => r.Bill).ThenBy(r => r.SubscriberId).ToList(),
            "usage_desc" => rows.OrderByDescending(r => r.Usage).ThenBy(r => r.SubscriberId).ToList(),
            _ => rows.OrderBy(r => r.CustomOrder).ThenBy(r => r.SubscriberId).ToList()
        };
    }

    public (bool Ok, string Message) CreateBackupToDownloads(Context context, bool alsoBackupLocalExtra)
    {
        lock (_lock)
        {
            if (!File.Exists(MainDbPath)) return (false, "لا توجد قاعدة بيانات للنسخ الاحتياطي");
            using (var db = OpenDb(MainDbPath)) { }

            string stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            string mainName = $"fatoraty_{stamp}.db";
            var res = BackupStorageHelper.SaveToDownloadsFatoraty(context, MainDbPath, mainName);
            if (!res.Ok) return res;

            CreateAutoBackupInternal("نسخة يدوية (حُفظت أيضاً في Download/Fatoraty)");

            if (alsoBackupLocalExtra && File.Exists(ExtraDbPath))
            {
                using (var edb = OpenDb(ExtraDbPath)) { }
                BackupStorageHelper.SaveToDownloadsFatoraty(context, ExtraDbPath, $"local_extra_{stamp}.db");
                return (true, $"تم حفظ قاعدة البيانات والبيانات المحلية في Download/Fatoraty ({mainName})");
            }

            return res;
        }
    }

    private string CreateAutoBackupInternal(string reason)
    {
        if (!File.Exists(MainDbPath)) return "";
        using (var db = OpenDb(MainDbPath)) { }

        string stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
        string fileName = $"fatoraty_backup_{stamp}.db";
        string dest = System.IO.Path.Combine(BackupsDir, fileName);
        File.Copy(MainDbPath, dest, true);
        long size = new FileInfo(dest).Length;

        using var extraDb = OpenDb(ExtraDbPath);
        extraDb.BeginTransaction();
        try
        {
            using var cv = new ContentValues();
            cv.Put("file_name", fileName);
            cv.Put("reason", reason);
            cv.Put("created_at", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            cv.Put("size_bytes", size);
            extraDb.Insert("backups_log", null, cv);
            extraDb.SetTransactionSuccessful();
        }
        finally { extraDb.EndTransaction(); }

        return fileName;
    }

    public (bool Ok, string Message) ArchiveCurrentMonth()
    {
        lock (_lock)
        {
            CreateAutoBackupInternal("نسخة تلقائية قبل الأرشفة");

            using var mainDb = OpenDb(MainDbPath);
            using var extraDb = OpenDb(ExtraDbPath);

            int year = DateTime.Now.Year;
            string month = DateTime.Now.Month.ToString();
            int totalSubs = 0, activeCount = 0;
            long totalBill = 0, totalCollected = 0;

            using (var c = mainDb.RawQuery("SELECT yearsl, mon_namesl, arearssl, nullv, state FROM customers_collecting", null))
            {
                while (c.MoveToNext())
                {
                    if (totalSubs == 0)
                    {
                        year = SafeInt(c, 0);
                        month = SafeStr(c, 1).Trim();
                    }
                    totalSubs++;
                    string st = SafeStr(c, 4);
                    if (st == "0" || string.IsNullOrEmpty(st))
                    {
                        activeCount++;
                        totalBill += SafeInt(c, 2);
                    }
                    totalCollected += c.IsNull(3) ? 0 : c.GetInt(3);
                }
            }

            if (totalSubs == 0) return (false, "لا توجد بيانات في الشهر الحالي لأرشفتها");

            extraDb.BeginTransaction();
            try
            {
                using (var oldC = extraDb.RawQuery("SELECT archive_id FROM archive_months WHERE yearsl = ? AND mon_namesl = ?", new[] { year.ToString(), month }))
                {
                    while (oldC.MoveToNext())
                    {
                        string aid = SafeInt(oldC, 0).ToString();
                        extraDb.Delete("archive_collecting", "archive_id = ?", new[] { aid });
                        extraDb.Delete("archive_reading", "archive_id = ?", new[] { aid });
                        extraDb.Delete("archive_collecting_bydate", "archive_id = ?", new[] { aid });
                        extraDb.Delete("archive_months", "archive_id = ?", new[] { aid });
                    }
                }

                using var cvM = new ContentValues();
                cvM.Put("yearsl", year);
                cvM.Put("mon_namesl", month);
                cvM.Put("archived_at", DateTime.Now.ToString("yyyy-MM-dd HH:mm"));
                cvM.Put("subscriber_count", totalSubs);
                cvM.Put("active_count", activeCount);
                cvM.Put("total_bill", totalBill);
                cvM.Put("total_collected", totalCollected);
                long archId = extraDb.InsertOrThrow("archive_months", null, cvM);

                using (var c = mainDb.RawQuery("SELECT idsl, namesl, meter_numsl, yearsl, mon_namesl, arearssl, mot_nosl, phnsl, nullv, date, dev, vill, state FROM customers_collecting", null))
                {
                    while (c.MoveToNext())
                    {
                        using var cv = new ContentValues();
                        cv.Put("archive_id", archId);
                        cv.Put("idsl", SafeInt(c, 0));
                        cv.Put("namesl", SafeStr(c, 1));
                        cv.Put("meter_numsl", SafeStr(c, 2));
                        cv.Put("yearsl", SafeInt(c, 3));
                        cv.Put("mon_namesl", SafeStr(c, 4));
                        cv.Put("arearssl", SafeInt(c, 5));
                        cv.Put("mot_nosl", SafeStr(c, 6));
                        cv.Put("phnsl", SafeStr(c, 7));
                        if (c.IsNull(8)) cv.PutNull("nullv"); else cv.Put("nullv", c.GetInt(8));
                        cv.Put("date", SafeStr(c, 9));
                        cv.Put("dev", SafeInt(c, 10));
                        cv.Put("vill", SafeStr(c, 11));
                        cv.Put("state", SafeStr(c, 12));
                        extraDb.Insert("archive_collecting", null, cv);
                    }
                }

                using (var c = mainDb.RawQuery("SELECT idsl, namesl, meter_numsl, yearsl, mon_namesl, now_vsl, phnsl, nullv, vill, state FROM customers_reading", null))
                {
                    while (c.MoveToNext())
                    {
                        using var cv = new ContentValues();
                        cv.Put("archive_id", archId);
                        cv.Put("idsl", SafeInt(c, 0));
                        cv.Put("namesl", SafeStr(c, 1));
                        cv.Put("meter_numsl", SafeStr(c, 2));
                        cv.Put("yearsl", SafeInt(c, 3));
                        cv.Put("mon_namesl", SafeStr(c, 4));
                        cv.Put("now_vsl", SafeInt(c, 5));
                        cv.Put("phnsl", SafeStr(c, 6));
                        if (c.IsNull(7)) cv.PutNull("nullv"); else cv.Put("nullv", c.GetInt(7));
                        cv.Put("vill", SafeStr(c, 8));
                        cv.Put("state", SafeStr(c, 9));
                        extraDb.Insert("archive_reading", null, cv);
                    }
                }

                using (var c = mainDb.RawQuery("SELECT idsl, namesl, yearsl, mon_namesl, mot_nosl, nullv, date FROM customers_collecting_bydate", null))
                {
                    while (c.MoveToNext())
                    {
                        using var cv = new ContentValues();
                        cv.Put("archive_id", archId);
                        cv.Put("idsl", SafeStr(c, 0));
                        cv.Put("namesl", SafeStr(c, 1));
                        cv.Put("yearsl", SafeStr(c, 2));
                        cv.Put("mon_namesl", SafeStr(c, 3));
                        cv.Put("mot_nosl", SafeStr(c, 4));
                        cv.Put("nullv", SafeStr(c, 5));
                        cv.Put("date", SafeStr(c, 6));
                        extraDb.Insert("archive_collecting_bydate", null, cv);
                    }
                }

                extraDb.SetTransactionSuccessful();
            }
            finally { extraDb.EndTransaction(); }

            return (true, $"تمت أرشفة دورة {month} / {year} بنجاح مع الحفاظ على جميع القيم الحالية");
        }
    }

    public (bool Ok, string Message) DeleteArchive(int archiveId)
    {
        lock (_lock)
        {
            using var extraDb = OpenDb(ExtraDbPath);
            extraDb.BeginTransaction();
            try
            {
                string[] arg = { archiveId.ToString() };
                extraDb.Delete("archive_collecting", "archive_id = ?", arg);
                extraDb.Delete("archive_reading", "archive_id = ?", arg);
                extraDb.Delete("archive_collecting_bydate", "archive_id = ?", arg);
                extraDb.Delete("archive_months", "archive_id = ?", arg);
                extraDb.SetTransactionSuccessful();
            }
            finally { extraDb.EndTransaction(); }
            return (true, "تم حذف الأرشيف المحدد");
        }
    }

    public (bool Ok, string Message) ClearSheet(string target)
    {
        lock (_lock)
        {
            CreateAutoBackupInternal($"قبل مسح كشف {(target == "reading" ? "القراءة" : "التحصيل")}");
            using var mainDb = OpenDb(MainDbPath);
            mainDb.BeginTransaction();
            try
            {
                if (target == "reading")
                {
                    mainDb.ExecSQL("UPDATE customers_reading SET nullv = NULL");
                }
                else if (target == "collecting")
                {
                    mainDb.ExecSQL("UPDATE customers_collecting SET nullv = NULL, date = NULL, dev = arearssl");
                    mainDb.ExecSQL("DELETE FROM customers_collecting_bydate");
                }
                else return (false, "هدف غير معروف");
                mainDb.SetTransactionSuccessful();
            }
            finally { mainDb.EndTransaction(); }
            return (true, "تم مسح الكشف بنجاح (مع حفظ نسخة احتياطية)");
        }
    }

    private static bool ArchiveExistsInternal(SQLiteDatabase extraDb, int year, string month)
    {
        using var c = extraDb.RawQuery(
            "SELECT 1 FROM archive_months WHERE yearsl = ? AND mon_namesl = ? LIMIT 1",
            new[] { year.ToString(), month ?? "" });
        return c.MoveToFirst();
    }

    private (bool Archived, int Year, string Month, string Message) ArchiveFromDbPathInternal(string sourceDbPath, bool skipIfExists)
    {
        using var srcDb = SQLiteDatabase.OpenDatabase(sourceDbPath, null, DatabaseOpenFlags.OpenReadonly);
        using var extraDb = OpenDb(ExtraDbPath);

        int year = DateTime.Now.Year;
        string month = "";
        int totalSubs = 0, activeCount = 0;
        long totalBill = 0, totalCollected = 0;

        using (var c = srcDb.RawQuery("SELECT yearsl, mon_namesl, arearssl, nullv, state FROM customers_collecting", null))
        {
            while (c.MoveToNext())
            {
                if (totalSubs == 0)
                {
                    year = SafeInt(c, 0);
                    month = SafeStr(c, 1).Trim();
                }
                totalSubs++;
                string st = SafeStr(c, 4);
                if (st == "0" || string.IsNullOrEmpty(st))
                {
                    activeCount++;
                    totalBill += SafeInt(c, 2);
                }
                totalCollected += c.IsNull(3) ? 0 : c.GetInt(3);
            }
        }

        if (totalSubs == 0) return (false, year, month, "الملف لا يحتوي على بيانات تحصيل");
        if (skipIfExists && ArchiveExistsInternal(extraDb, year, month))
            return (false, year, month, $"دورة {month} / {year} موجودة مسبقاً في الأرشيف");

        extraDb.BeginTransaction();
        try
        {
            using var cvM = new ContentValues();
            cvM.Put("yearsl", year);
            cvM.Put("mon_namesl", month);
            cvM.Put("archived_at", DateTime.Now.ToString("yyyy-MM-dd HH:mm"));
            cvM.Put("subscriber_count", totalSubs);
            cvM.Put("active_count", activeCount);
            cvM.Put("total_bill", totalBill);
            cvM.Put("total_collected", totalCollected);
            long archId = extraDb.InsertOrThrow("archive_months", null, cvM);

            using (var c = srcDb.RawQuery("SELECT idsl, namesl, meter_numsl, yearsl, mon_namesl, arearssl, mot_nosl, phnsl, nullv, date, dev, vill, state FROM customers_collecting", null))
            {
                while (c.MoveToNext())
                {
                    using var cv = new ContentValues();
                    cv.Put("archive_id", archId);
                    cv.Put("idsl", SafeInt(c, 0));
                    cv.Put("namesl", SafeStr(c, 1));
                    cv.Put("meter_numsl", SafeStr(c, 2));
                    cv.Put("yearsl", SafeInt(c, 3));
                    cv.Put("mon_namesl", SafeStr(c, 4));
                    cv.Put("arearssl", SafeInt(c, 5));
                    cv.Put("mot_nosl", SafeStr(c, 6));
                    cv.Put("phnsl", SafeStr(c, 7));
                    if (c.IsNull(8)) cv.PutNull("nullv"); else cv.Put("nullv", c.GetInt(8));
                    cv.Put("date", SafeStr(c, 9));
                    cv.Put("dev", SafeInt(c, 10));
                    cv.Put("vill", SafeStr(c, 11));
                    cv.Put("state", SafeStr(c, 12));
                    extraDb.Insert("archive_collecting", null, cv);
                }
            }

            using (var c = srcDb.RawQuery("SELECT idsl, namesl, meter_numsl, yearsl, mon_namesl, now_vsl, phnsl, nullv, vill, state FROM customers_reading", null))
            {
                while (c.MoveToNext())
                {
                    using var cv = new ContentValues();
                    cv.Put("archive_id", archId);
                    cv.Put("idsl", SafeInt(c, 0));
                    cv.Put("namesl", SafeStr(c, 1));
                    cv.Put("meter_numsl", SafeStr(c, 2));
                    cv.Put("yearsl", SafeInt(c, 3));
                    cv.Put("mon_namesl", SafeStr(c, 4));
                    cv.Put("now_vsl", SafeInt(c, 5));
                    cv.Put("phnsl", SafeStr(c, 6));
                    if (c.IsNull(7)) cv.PutNull("nullv"); else cv.Put("nullv", c.GetInt(7));
                    cv.Put("vill", SafeStr(c, 8));
                    cv.Put("state", SafeStr(c, 9));
                    extraDb.Insert("archive_reading", null, cv);
                }
            }

            try
            {
                using var c = srcDb.RawQuery("SELECT idsl, namesl, yearsl, mon_namesl, mot_nosl, nullv, date FROM customers_collecting_bydate", null);
                while (c.MoveToNext())
                {
                    using var cv = new ContentValues();
                    cv.Put("archive_id", archId);
                    cv.Put("idsl", SafeStr(c, 0));
                    cv.Put("namesl", SafeStr(c, 1));
                    cv.Put("yearsl", SafeStr(c, 2));
                    cv.Put("mon_namesl", SafeStr(c, 3));
                    cv.Put("mot_nosl", SafeStr(c, 4));
                    cv.Put("nullv", SafeStr(c, 5));
                    cv.Put("date", SafeStr(c, 6));
                    extraDb.Insert("archive_collecting_bydate", null, cv);
                }
            }
            catch { }

            extraDb.SetTransactionSuccessful();
        }
        finally { extraDb.EndTransaction(); }

        return (true, year, month, $"تمت أرشفة دورة {month} / {year} بنجاح");
    }

    public (bool Ok, string Message) ImportFileToArchive(string tempFilePath)
    {
        lock (_lock)
        {
            try
            {
                using var testDb = SQLiteDatabase.OpenDatabase(tempFilePath, null, DatabaseOpenFlags.OpenReadonly);
                var tables = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                using var c = testDb.RawQuery("SELECT name FROM sqlite_master WHERE type='table'", null);
                while (c.MoveToNext()) tables.Add(SafeStr(c, 0));

                if (!tables.Contains("customers_collecting") || !tables.Contains("customers_reading"))
                    return (false, "الملف المختار لا يحتوي على جداول فاتورتي المطلوبة");
            }
            catch (Exception ex)
            {
                return (false, "الملف ليس قاعدة بيانات SQLite صالحة: " + ex.Message);
            }

            var res = ArchiveFromDbPathInternal(tempFilePath, skipIfExists: true);
            return (res.Archived, res.Message);
        }
    }

    public RestoreDbResult RestoreMainDatabaseFromFile(string tempFilePath)
    {
        lock (_lock)
        {
            var result = new RestoreDbResult();
            int incomingCycleKey = 0;
            var incomingPrevMap = new Dictionary<int, (string Name, int Prev)>();

            try
            {
                using var testDb = SQLiteDatabase.OpenDatabase(tempFilePath, null, DatabaseOpenFlags.OpenReadonly);
                var tables = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                using (var c = testDb.RawQuery("SELECT name FROM sqlite_master WHERE type='table'", null))
                {
                    while (c.MoveToNext()) tables.Add(SafeStr(c, 0));
                }

                if (!tables.Contains("customers_collecting") || !tables.Contains("customers_reading"))
                {
                    result.Ok = false;
                    result.Message = "الملف المختار لا يحتوي على جداول فاتورتي المطلوبة";
                    return result;
                }

                using (var cr = testDb.RawQuery("SELECT idsl, namesl, yearsl, mon_namesl, now_vsl FROM customers_reading", null))
                {
                    while (cr.MoveToNext())
                    {
                        if (incomingCycleKey == 0)
                            incomingCycleKey = ArabicUtils.CycleSortKey(SafeInt(cr, 2), SafeStr(cr, 3));
                        incomingPrevMap[SafeInt(cr, 0)] = (SafeStr(cr, 1).Trim(), SafeInt(cr, 4));
                    }
                }
            }
            catch (Exception ex)
            {
                result.Ok = false;
                result.Message = "الملف ليس قاعدة بيانات SQLite صالحة: " + ex.Message;
                return result;
            }

            string archiveNote = "";
            if (File.Exists(MainDbPath))
            {
                try
                {
                    using var oldDb = SQLiteDatabase.OpenDatabase(MainDbPath, null, DatabaseOpenFlags.OpenReadonly);
                    int oldCycleKey = 0;
                    var oldEntered = new List<(int Id, string Name, int Entered)>();
                    using (var co = oldDb.RawQuery("SELECT idsl, namesl, yearsl, mon_namesl, nullv FROM customers_reading WHERE nullv IS NOT NULL", null))
                    {
                        while (co.MoveToNext())
                        {
                            if (oldCycleKey == 0)
                                oldCycleKey = ArabicUtils.CycleSortKey(SafeInt(co, 2), SafeStr(co, 3));
                            oldEntered.Add((SafeInt(co, 0), SafeStr(co, 1).Trim(), SafeInt(co, 4)));
                        }
                    }

                    if (oldEntered.Count > 0 && incomingCycleKey > oldCycleKey)
                    {
                        foreach (var item in oldEntered)
                        {
                            if (incomingPrevMap.TryGetValue(item.Id, out var inc) && inc.Prev != item.Entered)
                            {
                                result.ReadingConflicts.Add(new ReadingConflictItem
                                {
                                    SubscriberId = item.Id,
                                    Name = !string.IsNullOrEmpty(inc.Name) ? inc.Name : item.Name,
                                    LocalEnteredReading = item.Entered,
                                    IncomingPrevReading = inc.Prev
                                });
                            }
                        }
                    }
                }
                catch { }

                CreateAutoBackupInternal("نسخة تلقائية قبل Restore DB");
                try
                {
                    var arch = ArchiveFromDbPathInternal(MainDbPath, skipIfExists: true);
                    archiveNote = arch.Archived
                        ? $" (وأُرشفت دورة {arch.Month}/{arch.Year} تلقائياً)"
                        : "";
                }
                catch { }
            }

            foreach (string ext in new[] { "-wal", "-shm", "-journal" })
            {
                string p = MainDbPath + ext;
                if (File.Exists(p)) try { File.Delete(p); } catch { }
            }

            File.Copy(tempFilePath, MainDbPath, true);
            EnsureMainSchema();
            result.Ok = true;
            result.Message = "تم استعادة قاعدة البيانات بنجاح" + archiveNote;
            return result;
        }
    }

    public RestoreDbResult RestoreBackupByName(string fileName)
    {
        string safe = System.IO.Path.GetFileName(fileName);
        string path = System.IO.Path.Combine(BackupsDir, safe);
        if (!File.Exists(path)) return new RestoreDbResult { Ok = false, Message = "ملف النسخة الاحتياطية غير موجود" };
        return RestoreMainDatabaseFromFile(path);
    }

    public (bool Ok, string PathOrError, string SummaryText) PrepareAdminExport(bool arabicDigits)
    {
        lock (_lock)
        {
            if (!File.Exists(MainDbPath)) return (false, "قاعدة البيانات غير موجودة", "");

            long activeBill = 0, collected = 0;
            int activeCount = 0;
            int year = DateTime.Now.Year;
            string month = "";

            using (var mainDb = OpenDb(MainDbPath))
            {
                using (var c = mainDb.RawQuery("SELECT name FROM sqlite_master WHERE type='table'", null))
                {
                    while (c.MoveToNext())
                    {
                        string t = SafeStr(c, 0);
                        if (!AllowedMainTables.Contains(t))
                            return (false, $"تحذير: يوجد جدول غير قياسي في القاعدة ({t})", "");
                    }
                }

                using (var c = mainDb.RawQuery("SELECT yearsl, mon_namesl, arearssl, nullv, state FROM customers_collecting", null))
                {
                    while (c.MoveToNext())
                    {
                        if (year == DateTime.Now.Year && SafeInt(c, 0) > 0) year = SafeInt(c, 0);
                        if (string.IsNullOrEmpty(month)) month = SafeStr(c, 1);
                        if (SafeStr(c, 4) == "0")
                        {
                            activeCount++;
                            activeBill += SafeInt(c, 2);
                        }
                        collected += c.IsNull(3) ? 0 : c.GetInt(3);
                    }
                }
            }

            string outPath = System.IO.Path.Combine(ShareDir, "fatoraty.db");
            File.Copy(MainDbPath, outPath, true);
            string summary = ArabicUtils.FormatDisplay(
                $"قاعدة بيانات فاتورتي (دورة {month} / {year})\nالمحصل: {ArabicUtils.FormatNum(collected, arabicDigits, true)} ريال من أصل {ArabicUtils.FormatNum(activeBill, arabicDigits, true)} ريال ({ArabicUtils.FormatNum(activeCount, arabicDigits)} مشترك نشط).",
                arabicDigits);
            return (true, outPath, summary);
        }
    }
}
