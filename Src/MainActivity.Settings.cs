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

        // Card 1: Edit Mode, Display & Alerts Preferences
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

        // Project Name
        var projLbl = UiKit.Label(this, "اسم المشروع (يظهر في تقارير PDF):", _theme.Muted, 11.5f);
        var plblLp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent);
        plblLp.TopMargin = UiKit.Dp(this, 10);
        projLbl.LayoutParameters = plblLp;
        prefCard.AddView(projLbl);

        var projEt = UiKit.Input(this, _theme, "اسم المشروع...");
        projEt.Text = _data.Settings.ProjectName;
        prefCard.AddView(projEt);

        // Fallback Consumption Limit
        var limLbl = UiKit.Label(this, "حد الاستهلاك الاحتياطي (عند عدم وجود سجل استهلاك سابق للمشترك):", _theme.Muted, 11.5f);
        var llblLp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent);
        llblLp.TopMargin = UiKit.Dp(this, 8);
        limLbl.LayoutParameters = llblLp;
        prefCard.AddView(limLbl);

        var limEt = UiKit.Input(this, _theme, "مثلاً 60", InputTypes.ClassNumber);
        limEt.Text = _data.Settings.HighConsumptionLimit.ToString();
        prefCard.AddView(limEt);

        // Supervisor Phones
        var supLbl = UiKit.Label(this, "رقم المشرف (لإرسال ملخص التحصيل اليومي عبر واتساب):", _theme.Muted, 11.5f);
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

        // Card 2: Database Management (fatoraty.db)
        var dbCard = UiKit.Card(this, _theme, 12, 10);
        dbCard.AddView(UiKit.Label(this, "🗄️ قاعدة بيانات المسؤول (fatoraty.db)", _theme.Text, 14.5f, true));
        dbCard.AddView(UiKit.Label(this, "يحافظ ملف fatoraty.db على الجداول القياسية؛ ويمكنك اختيار حفظ أرقام الهواتف فيه من شاشة ربط جهات الاتصال.", _theme.Muted, 11.5f));

        AddActionButton(dbCard, "📤 إرسال الشهر الحالي للمسؤول (واتساب)", _theme.Success, () =>
        {
            var res = _db.PrepareAdminExport(ArabicDigits);
            if (!res.Ok) { ShowToast(res.PathOrError); return; }
            ShareFile(res.PathOrError, "application/octet-stream", res.SummaryText, preferWhatsApp: true);
        });

        AddActionButton(dbCard, "💾 مشاركة / حفظ نسخة fatoraty.db", _theme.Primary, () =>
        {
            var res = _db.PrepareAdminExport(ArabicDigits);
            if (!res.Ok) { ShowToast(res.PathOrError); return; }
            ShareFile(res.PathOrError, "application/octet-stream", res.SummaryText, preferWhatsApp: false);
        });

        AddActionButton(dbCard, "📥 استيراد قاعدة بيانات (Restore DB)", _theme.Warning, () => LaunchDbPicker(false));
        root.AddView(dbCard);

        // Card 3: Backups in Download/Fatoraty/
        var bkCard = UiKit.Card(this, _theme, 12, 10);
        bkCard.AddView(UiKit.Label(this, "🛡️ النسخ الاحتياطية (Download/Fatoraty)", _theme.Text, 14.5f, true));
        bkCard.AddView(UiKit.Label(this, "حفظ ومعاينة واسترجاع وحذف نسخ fatoraty.db و local_extra.db.", _theme.Muted, 11.5f));

        AddActionButton(bkCard, "📁 حفظ نسخة احتياطية الآن في Download/Fatoraty", _theme.Primary, () =>
        {
            RunBackgroundTask("جاري حفظ النسخة الاحتياطية...", () => _db.CreateBackupToDownloads(this, alsoBackupLocalExtra: true));
        });

        AddActionButton(bkCard, "♻️ استعراض واسترجاع النسخ الاحتياطية (صفحة كاملة)", _theme.CardAlt, () => OpenBackupsPage("all"), _theme.Text);
        root.AddView(bkCard);

        // Card 4: Local & Management Tools (Full-Screen SubPages)
        var localCard = UiKit.Card(this, _theme, 12, 10);
        localCard.AddView(UiKit.Label(this, "🧰 أدوات الإدارة والتنظيم (صفحات كاملة)", _theme.Text, 14.5f, true));

        AddActionButton(localCard, "📱 ربط جهات الاتصال (مراجعة تفصيلية + حفظ للمسؤول)", _theme.Primary, () => OpenContactsPage("suggested"));
        AddActionButton(localCard, "↕️ الترتيب اليدوي المتطور للمشتركين", _theme.CardAlt, OpenCustomSortPage, _theme.Text);
        AddActionButton(localCard, "🗂️ أرشفة متقدمة للشهور السابقة", _theme.CardAlt, () => OpenArchivePage(), _theme.Text);
        AddActionButton(localCard, "💬 تعديل قوالب رسائل واتساب / SMS", _theme.CardAlt, OpenTemplatesPage, _theme.Text);
        root.AddView(localCard);

        // Card 5: Sheet Cleanup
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

    // ==================== FULL-SCREEN CONTACTS REVIEW PAGE (WITH ADMIN DB SAVE OPTION) ====================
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

        // Search box
        var searchEt = UiKit.Input(this, _theme, "🔍 ابحث بالاسم أو الرقم داخل جهات الاتصال...");
        bodyHost.AddView(searchEt);

        // Filter Chips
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

        var c3 = UiKit.Chip(this, _theme, Fmt($"غير مربوط ({FmtN(unlinkedCnt)})"), filterTab == "unlinked", _theme.Danger);
        c3.Click += (_, _) => OpenContactsPage("unlinked", replaceTop: true);
        chipsRow.AddView(c3);

        chipsScroll.AddView(chipsRow);
        bodyHost.AddView(chipsScroll);

        // Bulk sync banner if matched numbers exist not yet in fatoraty.db
        if (unsyncedMatched > 0)
        {
            var syncBanner = UiKit.StyledBtn(this,
                Fmt($"📤 حفظ جميع الأرقام المعتمدة ({FmtN(unsyncedMatched)}) في قاعدة المسؤول (fatoraty.db)"),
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

        // Scrollable list of cards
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
                "suggested" => _data.Collecting.Where(s => s.MatchType == "suggested_name").OrderByDescending(s => s.MatchScore),
                "matched" => _data.Collecting.Where(s => s.MatchType == "exact_phone" || s.MatchType == "manual" || s.MatchType == "db_only").OrderBy(s => s.CustomOrder),
                _ => _data.Collecting.Where(s => s.MatchType == "unlinked" || string.IsNullOrEmpty(s.MatchType)).OrderBy(s => s.CustomOrder)
            };

            if (!string.IsNullOrEmpty(q))
            {
                src = src.Where(s =>
                    ArabicUtils.SearchMatchScore(s.IdStr, s.NormName, q) >= 0 ||
                    s.EffectivePhone.Contains(ArabicUtils.ToAsciiDigits(q), StringComparison.OrdinalIgnoreCase) ||
                    s.LinkedContactName.Contains(q, StringComparison.OrdinalIgnoreCase));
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
                    int sc = captured.MatchScore > 0 ? captured.MatchScore : 60;
                    top.AddView(UiKit.Badge(this, Fmt($"تشابه {FmtN(sc)}%"), Color.Argb(40, 245, 158, 11), _theme.Warning, _theme.Warning));
                }
                else if (filterTab == "matched")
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
                        Fmt($"المقترح من الهاتف: {captured.LinkedContactName}  —  📞 {captured.LinkedContactPhone}"),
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
                else if (filterTab == "matched")
                {
                    string cInfo = string.IsNullOrEmpty(captured.LinkedContactName) ? "من قاعدة البيانات" : captured.LinkedContactName;
                    card.AddView(UiKit.Label(this, Fmt($"📞 {captured.EffectivePhone}  ({cInfo})"), _theme.Success, 12.5f, true));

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

        // Footer Bulk Buttons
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

    // ==================== FULL-SCREEN ADVANCED CUSTOM SORT PAGE ====================
    private void OpenCustomSortPage()
    {
        var ordered = _data.Collecting.OrderBy(s => s.CustomOrder).ThenBy(s => s.Id).ToList();
        if (ordered.Count == 0) { ShowToast("لا يوجد مشتركين لترتيبهم"); return; }

        int selectedSubId = ordered[0].Id;
        string villageFilter = "الكل";

        var page = CreateSubPageScaffold("الترتيب اليدوي المتطور", Fmt($"إجمالي المشتركين: {FmtN(ordered.Count)}"), out var bodyHost, out var footer);

        // Search + Village Filter Row
        var filterRow = UiKit.HBox(this);
        var searchEt = UiKit.Input(this, _theme, "🔍 بحث بالاسم أو الرقم...");
        searchEt.LayoutParameters = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1.35f);
        filterRow.AddView(searchEt);

        var villages = new List<string> { "الكل" };
        villages.AddRange(_data.Villages);
        var villSp = UiKit.StyledSpinner(this, _theme, villages);
        var vlp = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 0.85f);
        vlp.RightMargin = UiKit.Dp(this, 6);
        villSp.LayoutParameters = vlp;
        filterRow.AddView(villSp);
        bodyHost.AddView(filterRow);

        // Full-height list
        var lv = new ListView(this)
        {
            DividerHeight = UiKit.Dp(this, 1),
            FastScrollEnabled = true,
            LayoutParameters = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, 0, 1f)
        };
        var lvlp = (LinearLayout.LayoutParams)lv.LayoutParameters;
        lvlp.TopMargin = UiKit.Dp(this, 8);
        lvlp.BottomMargin = UiKit.Dp(this, 8);
        bodyHost.AddView(lv);

        List<CollectingRow> visible = new();
        void RefreshList(bool scrollToSelected = false)
        {
            string q = (searchEt.Text ?? "").Trim();
            visible = ordered.Where(s =>
                (villageFilter == "الكل" || s.Village == villageFilter) &&
                (string.IsNullOrEmpty(q) || ArabicUtils.SearchMatchScore(s.IdStr, s.NormName, q) >= 0)
            ).ToList();

            var labels = new List<string>(visible.Count);
            int visSelIdx = -1;
            for (int i = 0; i < visible.Count; i++)
            {
                var s = visible[i];
                int globalPos = ordered.IndexOf(s) + 1;
                bool isSel = s.Id == selectedSubId;
                if (isSel) visSelIdx = i;
                labels.Add(Fmt($"{(isSel ? "▶ " : "")}{FmtN(globalPos)}. {s.Name} ({FmtN(s.Id)}) — {s.Village}"));
            }
            lv.Adapter = UiKit.SimpleListAdapter(this, _theme, labels);
            if (scrollToSelected && visSelIdx >= 0)
                lv.SetSelection(Math.Max(0, visSelIdx - 2));
        }

        lv.ItemClick += (_, e) =>
        {
            if (e.Position >= 0 && e.Position < visible.Count)
            {
                selectedSubId = visible[e.Position].Id;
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

        // Quick Move Buttons Row: Top | Up | Down | Bottom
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

        // Direct Jump Row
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

        // Footer: Apply Current Sort | Save Order
        var applySortBtn = UiKit.StyledBtn(this, "📥 ترتيب حسب الفرز الحالي", _theme.CardAlt, _theme.Text, 10, 11.5f);
        applySortBtn.LayoutParameters = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f);
        applySortBtn.Click += (_, _) =>
        {
            ordered = ComputeFilteredCollectingList();
            var inSet = new HashSet<int>(ordered.Select(x => x.Id));
            foreach (var s in _data.Collecting)
                if (!inSet.Contains(s.Id)) ordered.Add(s);
            RefreshList(true);
            ShowToast("تم تطبيق ترتيب الفرز الحالي — اضغط «حفظ الترتيب» للتأكيد");
        };
        footer.AddView(applySortBtn);

        var saveBtn = UiKit.StyledBtn(this, "💾 حفظ الترتيب", _theme.Success, Color.White, 10, 12.5f);
        var svlp = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1.1f);
        svlp.RightMargin = UiKit.Dp(this, 6);
        saveBtn.LayoutParameters = svlp;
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

    // ==================== FULL-SCREEN BACKUPS MANAGER PAGE ====================
    private void OpenBackupsPage(string filterType = "all", bool replaceTop = false)
    {
        var page = CreateSubPageScaffold("النسخ الاحتياطية والاسترجاع", "معاينة واسترجاع وحذف نسخ fatoraty.db و local_extra.db", out var bodyHost, out var footer);

        // Filter Chips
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
                                RunBackgroundTask("جاري استرجاع النسخة...", () =>
                                {
                                    if (cap.IsExternalDownload)
                                    {
                                        var cp = BackupStorageHelper.CopyExternalBackupToTemp(this, cap);
                                        if (!cp.Ok) return (false, cp.TempPathOrError);
                                        try
                                        {
                                            return cap.IsLocalExtra
                                                ? _db.RestoreExtraDatabaseFromFile(cp.TempPathOrError)
                                                : _db.RestoreMainDatabaseFromFile(cp.TempPathOrError);
                                        }
                                        finally { try { File.Delete(cp.TempPathOrError); } catch { } }
                                    }
                                    else
                                    {
                                        string full = System.IO.Path.Combine(_db.BackupsDir, System.IO.Path.GetFileName(cap.FileName));
                                        return cap.IsLocalExtra
                                            ? _db.RestoreExtraDatabaseFromFile(full)
                                            : _db.RestoreBackupByName(cap.FileName);
                                    }
                                }, () => CloseSubPage());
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

    // ==================== FULL-SCREEN ADVANCED ARCHIVE PAGE ====================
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
        optCard.AddView(UiKit.Label(this, "📦 خيارات أرشفة الدورة الحالية", _theme.Text, 14f, true));

        var clrPaySw = MakeSwitchRow(optCard, "تصفير مبالغ التحصيل بعد الأرشفة", false);
        var clrReadSw = MakeSwitchRow(optCard, "ترحيل القراءات الحالية لتصبح قراءات سابقة", false);

        var nextRow = UiKit.HBox(this);
        var nrlp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent);
        nrlp.TopMargin = UiKit.Dp(this, 10);
        nextRow.LayoutParameters = nrlp;

        var nextMonthEt = UiKit.Input(this, _theme, "الشهر التالي (اختياري)");
        nextMonthEt.LayoutParameters = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f);
        nextRow.AddView(nextMonthEt);

        var nextYearEt = UiKit.Input(this, _theme, "السنة التالية", InputTypes.ClassNumber);
        var nylp = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f);
        nylp.RightMargin = UiKit.Dp(this, 6);
        nextYearEt.LayoutParameters = nylp;
        nextYearEt.Text = _data.CycleYear.ToString();
        nextRow.AddView(nextYearEt);
        optCard.AddView(nextRow);

        AddActionButton(optCard, "📦 تنفيذ أرشفة الدورة الحالية الآن", _theme.Primary, () =>
        {
            int.TryParse(ArabicUtils.ToAsciiDigits(nextYearEt.Text ?? "").Trim(), out int ny);
            var req = new ArchiveActionRequest
            {
                ClearCurrentPayments = clrPaySw.Checked,
                ClearCurrentReadings = clrReadSw.Checked,
                NextMonth = nextMonthEt.Text?.Trim() ?? "",
                NextYear = ny
            };
            RunBackgroundTask("جاري أرشفة الدورة الحالية...",
                () => _db.ArchiveCurrentMonth(req),
                () => OpenArchivePage(replaceTop: true));
        });

        AddActionButton(optCard, "📥 استيراد ملف شهر سابق للأرشيف فقط", _theme.Success, () => LaunchDbPicker(true));
        content.AddView(optCard);

        // Archived Months List
        var listCard = UiKit.Card(this, _theme, 12, 10);
        listCard.AddView(UiKit.Label(this, Fmt($"🗂️ الشهور المؤرشفة ({FmtN(_data.Archives.Count)})"), _theme.Text, 14f, true));

        if (_data.Archives.Count == 0)
        {
            listCard.AddView(UiKit.Label(this, "لا توجد شهور مؤرشفة بعد.", _theme.Muted, 12.5f));
        }
        else
        {
            foreach (var arch in _data.Archives)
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

    // ==================== FULL-SCREEN TEMPLATES PAGE ====================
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
