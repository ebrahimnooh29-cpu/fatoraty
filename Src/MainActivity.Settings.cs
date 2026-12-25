#pragma warning disable CA1422

using Android.App;
using Android.Graphics;
using Android.Text;
using Android.Views;
using Android.Widget;

namespace FatoratyApp;

public sealed partial class MainActivity
{
    private View BuildSettingsTab()
    {
        _settingsScroll = new ScrollView(this)
        {
            LayoutDirection = Android.Views.LayoutDirection.Rtl
        };
        return _settingsScroll;
    }

    private void PopulateSettingsContent()
    {
        _settingsScroll.RemoveAllViews();
        var root = UiKit.VBox(this, 10);

        var prefCard = UiKit.Card(this, _theme, 12, 10);
        prefCard.AddView(UiKit.Label(this, "⚙️ التحكم والمظهر والأرقام والتنبيهات", _theme.Text, 14.5f, true));

        var editSw = MakeSwitchRow(prefCard, "تفعيل وضع الإدخال والتعديل (القراءات والتحصيل)", _data.Settings.AllowEditData);
        editSw.CheckedChange += (_, e) =>
        {
            _data.Settings.AllowEditData = e.IsChecked;
            _db.SaveSettings(_data.Settings);
            RefreshHeader();
            ShowToast(e.IsChecked ? "تم تفعيل وضع الإدخال والتعديل" : "تم إغلاق وضع الإدخال والتعديل");
        };

        var digitsSw = MakeSwitchRow(prefCard, "عرض الأرقام العربية/الهندية (١٢٣) — إيقاف = إنجليزية (0-9)", _data.Settings.ArabicDigits);
        digitsSw.CheckedChange += (_, e) =>
        {
            _data.Settings.ArabicDigits = e.IsChecked;
            _db.SaveSettings(_data.Settings);
            MarkAllDirty();
            RefreshHeader();
            ShowToast(e.IsChecked ? "تم التبديل إلى الأرقام الهندية (١٢٣)" : "تم التبديل إلى الأرقام الإنجليزية (0-9)");
        };

        var darkSw = MakeSwitchRow(prefCard, "الوضع الليلي", _data.Settings.DarkMode);
        darkSw.CheckedChange += (_, e) =>
        {
            _data.Settings.DarkMode = e.IsChecked;
            _db.SaveSettings(_data.Settings);
            RebuildEntireUiForThemeChange();
        };

        var fastScrollSw = MakeSwitchRow(prefCard, "إظهار شريط السحب السريع في القوائم (FastScroll)", _data.Settings.EnableFastScroll);
        fastScrollSw.CheckedChange += (_, e) =>
        {
            _data.Settings.EnableFastScroll = e.IsChecked;
            _db.SaveSettings(_data.Settings);
            ApplyFastScrollPreference();
            ShowToast(e.IsChecked ? "تم تفعيل شريط السحب السريع" : "تم إيقاف شريط السحب السريع");
        };

        var projLbl = UiKit.Label(this, "اسم المشروع (يظهر في تقارير PDF):", _theme.Muted, 11.5f);
        var plblLp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent);
        plblLp.TopMargin = UiKit.Dp(this, 10);
        projLbl.LayoutParameters = plblLp;
        prefCard.AddView(projLbl);

        var projEt = UiKit.Input(this, _theme, "اسم المشروع...");
        projEt.Text = _data.Settings.ProjectName;
        prefCard.AddView(projEt);

        var limLbl = UiKit.Label(this, "حد الاستهلاك الاحتياطي (عند عدم وجود سجل استهلاك سابق للمشترك):", _theme.Muted, 11.5f);
        var llblLp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent);
        llblLp.TopMargin = UiKit.Dp(this, 8);
        limLbl.LayoutParameters = llblLp;
        prefCard.AddView(limLbl);

        var limEt = UiKit.Input(this, _theme, "مثلاً 60", InputTypes.ClassNumber);
        limEt.Text = _data.Settings.HighConsumptionLimit.ToString();
        prefCard.AddView(limEt);

        var supLbl = UiKit.Label(this, "رقم المشرف (لإرسال ملخص اليوم أو النسخة عبر واتساب):", _theme.Muted, 11.5f);
        var slblLp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent);
        slblLp.TopMargin = UiKit.Dp(this, 8);
        supLbl.LayoutParameters = slblLp;
        prefCard.AddView(supLbl);

        var supRow = UiKit.HBox(this);
        var supEt = UiKit.Input(this, _theme, "77XXXXXXX", InputTypes.ClassPhone);
        supEt.LayoutParameters = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f);
        supEt.Text = _data.Settings.SupervisorPhones;
        supRow.AddView(supEt);

        var sendTodayBtn = UiKit.StyledBtn(this, "📤 ملخص اليوم", _theme.Success, Color.White, 8, 11.5f);
        var stlp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.WrapContent, ViewGroup.LayoutParams.WrapContent);
        stlp.RightMargin = UiKit.Dp(this, 6);
        sendTodayBtn.LayoutParameters = stlp;
        sendTodayBtn.Click += (_, _) =>
        {
            _data.Settings.SupervisorPhones = supEt.Text?.Trim() ?? "";
            _db.SaveSettings(_data.Settings);
            SendTodaySummaryToSupervisors();
        };
        supRow.AddView(sendTodayBtn);
        prefCard.AddView(supRow);

        var savePrefBtn = UiKit.StyledBtn(this, "💾 حفظ إعدادات المشروع والتنبيهات", _theme.Primary, Color.White, 8, 12.5f);
        var splp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent);
        splp.TopMargin = UiKit.Dp(this, 10);
        savePrefBtn.LayoutParameters = splp;
        savePrefBtn.Click += (_, _) =>
        {
            _data.Settings.ProjectName = string.IsNullOrWhiteSpace(projEt.Text) ? "مشروع المياه - فاتورتي" : projEt.Text.Trim();
            string limRaw = ArabicUtils.ToAsciiDigits(limEt.Text ?? "").Trim();
            if (int.TryParse(limRaw, out int limVal) && limVal > 0)
                _data.Settings.HighConsumptionLimit = limVal;
            _data.Settings.SupervisorPhones = supEt.Text?.Trim() ?? "";
            _db.SaveSettings(_data.Settings);
            MarkAllDirty();
            ShowToast("تم حفظ الإعدادات بنجاح");
        };
        prefCard.AddView(savePrefBtn);
        root.AddView(prefCard);

        var dbCard = UiKit.Card(this, _theme, 12, 10);
        dbCard.AddView(UiKit.Label(this, "🗄️ قاعدة بيانات المسؤول (fatoraty.db)", _theme.Text, 14.5f, true));
        dbCard.AddView(UiKit.Label(this, "يحافظ ملف fatoraty.db على الجداول القياسية؛ ويمكنك إرسال النسخة للمسؤول أو لرقم المشرف مباشرة.", _theme.Muted, 11.5f));

        AddActionButton(dbCard, "📤 إرسال الشهر الحالي للمسؤول (واتساب)", _theme.Success, () =>
        {
            var res = _db.PrepareAdminExport(ArabicDigits);
            if (!res.Ok) { ShowToast(res.PathOrError); return; }
            ShareFile(res.PathOrError, "application/octet-stream", res.SummaryText, preferWhatsApp: true);
        });

        AddActionButton(dbCard, "👤 إرسال النسخة لرقم المشرف (واتساب)", Color.ParseColor("#0D9488"), () =>
        {
            _data.Settings.SupervisorPhones = supEt.Text?.Trim() ?? "";
            _db.SaveSettings(_data.Settings);
            SendDbToSupervisorWhatsApp();
        });

        AddActionButton(dbCard, "💾 مشاركة / حفظ نسخة fatoraty.db", _theme.Primary, () =>
        {
            var res = _db.PrepareAdminExport(ArabicDigits);
            if (!res.Ok) { ShowToast(res.PathOrError); return; }
            ShareFile(res.PathOrError, "application/octet-stream", res.SummaryText, preferWhatsApp: false);
        });

        AddActionButton(dbCard, "📥 استيراد قاعدة بيانات (Restore DB)", _theme.Warning, () => LaunchDbPicker(false));
        root.AddView(dbCard);

        var bkCard = UiKit.Card(this, _theme, 12, 10);
        bkCard.AddView(UiKit.Label(this, "🛡️ النسخ الاحتياطية (Download/Fatoraty)", _theme.Text, 14.5f, true));
        bkCard.AddView(UiKit.Label(this, "حفظ ومعاينة واسترجاع وحذف نسخ fatoraty.db و local_extra.db.", _theme.Muted, 11.5f));

        AddActionButton(bkCard, "📁 حفظ نسخة احتياطية الآن في Download/Fatoraty", _theme.Primary, () =>
        {
            RunBackgroundTask("جاري حفظ النسخة الاحتياطية...", () => _db.CreateBackupToDownloads(this, alsoBackupLocalExtra: true));
        });

        AddActionButton(bkCard, "♻️ استعراض واسترجاع النسخ الاحتياطية (صفحة كاملة)", _theme.CardAlt, () => OpenBackupsPage("all"), _theme.Text);
        root.AddView(bkCard);

        var localCard = UiKit.Card(this, _theme, 12, 10);
        localCard.AddView(UiKit.Label(this, "🧰 أدوات الإدارة والتنظيم (صفحات كاملة)", _theme.Text, 14.5f, true));

        AddActionButton(localCard, "📱 ربط جهات الاتصال (مراجعة تفصيلية + حفظ للمسؤول)", _theme.Primary, () => OpenContactsPage("suggested"));
        AddActionButton(localCard, "↕️ الترتيب اليدوي والترتيب الذكي للمشتركين", _theme.CardAlt, OpenCustomSortPage, _theme.Text);
        AddActionButton(localCard, "🗂️ أرشفة الشهور السابقة", _theme.CardAlt, () => OpenArchivePage(), _theme.Text);
        AddActionButton(localCard, "💬 تعديل قوالب رسائل واتساب / SMS", _theme.CardAlt, OpenTemplatesPage, _theme.Text);
        root.AddView(localCard);

        if (BackupStorageHelper.HasCrashLog(this))
        {
            var crashCard = UiKit.Card(this, _theme, 12, 10);
            crashCard.AddView(UiKit.Label(this, "🐞 سجل الأعطال الفني", _theme.Warning, 13.5f, true));
            crashCard.AddView(UiKit.Label(this, "يوجد سجل أعطال مسجّل؛ يمكنك مشاركته لتشخيص أي إغلاق مفاجئ.", _theme.Muted, 11.5f));

            var cRow = UiKit.HBox(this);
            var crlp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent);
            crlp.TopMargin = UiKit.Dp(this, 6);
            cRow.LayoutParameters = crlp;

            var shareLogBtn = UiKit.StyledBtn(this, "📤 مشاركة سجل الأعطال", _theme.Warning, Color.White, 8, 12f);
            shareLogBtn.LayoutParameters = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1.3f);
            shareLogBtn.Click += (_, _) =>
            {
                string? path = BackupStorageHelper.PrepareCrashLogForShare(this, _db.ShareDir);
                if (string.IsNullOrEmpty(path)) { ShowToast("لا يوجد سجل أعطال"); return; }
                ShareFile(path, "text/plain", "سجل أعطال تطبيق فاتورتي", preferWhatsApp: false);
            };
            cRow.AddView(shareLogBtn);

            var clearLogBtn = UiKit.StyledBtn(this, "🗑️ مسح", _theme.CardAlt, _theme.Text, 8, 12f);
            var cllp = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 0.7f);
            cllp.RightMargin = UiKit.Dp(this, 6);
            clearLogBtn.LayoutParameters = cllp;
            clearLogBtn.Click += (_, _) =>
            {
                BackupStorageHelper.ClearCrashLog(this);
                ShowToast("تم مسح سجل الأعطال");
                PopulateSettingsContent();
            };
            cRow.AddView(clearLogBtn);
            crashCard.AddView(cRow);
            root.AddView(crashCard);
        }

        var dangerCard = UiKit.Card(this, _theme, 12, 16);
        dangerCard.AddView(UiKit.Label(this, "⚠️ إدارة الكشوف الحالية", _theme.Danger, 14f, true));
        AddActionButton(dangerCard, "🧹 مسح كشف القراءات الحالي", _theme.Danger, () => ConfirmClearSheet("reading", "القراءات"));
        AddActionButton(dangerCard, "🧹 مسح كشف التحصيل الحالي", _theme.Danger, () => ConfirmClearSheet("collecting", "التحصيل"));
        root.AddView(dangerCard);

        _settingsScroll.AddView(root);
    }

    private Switch MakeSwitchRow(LinearLayout parent, string title, bool initial)
    {
        var row = UiKit.HBox(this);
        row.SetGravity(GravityFlags.CenterVertical);
        var lp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent);
        lp.TopMargin = UiKit.Dp(this, 8);
        row.LayoutParameters = lp;

        var lbl = UiKit.Label(this, title, _theme.Text, 12.5f, false);
        lbl.LayoutParameters = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f);
        var sw = new Switch(this) { Checked = initial };
        row.AddView(lbl);
        row.AddView(sw);
        parent.AddView(row);
        return sw;
    }

    private void AddActionButton(LinearLayout parent, string text, Color bg, Action onClick, Color? fg = null)
    {
        var btn = UiKit.StyledBtn(this, text, bg, fg ?? Color.White, 10, 12.5f);
        var lp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent);
        lp.TopMargin = UiKit.Dp(this, 7);
        btn.LayoutParameters = lp;
        btn.Click += (_, _) => onClick();
        parent.AddView(btn);
    }

    private void ConfirmClearSheet(string target, string label)
    {
        UiKit.DialogBuilder(this, _theme)
            .SetTitle($"مسح كشف {label}")
            .SetMessage($"هل أنت متأكد من مسح كشف {label} الحالي؟ سيتم أخذ نسخة احتياطية تلقائية قبل المسح.")
            .SetPositiveButton("نعم، امسح", (_, _) =>
            {
                RunBackgroundTask($"جاري مسح كشف {label}...", () => _db.ClearSheet(target));
            })
            .SetNegativeButton("إلغاء", (_, _) => { })
            .Show();
    }

    private void OpenContactsPage(string filterTab = "suggested", bool replaceTop = false)
    {
        int suggestedCnt = _data.Collecting.Count(s => s.MatchType == "suggested_name");
        int matchedCnt = _data.Collecting.Count(s => s.MatchType == "exact_phone" || s.MatchType == "manual" || s.MatchType == "db_only");
        int unlinkedCnt = _data.Collecting.Count - suggestedCnt - matchedCnt;
        int unsyncedMatched = _data.Collecting.Count(s =>
            (s.MatchType == "manual" || s.MatchType == "exact_phone") &&
            !string.IsNullOrEmpty(s.LinkedContactPhone) && !s.IsSyncedToMainDb);

        string subTitle = Fmt($"اقتراحات: {FmtN(suggestedCnt)} | مطابق: {FmtN(matchedCnt)} | غير مربوط: {FmtN(unlinkedCnt)}");
        var page = CreateSubPageScaffold("ربط ومراجعة جهات الاتصال", subTitle, out var bodyHost, out var footer);

        var searchEt = UiKit.Input(this, _theme, "🔍 ابحث بالاسم أو الرقم داخل جهات الاتصال...");
        bodyHost.AddView(searchEt);

        var chipsScroll = new HorizontalScrollView(this)
        {
            HorizontalScrollBarEnabled = false,
            LayoutDirection = Android.Views.LayoutDirection.Rtl
        };
        var clp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent);
        clp.TopMargin = UiKit.Dp(this, 6);
        clp.BottomMargin = UiKit.Dp(this, 6);
        chipsScroll.LayoutParameters = clp;
        var chipsRow = UiKit.HBox(this);

        var c1 = UiKit.Chip(this, _theme, Fmt($"اقتراحات ({FmtN(suggestedCnt)})"), filterTab == "suggested", _theme.Warning);
        c1.Click += (_, _) => OpenContactsPage("suggested", replaceTop: true);
        chipsRow.AddView(c1);

        var c2 = UiKit.Chip(this, _theme, Fmt($"مطابق ({FmtN(matchedCnt)})"), filterTab == "matched", _theme.Success);
        c2.Click += (_, _) => OpenContactsPage("matched", replaceTop: true);
        chipsRow.AddView(c2);

        var cLocalOnly = UiKit.Chip(this, _theme, Fmt($"محلي فقط ({FmtN(unsyncedMatched)})"), filterTab == "local_only", _theme.Primary);
        cLocalOnly.Click += (_, _) => OpenContactsPage("local_only", replaceTop: true);
        chipsRow.AddView(cLocalOnly);

        var c3 = UiKit.Chip(this, _theme, Fmt($"غير مربوط ({FmtN(unlinkedCnt)})"), filterTab == "unlinked", _theme.Danger);
        c3.Click += (_, _) => OpenContactsPage("unlinked", replaceTop: true);
        chipsRow.AddView(c3);

        chipsScroll.AddView(chipsRow);
        bodyHost.AddView(chipsScroll);

        if (unsyncedMatched > 0)
        {
            var syncBanner = UiKit.StyledBtn(this,
                Fmt($"📤 حفظ جميع الأرقام المحلية ({FmtN(unsyncedMatched)}) في قاعدة المسؤول (fatoraty.db)"),
                _theme.Success, Color.White, 10, 12f);
            var sblp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent);
            sblp.BottomMargin = UiKit.Dp(this, 6);
            syncBanner.LayoutParameters = sblp;
            syncBanner.Click += (_, _) =>
            {
                UiKit.DialogBuilder(this, _theme)
                    .SetTitle("حفظ جماعي في قاعدة المسؤول")
                    .SetMessage("هل تريد حفظ جميع الأرقام المعتمدة في قاعدة المسؤول (fatoraty.db) لتُرسل معه عند التصدير؟")
                    .SetPositiveButton("نعم، احفظ للقاعدة", (_, _) =>
                    {
                        RunBackgroundTask("جاري حفظ الأرقام في قاعدة المسؤول...",
                            () => _db.SyncAllLinkedPhonesToMainDb(),
                            () => OpenContactsPage(filterTab, replaceTop: true));
                    })
                    .SetNegativeButton("إلغاء", (_, _) => { })
                    .Show();
            };
            bodyHost.AddView(syncBanner);
        }

        var scroll = new ScrollView(this)
        {
            LayoutDirection = Android.Views.LayoutDirection.Rtl,
            LayoutParameters = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, 0, 1f)
        };
        var listBox = UiKit.VBox(this);
        scroll.AddView(listBox);
        bodyHost.AddView(scroll);

        void RenderItems()
        {
            listBox.RemoveAllViews();
            string q = (searchEt.Text ?? "").Trim();

            IEnumerable<CollectingRow> src = filterTab switch
            {
                "suggested" => _data.Collecting.Where(s => s.MatchType == "suggested_name").OrderByDescending(s => s.MatchScore).ThenBy(s => s.CustomOrder),
                "matched" => _data.Collecting.Where(s => s.MatchType == "exact_phone" || s.MatchType == "manual" || s.MatchType == "db_only").OrderBy(s => s.CustomOrder),
                "local_only" => _data.Collecting.Where(s => (s.MatchType == "manual" || s.MatchType == "exact_phone") && !string.IsNullOrEmpty(s.LinkedContactPhone) && !s.IsSyncedToMainDb).OrderBy(s => s.CustomOrder),
                _ => _data.Collecting.Where(s => s.MatchType == "unlinked" || string.IsNullOrEmpty(s.MatchType)).OrderBy(s => s.CustomOrder)
            };

            if (!string.IsNullOrEmpty(q))
            {
                src = src
                    .Select(s => (s, sc: Math.Max(
                        ArabicUtils.SearchMatchScore(s.IdStr, s.NormName, q),
                        (s.EffectivePhone.Contains(ArabicUtils.ToAsciiDigits(q), StringComparison.OrdinalIgnoreCase) ||
                         s.LinkedContactName.Contains(q, StringComparison.OrdinalIgnoreCase)) ? 500 : -1)))
                    .Where(x => x.sc >= 0)
                    .OrderByDescending(x => x.sc)
                    .Select(x => x.s);
            }

            var items = src.Take(120).ToList();
            if (items.Count == 0)
            {
                listBox.AddView(UiKit.Label(this, "لا توجد عناصر مطابقة في هذا القسم.", _theme.Muted, 13f, false, GravityFlags.Center));
                return;
            }

            foreach (var sub in items)
            {
                var captured = sub;
                var card = UiKit.Card(this, _theme, 10, 7);

                var top = UiKit.HBox(this);
                top.SetGravity(GravityFlags.CenterVertical);
                var nameTv = UiKit.Label(this, Fmt($"{captured.Name} ({FmtN(captured.Id)})"), _theme.Text, 13f, true);
                nameTv.LayoutParameters = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f);
                top.AddView(nameTv);

                if (filterTab == "suggested")
                {
                    int sc = Math.Clamp(captured.MatchScore > 0 ? captured.MatchScore : 65, 0, 100);
                    top.AddView(UiKit.Badge(this, Fmt($"\u200Fتشابه \u200E{FmtN(sc)}%"), Color.Argb(40, 245, 158, 11), _theme.Warning, _theme.Warning));
                }
                else if (filterTab == "matched" || filterTab == "local_only")
                {
                    bool inMain = captured.IsSyncedToMainDb;
                    top.AddView(UiKit.Badge(this,
                        inMain ? "في قاعدة المسؤول" : "محلي فقط",
                        inMain ? Color.Argb(40, 16, 185, 129) : Color.Argb(40, 79, 70, 229),
                        inMain ? _theme.Success : _theme.Primary,
                        inMain ? _theme.Success : _theme.Primary));
                }
                else
                {
                    top.AddView(UiKit.Badge(this, "غير مربوط", Color.Argb(40, 239, 68, 68), _theme.Danger, _theme.Danger));
                }
                card.AddView(top);

                if (filterTab == "suggested")
                {
                    card.AddView(UiKit.Label(this,
                        Fmt($"المقترح من الهاتف: {captured.LinkedContactName}\n📞 \u200E{captured.LinkedContactPhone}"),
                        _theme.Muted, 12f));

                    var btns = UiKit.HBox(this);
                    var blp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent);
                    blp.TopMargin = UiKit.Dp(this, 6);
                    btns.LayoutParameters = blp;

                    var btnLocal = UiKit.StyledBtn(this, "✅ محلي", _theme.Primary, Color.White, 8, 11.5f);
                    btnLocal.LayoutParameters = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f);
                    btnLocal.Click += (_, _) => RunBackgroundTask("جاري الاعتماد...",
                        () => _db.AcceptSingleContactSuggestion(captured.Id, saveToMainDb: false),
                        () => OpenContactsPage(filterTab, replaceTop: true));
                    btns.AddView(btnLocal);

                    var btnMain = UiKit.StyledBtn(this, "💾 + للمسؤول", _theme.Success, Color.White, 8, 11.5f);
                    var bmlp = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1.2f);
                    bmlp.RightMargin = UiKit.Dp(this, 5);
                    btnMain.LayoutParameters = bmlp;
                    btnMain.Click += (_, _) => RunBackgroundTask("جاري الحفظ في قاعدة المسؤول...",
                        () => _db.AcceptSingleContactSuggestion(captured.Id, saveToMainDb: true),
                        () => OpenContactsPage(filterTab, replaceTop: true));
                    btns.AddView(btnMain);

                    var btnRej = UiKit.StyledBtn(this, "✕ رفض", _theme.Danger, Color.White, 8, 11.5f);
                    var brlp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.WrapContent, ViewGroup.LayoutParams.WrapContent);
                    brlp.RightMargin = UiKit.Dp(this, 5);
                    btnRej.LayoutParameters = brlp;
                    btnRej.Click += (_, _) => RunBackgroundTask("جاري الرفض...",
                        () => _db.UnlinkSubscriberPhone(captured.Id, alsoClearMainDb: false),
                        () => OpenContactsPage(filterTab, replaceTop: true));
                    btns.AddView(btnRej);

                    card.AddView(btns);
                }
                else if (filterTab == "matched" || filterTab == "local_only")
                {
                    string cInfo = string.IsNullOrEmpty(captured.LinkedContactName) ? "من قاعدة البيانات" : captured.LinkedContactName;
                    card.AddView(UiKit.Label(this, Fmt($"📞 \u200E{captured.EffectivePhone}\u200F  ({cInfo})"), _theme.Success, 12.5f, true));

                    var btns = UiKit.HBox(this);
                    var blp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent);
                    blp.TopMargin = UiKit.Dp(this, 6);
                    btns.LayoutParameters = blp;

                    var btnEdit = UiKit.StyledBtn(this, "✏️ تعديل", _theme.CardAlt, _theme.Text, 8, 11.5f);
                    btnEdit.LayoutParameters = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f);
                    btnEdit.Click += (_, _) => OpenEditContactPhoneDialog(captured, () => OpenContactsPage(filterTab, replaceTop: true));
                    btns.AddView(btnEdit);

                    if (!captured.IsSyncedToMainDb)
                    {
                        var btnSaveMain = UiKit.StyledBtn(this, "📤 حفظ للمسؤول", _theme.Success, Color.White, 8, 11.5f);
                        var sml = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1.25f);
                        sml.RightMargin = UiKit.Dp(this, 5);
                        btnSaveMain.LayoutParameters = sml;
                        btnSaveMain.Click += (_, _) => RunBackgroundTask("جاري الحفظ في قاعدة المسؤول...",
                            () => _db.UpdateSubscriberPhone(new UpdatePhoneRequest
                            {
                                Id = captured.Id,
                                Phone = captured.EffectivePhone,
                                ContactName = captured.LinkedContactName,
                                MatchType = "manual",
                                SaveToMainDb = true
                            }),
                            () => OpenContactsPage(filterTab, replaceTop: true));
                        btns.AddView(btnSaveMain);
                    }

                    var btnUnlink = UiKit.StyledBtn(this, "فك", _theme.Danger, Color.White, 8, 11.5f);
                    var ulp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.WrapContent, ViewGroup.LayoutParams.WrapContent);
                    ulp.RightMargin = UiKit.Dp(this, 5);
                    btnUnlink.LayoutParameters = ulp;
                    btnUnlink.Click += (_, _) =>
                    {
                        UiKit.DialogBuilder(this, _theme)
                            .SetTitle("فك ربط الهاتف")
                            .SetMessage($"هل تريد فك ربط رقم {captured.Name}؟")
                            .SetPositiveButton("فك محلياً فقط", (_, _) => RunBackgroundTask("جاري فك الربط...",
                                () => _db.UnlinkSubscriberPhone(captured.Id, alsoClearMainDb: false),
                                () => OpenContactsPage(filterTab, replaceTop: true)))
                            .SetNeutralButton("فك + مسح من القاعدة", (_, _) => RunBackgroundTask("جاري فك الربط...",
                                () => _db.UnlinkSubscriberPhone(captured.Id, alsoClearMainDb: true),
                                () => OpenContactsPage(filterTab, replaceTop: true)))
                            .SetNegativeButton("إلغاء", (_, _) => { })
                            .Show();
                    };
                    btns.AddView(btnUnlink);
                    card.AddView(btns);
                }
                else
                {
                    card.AddView(UiKit.Label(this, Fmt($"المنطقة: {captured.Village}"), _theme.Muted, 11.5f));
                    var btns = UiKit.HBox(this);
                    var blp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent);
                    blp.TopMargin = UiKit.Dp(this, 6);
                    btns.LayoutParameters = blp;

                    var btnPick = UiKit.StyledBtn(this, "👤 اختيار من الهاتف", _theme.Primary, Color.White, 8, 11.5f);
                    btnPick.LayoutParameters = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1.2f);
                    btnPick.Click += (_, _) =>
                    {
                        UiKit.DialogBuilder(this, _theme)
                            .SetTitle("مكان حفظ الرقم بعد الاختيار")
                            .SetMessage($"أين تريد حفظ رقم ({captured.Name}) بعد اختياره من جهات الاتصال؟")
                            .SetPositiveButton("محلي + قاعدة المسؤول", (_, _) => LaunchContactPicker(captured.Id, saveToMainDb: true, () => OpenContactsPage(filterTab, replaceTop: true)))
                            .SetNeutralButton("محلي فقط", (_, _) => LaunchContactPicker(captured.Id, saveToMainDb: false, () => OpenContactsPage(filterTab, replaceTop: true)))
                            .SetNegativeButton("إلغاء", (_, _) => { })
                            .Show();
                    };
                    btns.AddView(btnPick);

                    var btnManual = UiKit.StyledBtn(this, "⌨️ إدخال رقم", _theme.CardAlt, _theme.Text, 8, 11.5f);
                    var mlp = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f);
                    mlp.RightMargin = UiKit.Dp(this, 6);
                    btnManual.LayoutParameters = mlp;
                    btnManual.Click += (_, _) => OpenEditContactPhoneDialog(captured, () => OpenContactsPage(filterTab, replaceTop: true));
                    btns.AddView(btnManual);

                    card.AddView(btns);
                }

                listBox.AddView(card);
            }
        }

        RenderItems();
        Java.Lang.Runnable? deb = null;
        searchEt.TextChanged += (_, _) => ScheduleDebounced(ref deb, RenderItems, 160);

        var scanBtn = UiKit.StyledBtn(this, "🔄 فحص ومطابقة", _theme.Primary, Color.White, 10, 12f);
        scanBtn.LayoutParameters = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f);
        scanBtn.Click += (_, _) => _ = SyncContactsAsync(() => OpenContactsPage("suggested", replaceTop: true));
        footer.AddView(scanBtn);

        if (suggestedCnt > 0)
        {
            var approveAllBtn = UiKit.StyledBtn(this, Fmt($"✅ اعتماد الكل ({FmtN(suggestedCnt)})"), _theme.Success, Color.White, 10, 12f);
            var alp = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1.15f);
            alp.RightMargin = UiKit.Dp(this, 6);
            approveAllBtn.LayoutParameters = alp;
            approveAllBtn.Click += (_, _) =>
            {
                UiKit.DialogBuilder(this, _theme)
                    .SetTitle("اعتماد جميع الاقتراحات")
                    .SetMessage($"يوجد {FmtN(suggestedCnt)} اقتراح جاهز. أين تريد حفظ الأرقام المعتمدة؟")
                    .SetPositiveButton("محلي + قاعدة المسؤول", (_, _) => RunBackgroundTask(
                        "جاري اعتماد وحفظ الأرقام في قاعدة المسؤول...",
                        () => _db.AcceptAllContactSuggestions(saveToMainDb: true),
                        () => OpenContactsPage("matched", replaceTop: true)))
                    .SetNeutralButton("محلياً فقط", (_, _) => RunBackgroundTask(
                        "جاري اعتماد الاقتراحات محلياً...",
                        () => _db.AcceptAllContactSuggestions(saveToMainDb: false),
                        () => OpenContactsPage("matched", replaceTop: true)))
                    .SetNegativeButton("إلغاء", (_, _) => { })
                    .Show();
            };
            footer.AddView(approveAllBtn);
        }

        OpenSubPage(page, replaceTop);
    }

    private void OpenEditContactPhoneDialog(CollectingRow sub, Action onSaved)
    {
        var box = UiKit.DialogBox(this, _theme);
        box.AddView(UiKit.Label(this, Fmt($"{sub.Name} ({FmtN(sub.Id)})"), _theme.Text, 13.5f, true));

        var phoneEt = UiKit.Input(this, _theme, "رقم الهاتف (9 أرقام)...", InputTypes.ClassPhone);
        phoneEt.Text = sub.EffectivePhone;
        var plp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent);
        plp.TopMargin = UiKit.Dp(this, 8);
        phoneEt.LayoutParameters = plp;
        box.AddView(phoneEt);

        var nameEt = UiKit.Input(this, _theme, "اسم جهة الاتصال (اختياري)...");
        nameEt.Text = sub.LinkedContactName;
        var nlp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent);
        nlp.TopMargin = UiKit.Dp(this, 8);
        nameEt.LayoutParameters = nlp;
        box.AddView(nameEt);

        var saveMainCb = new CheckBox(this)
        {
            Text = "حفظ الرقم أيضاً في قاعدة المسؤول (fatoraty.db)",
            Checked = true
        };
        saveMainCb.SetTextColor(_theme.Success);
        var clp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent);
        clp.TopMargin = UiKit.Dp(this, 10);
        saveMainCb.LayoutParameters = clp;
        box.AddView(saveMainCb);

        UiKit.DialogBuilder(this, _theme)
            .SetTitle("إدخال / تعديل رقم الهاتف")
            .SetView(box)
            .SetPositiveButton("حفظ", (_, _) =>
            {
                string ph = (phoneEt.Text ?? "").Trim();
                if (!ArabicUtils.IsValidPhone(ph))
                {
                    ShowToast("يرجى إدخال رقم هاتف صحيح");
                    return;
                }
                RunBackgroundTask("جاري حفظ الرقم...", () => _db.UpdateSubscriberPhone(new UpdatePhoneRequest
                {
                    Id = sub.Id,
                    Phone = ph,
                    ContactName = nameEt.Text?.Trim() ?? "",
                    MatchType = "manual",
                    SaveToMainDb = saveMainCb.Checked
                }), onSaved);
            })
            .SetNegativeButton("إلغاء", (_, _) => { })
            .Show();
    }

    private void OpenCustomSortPage()
    {
        var ordered = _data.Collecting.OrderBy(s => s.CustomOrder).ThenBy(s => s.Id).ToList();
        if (ordered.Count == 0) { ShowToast("لا يوجد مشتركين لترتيبهم"); return; }

        int selectedSubId = ordered[0].Id;
        string villageFilter = "الكل";

        var page = CreateSubPageScaffold("الترتيب اليدوي المتطور", Fmt($"إجمالي المشتركين: {FmtN(ordered.Count)}"), out var bodyHost, out var footer);

        var modeRow = UiKit.HBox(this);
        var mrlp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent);
        mrlp.BottomMargin = UiKit.Dp(this, 6);
        modeRow.LayoutParameters = mrlp;

        var smartBtn = UiKit.StyledBtn(this, "🎯 ترتيب ذكي (الأول فالثاني...)", Color.ParseColor("#0D9488"), Color.White, 10, 12f);
        smartBtn.LayoutParameters = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1.3f);
        smartBtn.Click += (_, _) => OpenSmartSortPage(villageFilter);
        modeRow.AddView(smartBtn);

        var presetsBtn = UiKit.StyledBtn(this, "🎛️ أوضاع الترتيب", _theme.CardAlt, _theme.Text, 10, 12f);
        presetsBtn.Background = UiKit.RoundedBg(this, _theme.CardAlt, 10, _theme.Border, 1);
        var prlp = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 0.9f);
        prlp.RightMargin = UiKit.Dp(this, 6);
        presetsBtn.LayoutParameters = prlp;
        modeRow.AddView(presetsBtn);
        bodyHost.AddView(modeRow);

        var filterRow = UiKit.HBox(this);
        var searchEt = UiKit.Input(this, _theme, "🔍 بحث بالاسم أو الرقم...");
        searchEt.LayoutParameters = new LinearLayout.LayoutParams(0, UiKit.Dp(this, 44), 1.35f);
        filterRow.AddView(searchEt);

        var villages = new List<string> { "الكل" };
        villages.AddRange(_data.Villages);
        var villSp = UiKit.StyledSpinner(this, _theme, villages);
        var vlp = new LinearLayout.LayoutParams(0, UiKit.Dp(this, 44), 0.85f);
        vlp.RightMargin = UiKit.Dp(this, 6);
        villSp.LayoutParameters = vlp;
        filterRow.AddView(villSp);
        bodyHost.AddView(filterRow);

        var lv = new ListView(this)
        {
            DividerHeight = 0,
            FastScrollEnabled = _data.Settings.EnableFastScroll,
            LayoutParameters = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, 0, 1f)
        };
        var lvlp = (LinearLayout.LayoutParams)lv.LayoutParameters;
        lvlp.TopMargin = UiKit.Dp(this, 6);
        lvlp.BottomMargin = UiKit.Dp(this, 6);
        var sortAdapter = new CustomSortAdapter(this, _theme, ArabicDigits);
        lv.Adapter = sortAdapter;
        bodyHost.AddView(lv);

        List<(CollectingRow Row, int GlobalPos)> visible = new();
        void RefreshList(bool scrollToSelected = false)
        {
            var pos = CaptureScrollPos(lv);
            string q = (searchEt.Text ?? "").Trim();

            var pairs = new List<(CollectingRow Row, int GlobalPos, int Score)>();
            for (int i = 0; i < ordered.Count; i++)
            {
                var s = ordered[i];
                if (villageFilter != "الكل" && s.Village != villageFilter) continue;
                int sc = 0;
                if (!string.IsNullOrEmpty(q))
                {
                    sc = ArabicUtils.SearchMatchScore(s.IdStr, s.NormName, q);
                    if (sc < 0) continue;
                }
                pairs.Add((s, i + 1, sc));
            }

            visible = string.IsNullOrEmpty(q)
                ? pairs.Select(p => (p.Row, p.GlobalPos)).ToList()
                : pairs.OrderByDescending(p => p.Score).ThenBy(p => p.GlobalPos).Select(p => (p.Row, p.GlobalPos)).ToList();

            int visSelIdx = visible.FindIndex(v => v.Row.Id == selectedSubId);
            sortAdapter.UpdateData(visible, selectedSubId);

            if (scrollToSelected && visSelIdx >= 0)
                lv.SetSelection(Math.Max(0, visSelIdx - 2));
            else
                RestoreScrollPos(lv, pos);
        }

        List<CollectingRow> BuildFromCurrentFilterOrder()
        {
            var list = ComputeFilteredCollectingList();
            var inSet = new HashSet<int>(list.Select(x => x.Id));
            foreach (var s in _data.Collecting)
                if (!inSet.Contains(s.Id)) list.Add(s);
            return list;
        }

        presetsBtn.Click += (_, _) =>
        {
            var modes = new[]
            {
                "ترتيب حسب رقم الاشتراك (تصاعدي)",
                "ترتيب أبجدي حسب الاسم",
                "ترتيب حسب المنطقة ثم رقم الاشتراك",
                "ترتيب حسب المنطقة ثم الاسم",
                "ترتيب حسب الفرز الحالي لشاشة التحصيل",
                "عكس الترتيب الحالي"
            };
            UiKit.DialogBuilder(this, _theme)
                .SetTitle("اختر وضع الترتيب")
                .SetItems(modes, (_, e) =>
                {
                    ordered = e.Which switch
                    {
                        0 => ordered.OrderBy(s => s.Id).ToList(),
                        1 => ordered.OrderBy(s => s.Name, StringComparer.CurrentCulture).ToList(),
                        2 => ordered.OrderBy(s => s.Village, StringComparer.CurrentCulture).ThenBy(s => s.Id).ToList(),
                        3 => ordered.OrderBy(s => s.Village, StringComparer.CurrentCulture).ThenBy(s => s.Name, StringComparer.CurrentCulture).ToList(),
                        4 => BuildFromCurrentFilterOrder(),
                        5 => ordered.AsEnumerable().Reverse().ToList(),
                        _ => ordered
                    };
                    RefreshList(true);
                    ShowToast("تم تطبيق وضع الترتيب — اضغط «حفظ الترتيب» للاعتماد");
                })
                .SetNegativeButton("إلغاء", (_, _) => { })
                .Show();
        };

        lv.ItemClick += (_, e) =>
        {
            if (e.Position >= 0 && e.Position < visible.Count)
            {
                selectedSubId = visible[e.Position].Row.Id;
                RefreshList(false);
            }
        };

        villSp.ItemSelected += (_, e) =>
        {
            villageFilter = villages[Math.Clamp(e.Position, 0, villages.Count - 1)];
            RefreshList(false);
        };
        Java.Lang.Runnable? deb = null;
        searchEt.TextChanged += (_, _) => ScheduleDebounced(ref deb, () => RefreshList(false), 120);

        var moveRow = UiKit.HBox(this);
        void MoveSelected(string mode, int jumpPos = 1)
        {
            int idx = ordered.FindIndex(s => s.Id == selectedSubId);
            if (idx < 0) return;
            var item = ordered[idx];
            ordered.RemoveAt(idx);

            if (mode == "top") ordered.Insert(0, item);
            else if (mode == "bottom") ordered.Add(item);
            else if (mode == "up") ordered.Insert(Math.Max(0, idx - 1), item);
            else if (mode == "down") ordered.Insert(Math.Min(ordered.Count, idx + 1), item);
            else if (mode == "jump")
            {
                int target = Math.Clamp(jumpPos - 1, 0, ordered.Count);
                ordered.Insert(target, item);
            }
            RefreshList(true);
        }

        Button MakeMoveBtn(string label, Action act, bool addRightMargin)
        {
            var b = UiKit.StyledBtn(this, label, _theme.Primary, Color.White, 8, 11.5f);
            var lp = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f);
            if (addRightMargin) lp.RightMargin = UiKit.Dp(this, 5);
            b.LayoutParameters = lp;
            b.Click += (_, _) => act();
            return b;
        }
        moveRow.AddView(MakeMoveBtn("⏫ الأول", () => MoveSelected("top"), false));
        moveRow.AddView(MakeMoveBtn("⬆️ أعلى", () => MoveSelected("up"), true));
        moveRow.AddView(MakeMoveBtn("⬇️ أسفل", () => MoveSelected("down"), true));
        moveRow.AddView(MakeMoveBtn("⏬ الأخير", () => MoveSelected("bottom"), true));
        bodyHost.AddView(moveRow);

        var jumpRow = UiKit.HBox(this);
        var jlp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent);
        jlp.TopMargin = UiKit.Dp(this, 6);
        jumpRow.LayoutParameters = jlp;

        var jumpEt = UiKit.Input(this, _theme, "نقل المشترك المحدد إلى الترتيب رقم...", InputTypes.ClassNumber);
        jumpEt.LayoutParameters = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f);
        jumpRow.AddView(jumpEt);

        var jumpBtn = UiKit.StyledBtn(this, "نقل #", _theme.Warning, Color.White, 8, 12f);
        var jblp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.WrapContent, ViewGroup.LayoutParams.WrapContent);
        jblp.RightMargin = UiKit.Dp(this, 6);
        jumpBtn.LayoutParameters = jblp;
        jumpBtn.Click += (_, _) =>
        {
            string raw = ArabicUtils.ToAsciiDigits(jumpEt.Text ?? "").Trim();
            if (int.TryParse(raw, out int pos) && pos >= 1)
            {
                MoveSelected("jump", pos);
                jumpEt.Text = "";
                UiKit.HideKeyboard(this);
            }
            else ShowToast("أدخل رقم ترتيب صحيح");
        };
        jumpRow.AddView(jumpBtn);
        bodyHost.AddView(jumpRow);

        var saveBtn = UiKit.StyledBtn(this, "💾 حفظ الترتيب", _theme.Success, Color.White, 10, 13f);
        saveBtn.LayoutParameters = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f);
        saveBtn.Click += (_, _) =>
        {
            var items = ordered.Select((s, idx) => new OrderUpdateItem { Id = s.Id, Order = idx + 1 }).ToList();
            RunBackgroundTask("جاري حفظ الترتيب اليدوي...", () =>
            {
                _db.SaveCustomOrders(items);
                return (true, "تم حفظ الترتيب اليدوي بنجاح");
            }, () => CloseSubPage());
        };
        footer.AddView(saveBtn);

        RefreshList(true);
        OpenSubPage(page);
    }

    private void OpenSmartSortPage(string initialVillage = "الكل")
    {
        string scopeVillage = initialVillage;
        var allOrdered = _data.Collecting.OrderBy(s => s.CustomOrder).ThenBy(s => s.Id).ToList();
        var pickedOrder = new List<CollectingRow>();
        var remaining = new List<CollectingRow>();

        void ResetScope(string village)
        {
            scopeVillage = village;
            pickedOrder.Clear();
            remaining = allOrdered
                .Where(s => scopeVillage == "الكل" || s.Village == scopeVillage)
                .ToList();
        }
        ResetScope(scopeVillage);

        var page = CreateSubPageScaffold(
            "الترتيب الذكي (خطوة بخطوة)",
            "اضغط على المشترك الأول ثم الثاني وهكذا بالترتيب",
            out var bodyHost,
            out var footer);

        var promptCard = UiKit.Card(this, _theme, 10, 8);
        promptCard.Background = UiKit.RoundedBg(this,
            Color.Argb(_theme.IsDark ? 55 : 24, _theme.Primary.R, _theme.Primary.G, _theme.Primary.B),
            12, _theme.Primary, 2);
        var stepTitleTv = UiKit.Label(this, "", _theme.Text, 15.5f, true, GravityFlags.Center);
        var stepSubTv = UiKit.Label(this, "", _theme.Muted, 12f, false, GravityFlags.Center);
        promptCard.AddView(stepTitleTv);
        promptCard.AddView(stepSubTv);
        bodyHost.AddView(promptCard);

        var filterRow = UiKit.HBox(this);
        var searchEt = UiKit.Input(this, _theme, "🔍 ابحث لاختيار المشترك التالي...");
        searchEt.LayoutParameters = new LinearLayout.LayoutParams(0, UiKit.Dp(this, 44), 1.35f);
        filterRow.AddView(searchEt);

        var villages = new List<string> { "الكل" };
        villages.AddRange(_data.Villages);
        var villSp = UiKit.StyledSpinner(this, _theme, villages);
        int initVIdx = Math.Max(0, villages.IndexOf(scopeVillage));
        villSp.SetSelection(initVIdx, false);
        var vlp = new LinearLayout.LayoutParams(0, UiKit.Dp(this, 44), 0.85f);
        vlp.RightMargin = UiKit.Dp(this, 6);
        villSp.LayoutParameters = vlp;
        filterRow.AddView(villSp);
        bodyHost.AddView(filterRow);

        var lv = new ListView(this)
        {
            DividerHeight = UiKit.Dp(this, 1),
            FastScrollEnabled = _data.Settings.EnableFastScroll,
            LayoutParameters = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, 0, 1f)
        };
        var lvlp = (LinearLayout.LayoutParams)lv.LayoutParameters;
        lvlp.TopMargin = UiKit.Dp(this, 8);
        bodyHost.AddView(lv);

        List<CollectingRow> visibleRem = new();
        Button undoBtn = null!;
        Button viewPickedBtn = null!;
        Button saveSmartBtn = null!;

        void RefreshSmartUi()
        {
            int nextNum = pickedOrder.Count + 1;
            int totalScope = pickedOrder.Count + remaining.Count;
            if (remaining.Count == 0)
            {
                stepTitleTv.Text = Fmt($"✅ اكتمل الترتيب! ({FmtN(pickedOrder.Count)} مشترك)");
                stepSubTv.Text = "اضغط «حفظ الترتيب» لاعتماد الترتيب الجديد";
            }
            else
            {
                string lastTxt = pickedOrder.Count > 0 ? $" | السابق (#{FmtN(pickedOrder.Count)}): {pickedOrder[^1].Name}" : "";
                stepTitleTv.Text = Fmt($"اختر المشترك رقم {FmtN(nextNum)}");
                stepSubTv.Text = Fmt($"تم ترتيب {FmtN(pickedOrder.Count)} من {FmtN(totalScope)}{lastTxt}");
            }

            string q = (searchEt.Text ?? "").Trim();
            if (string.IsNullOrEmpty(q))
                visibleRem = remaining.ToList();
            else
                visibleRem = remaining
                    .Select(s => (s, sc: ArabicUtils.SearchMatchScore(s.IdStr, s.NormName, q)))
                    .Where(x => x.sc >= 0)
                    .OrderByDescending(x => x.sc)
                    .Select(x => x.s)
                    .ToList();

            var labels = visibleRem.Select(s => Fmt($"{FmtN(s.Id)} - {s.Name} ({s.Village})")).ToList();
            lv.Adapter = UiKit.SimpleListAdapter(this, _theme, labels);

            if (undoBtn != null) undoBtn.Enabled = pickedOrder.Count > 0;
            if (viewPickedBtn != null) viewPickedBtn.Text = Fmt($"👁️ المرتبين ({FmtN(pickedOrder.Count)})");
            if (saveSmartBtn != null) saveSmartBtn.Enabled = pickedOrder.Count > 0;
        }

        lv.ItemClick += (_, e) =>
        {
            if (e.Position >= 0 && e.Position < visibleRem.Count)
            {
                var chosen = visibleRem[e.Position];
                remaining.Remove(chosen);
                pickedOrder.Add(chosen);
                searchEt.Text = "";
                RefreshSmartUi();
            }
        };

        villSp.ItemSelected += (_, e) =>
        {
            string v = villages[Math.Clamp(e.Position, 0, villages.Count - 1)];
            if (v != scopeVillage)
            {
                ResetScope(v);
                searchEt.Text = "";
                RefreshSmartUi();
            }
        };

        Java.Lang.Runnable? deb = null;
        searchEt.TextChanged += (_, _) => ScheduleDebounced(ref deb, RefreshSmartUi, 100);

        undoBtn = UiKit.StyledBtn(this, "↩️ تراجع", _theme.CardAlt, _theme.Text, 10, 12f);
        undoBtn.LayoutParameters = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.WrapContent, ViewGroup.LayoutParams.WrapContent);
        undoBtn.Click += (_, _) =>
        {
            if (pickedOrder.Count == 0) return;
            var last = pickedOrder[^1];
            pickedOrder.RemoveAt(pickedOrder.Count - 1);
            remaining.Insert(0, last);
            RefreshSmartUi();
        };
        footer.AddView(undoBtn);

        viewPickedBtn = UiKit.StyledBtn(this, "👁️ المرتبين (0)", _theme.Primary, Color.White, 10, 11.5f);
        var vplp = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f);
        vplp.RightMargin = UiKit.Dp(this, 6);
        viewPickedBtn.LayoutParameters = vplp;
        viewPickedBtn.Click += (_, _) =>
        {
            if (pickedOrder.Count == 0) { ShowToast("لم يتم اختيار أي مشترك بعد"); return; }
            var itemsTxt = pickedOrder.Select((s, i) => Fmt($"{FmtN(i + 1)}. {s.Name} ({FmtN(s.Id)})")).ToArray();
            UiKit.DialogBuilder(this, _theme)
                .SetTitle("المشتركون المرتبون (اضغط لإرجاعه)")
                .SetItems(itemsTxt, (_, ev) =>
                {
                    if (ev.Which >= 0 && ev.Which < pickedOrder.Count)
                    {
                        var removed = pickedOrder[ev.Which];
                        pickedOrder.RemoveAt(ev.Which);
                        remaining.Insert(0, removed);
                        RefreshSmartUi();
                        ShowToast($"تم إرجاع {removed.Name} إلى القائمة");
                    }
                })
                .SetNegativeButton("إغلاق", (_, _) => { })
                .Show();
        };
        footer.AddView(viewPickedBtn);

        saveSmartBtn = UiKit.StyledBtn(this, "💾 حفظ الترتيب", _theme.Success, Color.White, 10, 12f);
        var sslp = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1.1f);
        sslp.RightMargin = UiKit.Dp(this, 6);
        saveSmartBtn.LayoutParameters = sslp;
        saveSmartBtn.Click += (_, _) =>
        {
            var finalOrdered = new List<CollectingRow>();
            if (scopeVillage == "الكل")
            {
                finalOrdered.AddRange(pickedOrder);
                finalOrdered.AddRange(remaining);
            }
            else
            {
                var villageNew = new Queue<CollectingRow>(pickedOrder.Concat(remaining));
                foreach (var s in allOrdered)
                {
                    if (s.Village == scopeVillage && villageNew.Count > 0)
                        finalOrdered.Add(villageNew.Dequeue());
                    else
                        finalOrdered.Add(s);
                }
                while (villageNew.Count > 0) finalOrdered.Add(villageNew.Dequeue());
            }

            var updates = finalOrdered.Select((s, idx) => new OrderUpdateItem { Id = s.Id, Order = idx + 1 }).ToList();
            RunBackgroundTask("جاري حفظ الترتيب الذكي...", () =>
            {
                _db.SaveCustomOrders(updates);
                return (true, $"تم حفظ الترتيب الجديد ({pickedOrder.Count} مشترك مرتب) بنجاح");
            }, () =>
            {
                CloseSubPage();
                CloseSubPage();
            });
        };
        footer.AddView(saveSmartBtn);

        RefreshSmartUi();
        OpenSubPage(page);
    }

    private void OpenBackupsPage(string filterType = "all", bool replaceTop = false)
    {
        var page = CreateSubPageScaffold("النسخ الاحتياطية والاسترجاع", "معاينة واسترجاع وحذف نسخ fatoraty.db و local_extra.db", out var bodyHost, out var footer);

        var chipsRow = UiKit.HBox(this);
        var clp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent);
        clp.BottomMargin = UiKit.Dp(this, 8);
        chipsRow.LayoutParameters = clp;

        var cAll = UiKit.Chip(this, _theme, "الكل", filterType == "all");
        cAll.Click += (_, _) => OpenBackupsPage("all", replaceTop: true);
        chipsRow.AddView(cAll);

        var cMain = UiKit.Chip(this, _theme, "قاعدة المسؤول (fatoraty.db)", filterType == "main", _theme.Primary);
        cMain.Click += (_, _) => OpenBackupsPage("main", replaceTop: true);
        chipsRow.AddView(cMain);

        var cExtra = UiKit.Chip(this, _theme, "المحلية (local_extra.db)", filterType == "extra", _theme.Success);
        cExtra.Click += (_, _) => OpenBackupsPage("extra", replaceTop: true);
        chipsRow.AddView(cExtra);
        bodyHost.AddView(chipsRow);

        var scroll = new ScrollView(this)
        {
            LayoutDirection = Android.Views.LayoutDirection.Rtl,
            LayoutParameters = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, 0, 1f)
        };
        var listBox = UiKit.VBox(this);
        listBox.AddView(UiKit.Label(this, "جاري فحص ومعاينة النسخ الاحتياطية...", _theme.Muted, 13f, false, GravityFlags.Center));
        scroll.AddView(listBox);
        bodyHost.AddView(scroll);

        var newBkBtn = UiKit.StyledBtn(this, "📁 حفظ نسخة جديدة الآن في Download/Fatoraty", _theme.Primary, Color.White, 10, 12.5f);
        newBkBtn.LayoutParameters = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f);
        newBkBtn.Click += (_, _) => RunBackgroundTask(
            "جاري حفظ النسخة الاحتياطية...",
            () => _db.CreateBackupToDownloads(this, alsoBackupLocalExtra: true),
            () => OpenBackupsPage(filterType, replaceTop: true));
        footer.AddView(newBkBtn);

        OpenSubPage(page, replaceTop);

        bool arDigits = ArabicDigits;
        _ = Task.Run(() =>
        {
            var all = new List<BackupEntry>();
            all.AddRange(BackupStorageHelper.ListDownloadsFatoratyBackups(this));
            all.AddRange(_data.Backups);

            var filtered = all.Where(b =>
                filterType == "all" ||
                (filterType == "main" && !b.IsLocalExtra) ||
                (filterType == "extra" && b.IsLocalExtra)
            ).Take(30).ToList();

            foreach (var b in filtered)
            {
                if (b.IsExternalDownload)
                {
                    var cp = BackupStorageHelper.CopyExternalBackupToTemp(this, b);
                    if (cp.Ok)
                    {
                        b.PreviewText = _db.InspectBackupFile(cp.TempPathOrError, b.IsLocalExtra, arDigits);
                        try { File.Delete(cp.TempPathOrError); } catch { }
                    }
                }
                else
                {
                    string path = System.IO.Path.Combine(_db.BackupsDir, System.IO.Path.GetFileName(b.FileName));
                    b.PreviewText = _db.InspectBackupFile(path, b.IsLocalExtra, arDigits);
                }
            }

            RunOnUiThread(() =>
            {
                listBox.RemoveAllViews();
                if (filtered.Count == 0)
                {
                    listBox.AddView(UiKit.Label(this, "لا توجد نسخ احتياطية مطابقة حالياً.", _theme.Muted, 13f, false, GravityFlags.Center));
                    return;
                }

                foreach (var bk in filtered)
                {
                    var cap = bk;
                    var card = UiKit.Card(this, _theme, 10, 7);

                    var top = UiKit.HBox(this);
                    top.SetGravity(GravityFlags.CenterVertical);
                    var fnTv = UiKit.Label(this, cap.FileName, _theme.Text, 12.5f, true);
                    fnTv.LayoutParameters = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f);
                    top.AddView(fnTv);
                    top.AddView(UiKit.Badge(this,
                        cap.IsLocalExtra ? "local_extra.db" : "fatoraty.db",
                        cap.IsLocalExtra ? Color.Argb(40, 16, 185, 129) : Color.Argb(40, 79, 70, 229),
                        cap.IsLocalExtra ? _theme.Success : _theme.Primary,
                        cap.IsLocalExtra ? _theme.Success : _theme.Primary));
                    card.AddView(top);

                    string locTxt = cap.IsExternalDownload ? "📁 Download/Fatoraty" : "🔒 داخلي";
                    long kb = Math.Max(1, cap.SizeBytes / 1024);
                    card.AddView(UiKit.Label(this, Fmt($"{locTxt}  |  📅 {cap.CreatedAt}  |  📦 {FmtN(kb)} KB"), _theme.Muted, 11.5f));
                    if (!string.IsNullOrEmpty(cap.PreviewText))
                        card.AddView(UiKit.Label(this, "👁️ " + cap.PreviewText, _theme.Success, 12f, true));

                    var btns = UiKit.HBox(this);
                    var blp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent);
                    blp.TopMargin = UiKit.Dp(this, 6);
                    btns.LayoutParameters = blp;

                    var restoreBtn = UiKit.StyledBtn(this, "♻️ استرجاع", _theme.Success, Color.White, 8, 12f);
                    restoreBtn.LayoutParameters = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f);
                    restoreBtn.Click += (_, _) =>
                    {
                        string kindLabel = cap.IsLocalExtra ? "البيانات المحلية (local_extra.db)" : "قاعدة المسؤول (fatoraty.db)";
                        UiKit.DialogBuilder(this, _theme)
                            .SetTitle("تأكيد الاسترجاع")
                            .SetMessage($"هل تريد استرجاع {kindLabel} من النسخة:\n{cap.FileName}؟")
                            .SetPositiveButton("استرجاع الآن", (_, _) =>
                            {
                                if (cap.IsLocalExtra)
                                {
                                    RunBackgroundTask("جاري استرجاع النسخة المحلية...", () =>
                                    {
                                        if (cap.IsExternalDownload)
                                        {
                                            var cp = BackupStorageHelper.CopyExternalBackupToTemp(this, cap);
                                            if (!cp.Ok) return (false, cp.TempPathOrError);
                                            try { return _db.RestoreExtraDatabaseFromFile(cp.TempPathOrError); }
                                            finally { try { File.Delete(cp.TempPathOrError); } catch { } }
                                        }
                                        string full = System.IO.Path.Combine(_db.BackupsDir, System.IO.Path.GetFileName(cap.FileName));
                                        return _db.RestoreExtraDatabaseFromFile(full);
                                    }, () => CloseSubPage());
                                }
                                else
                                {
                                    RunRestoreMainDbTask("جاري استرجاع قاعدة البيانات...", () =>
                                    {
                                        if (cap.IsExternalDownload)
                                        {
                                            var cp = BackupStorageHelper.CopyExternalBackupToTemp(this, cap);
                                            if (!cp.Ok) return new RestoreDbResult { Ok = false, Message = cp.TempPathOrError };
                                            try { return _db.RestoreMainDatabaseFromFile(cp.TempPathOrError); }
                                            finally { try { File.Delete(cp.TempPathOrError); } catch { } }
                                        }
                                        return _db.RestoreBackupByName(cap.FileName);
                                    }, () => CloseSubPage());
                                }
                            })
                            .SetNegativeButton("إلغاء", (_, _) => { })
                            .Show();
                    };
                    btns.AddView(restoreBtn);

                    var delBtn = UiKit.StyledBtn(this, "🗑️ حذف", _theme.Danger, Color.White, 8, 12f);
                    var dlp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.WrapContent, ViewGroup.LayoutParams.WrapContent);
                    dlp.RightMargin = UiKit.Dp(this, 6);
                    delBtn.LayoutParameters = dlp;
                    delBtn.Click += (_, _) =>
                    {
                        UiKit.DialogBuilder(this, _theme)
                            .SetTitle("حذف النسخة")
                            .SetMessage($"هل تريد حذف الملف:\n{cap.FileName}؟")
                            .SetPositiveButton("حذف", (_, _) => RunBackgroundTask("جاري الحذف...",
                                () => cap.IsExternalDownload
                                    ? BackupStorageHelper.DeleteExternalBackup(this, cap)
                                    : _db.DeleteInternalBackup(cap.FileName),
                                () => OpenBackupsPage(filterType, replaceTop: true)))
                            .SetNegativeButton("إلغاء", (_, _) => { })
                            .Show();
                    };
                    btns.AddView(delBtn);

                    card.AddView(btns);
                    listBox.AddView(card);
                }
            });
        });
    }

    private void OpenArchivePage(bool replaceTop = false)
    {
        var page = CreateSubPageScaffold("أرشفة الشهور السابقة", Fmt($"الدورة الحالية: {_data.CycleMonth} / {_data.CycleYear}"), out var bodyHost, out var footer);

        var scroll = new ScrollView(this)
        {
            LayoutDirection = Android.Views.LayoutDirection.Rtl,
            LayoutParameters = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, 0, 1f)
        };
        var content = UiKit.VBox(this);

        var optCard = UiKit.Card(this, _theme, 12, 10);
        optCard.AddView(UiKit.Label(this, "📦 حفظ واستيراد أرشيف الشهور", _theme.Text, 14f, true));
        optCard.AddView(UiKit.Label(this, "تحفظ الأرشفة نسخة كاملة من قيم الشهر الحالي دون تعديلها أو تصفيرها، وتُرتّب الشهور تلقائياً حسب التاريخ.", _theme.Muted, 11.5f));

        AddActionButton(optCard, "📦 حفظ الدورة الحالية في الأرشيف الآن", _theme.Primary, () =>
        {
            RunBackgroundTask("جاري أرشفة الدورة الحالية...",
                () => _db.ArchiveCurrentMonth(),
                () => OpenArchivePage(replaceTop: true));
        });

        AddActionButton(optCard, "📥 استيراد ملف شهر سابق للأرشيف فقط", _theme.Success, () => LaunchDbPicker(true));
        content.AddView(optCard);

        var sortedArchives = _data.Archives
            .OrderByDescending(a => ArabicUtils.CycleSortKey(a.Year, a.Month))
            .ToList();

        var listCard = UiKit.Card(this, _theme, 12, 10);
        listCard.AddView(UiKit.Label(this, Fmt($"🗂️ الشهور المؤرشفة ({FmtN(sortedArchives.Count)})"), _theme.Text, 14f, true));

        if (sortedArchives.Count == 0)
        {
            listCard.AddView(UiKit.Label(this, "لا توجد شهور مؤرشفة بعد.", _theme.Muted, 12.5f));
        }
        else
        {
            foreach (var arch in sortedArchives)
            {
                var cap = arch;
                var row = UiKit.HBox(this, 6);
                row.SetGravity(GravityFlags.CenterVertical);
                row.Background = UiKit.RoundedBg(this, _theme.CardAlt, 8, _theme.Border, 1);
                var rlp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent);
                rlp.TopMargin = UiKit.Dp(this, 6);
                row.LayoutParameters = rlp;

                var info = UiKit.Label(this,
                    Fmt($"{cap.Label}\nالمحصل: {FmtN(cap.TotalCollected, true)} من {FmtN(cap.TotalBill, true)} ({FmtN(cap.SubscriberCount)} مشترك)"),
                    _theme.Text, 12f);
                info.LayoutParameters = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f);
                row.AddView(info);

                var delBtn = UiKit.StyledBtn(this, "🗑️", _theme.Danger, Color.White, 8, 12f);
                delBtn.Click += (_, _) =>
                {
                    UiKit.DialogBuilder(this, _theme)
                        .SetTitle("حذف أرشيف")
                        .SetMessage($"هل تريد حذف أرشيف {cap.Label}؟")
                        .SetPositiveButton("حذف", (_, _) => RunBackgroundTask(
                            "جاري حذف الأرشيف...",
                            () => _db.DeleteArchive(cap.ArchiveId),
                            () => OpenArchivePage(replaceTop: true)))
                        .SetNegativeButton("إلغاء", (_, _) => { })
                        .Show();
                };
                row.AddView(delBtn);
                listCard.AddView(row);
            }
        }
        content.AddView(listCard);
        scroll.AddView(content);
        bodyHost.AddView(scroll);

        var closeBtn = UiKit.StyledBtn(this, "إغلاق", _theme.CardAlt, _theme.Text, 10, 12.5f);
        closeBtn.LayoutParameters = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f);
        closeBtn.Click += (_, _) => CloseSubPage();
        footer.AddView(closeBtn);

        OpenSubPage(page, replaceTop);
    }

    private void OpenTemplatesPage()
    {
        var page = CreateSubPageScaffold("قوالب رسائل واتساب / SMS", "المتغيرات: {الاسم} {رقم_المشترك} {الدورة} {قيمة_الفاتورة} {المحصل} {المتبقي}", out var bodyHost, out var footer);

        var scroll = new ScrollView(this)
        {
            LayoutDirection = Android.Views.LayoutDirection.Rtl,
            LayoutParameters = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, 0, 1f)
        };
        var content = UiKit.VBox(this);

        EditText MakeTplBox(string label, string initial)
        {
            var card = UiKit.Card(this, _theme, 10, 8);
            card.AddView(UiKit.Label(this, label, _theme.Text, 13f, true));
            var et = UiKit.Input(this, _theme, "");
            et.SetSingleLine(false);
            et.SetMinLines(3);
            et.Gravity = GravityFlags.Right | GravityFlags.Top;
            et.Text = initial;
            var lp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent);
            lp.TopMargin = UiKit.Dp(this, 6);
            et.LayoutParameters = lp;
            card.AddView(et);
            content.AddView(card);
            return et;
        }

        var tPaid = MakeTplBox("قالب المسدد كاملاً:", _data.Settings.TplPaid);
        var tPart = MakeTplBox("قالب السداد الجزئي:", _data.Settings.TplPartial);
        var tUnp = MakeTplBox("قالب غير المسدد:", _data.Settings.TplUnpaid);

        scroll.AddView(content);
        bodyHost.AddView(scroll);

        var saveBtn = UiKit.StyledBtn(this, "💾 حفظ القوالب", _theme.Success, Color.White, 10, 12.5f);
        saveBtn.LayoutParameters = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f);
        saveBtn.Click += (_, _) =>
        {
            _data.Settings.TplPaid = tPaid.Text ?? "";
            _data.Settings.TplPartial = tPart.Text ?? "";
            _data.Settings.TplUnpaid = tUnp.Text ?? "";
            _db.SaveSettings(_data.Settings);
            ShowToast("تم حفظ قوالب الرسائل");
            CloseSubPage();
        };
        footer.AddView(saveBtn);

        OpenSubPage(page);
    }
}
