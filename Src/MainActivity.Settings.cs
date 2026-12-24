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

        // Card 1: Edit Mode & Display Preferences
        var prefCard = UiKit.Card(this, _theme, 12, 10);
        prefCard.AddView(UiKit.Label(this, "⚙️ التحكم والمظهر والأرقام", _theme.Text, 14.5f, true));

        // Edit Mode Switch (Header badge reflects this state ONLY — read-only in header!)
        var editSw = MakeSwitchRow(prefCard, "تفعيل وضع الإدخال والتعديل (القراءات والتحصيل)", _data.Settings.AllowEditData);
        editSw.CheckedChange += (_, e) =>
        {
            _data.Settings.AllowEditData = e.IsChecked;
            _db.SaveSettings(_data.Settings);
            RefreshHeader();
            ShowToast(e.IsChecked ? "تم تفعيل وضع الإدخال والتعديل" : "تم إغلاق وضع الإدخال والتعديل");
        };

        // Arabic vs English Digits Switch
        var digitsSw = MakeSwitchRow(prefCard, "عرض الأرقام العربية/الهندية (١٢٣) — إيقاف = إنجليزية (0-9)", _data.Settings.ArabicDigits);
        digitsSw.CheckedChange += (_, e) =>
        {
            _data.Settings.ArabicDigits = e.IsChecked;
            _db.SaveSettings(_data.Settings);
            MarkAllDirty();
            RefreshHeader();
            ShowToast(e.IsChecked ? "تم التبديل إلى الأرقام الهندية (١٢٣)" : "تم التبديل إلى الأرقام الإنجليزية (0-9)");
        };

        // Dark Mode Switch (Lives here ONLY, NOT in top header!)
        var darkSw = MakeSwitchRow(prefCard, "الوضع الليلي", _data.Settings.DarkMode);
        darkSw.CheckedChange += (_, e) =>
        {
            _data.Settings.DarkMode = e.IsChecked;
            _db.SaveSettings(_data.Settings);
            RebuildEntireUiForThemeChange();
        };

        var projEt = UiKit.Input(this, _theme, "اسم المشروع (يظهر في تقارير PDF)...");
        projEt.Text = _data.Settings.ProjectName;
        var plp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent);
        plp.TopMargin = UiKit.Dp(this, 8);
        projEt.LayoutParameters = plp;
        prefCard.AddView(projEt);

        var saveProjBtn = UiKit.StyledBtn(this, "💾 حفظ اسم المشروع", _theme.Primary, Color.White, 8, 12f);
        var splp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent);
        splp.TopMargin = UiKit.Dp(this, 6);
        saveProjBtn.LayoutParameters = splp;
        saveProjBtn.Click += (_, _) =>
        {
            _data.Settings.ProjectName = string.IsNullOrWhiteSpace(projEt.Text) ? "مشروع المياه - فاتورتي" : projEt.Text.Trim();
            _db.SaveSettings(_data.Settings);
            ShowToast("تم حفظ اسم المشروع");
        };
        prefCard.AddView(saveProjBtn);
        root.AddView(prefCard);

        // Card 2: Database Management (fatoraty.db)
        var dbCard = UiKit.Card(this, _theme, 12, 10);
        dbCard.AddView(UiKit.Label(this, "🗄️ قاعدة بيانات المسؤول (fatoraty.db)", _theme.Text, 14.5f, true));
        dbCard.AddView(UiKit.Label(this, "ملف fatoraty.db يحافظ على الجداول القياسية فقط؛ الأرقام المرتبطة والملاحظات والمفصولون تُحفظ في local_extra.db.", _theme.Muted, 11.5f));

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
        bkCard.AddView(UiKit.Label(this, "يتم حفظ النسخ في مجلد التنزيلات داخل مجلد باسم التطبيق (Download/Fatoraty).", _theme.Muted, 11.5f));

        AddActionButton(bkCard, "📁 حفظ نسخة احتياطية في Download/Fatoraty", _theme.Primary, () =>
        {
            var res = _db.CreateBackupToDownloads(this, alsoBackupLocalExtra: true);
            ReloadDataAndRefreshCurrent(res.Message);
        });

        AddActionButton(bkCard, "♻️ استعراض واسترجاع النسخ الاحتياطية", _theme.CardAlt, OpenBackupsDialog, _theme.Text);
        root.AddView(bkCard);

        // Card 4: Local Tools (Contacts, Custom Sort, Message Templates, Archives)
        var localCard = UiKit.Card(this, _theme, 12, 10);
        localCard.AddView(UiKit.Label(this, "🧰 أدوات محلية (local_extra.db)", _theme.Text, 14.5f, true));

        AddActionButton(localCard, "📱 ربط الهواتف بجهات الاتصال (محلي فقط)", _theme.Primary, OpenContactsDialog);
        AddActionButton(localCard, "↕️ إدارة الترتيب اليدوي للمشتركين", _theme.CardAlt, OpenCustomSortDialog, _theme.Text);
        AddActionButton(localCard, "💬 تعديل قوالب رسائل واتساب / SMS", _theme.CardAlt, OpenTemplatesDialog, _theme.Text);
        AddActionButton(localCard, "🗂️ أرشيف الشهور السابقة", _theme.CardAlt, OpenArchiveDialog, _theme.Text);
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
                var res = _db.ClearSheet(target);
                ReloadDataAndRefreshCurrent(res.Message);
            })
            .SetNegativeButton("إلغاء", (_, _) => { })
            .Show();
    }

    private void OpenBackupsDialog()
    {
        var allBackups = new List<BackupEntry>();
        allBackups.AddRange(BackupStorageHelper.ListDownloadsFatoratyBackups(this));
        allBackups.AddRange(_data.Backups);

        if (allBackups.Count == 0)
        {
            ShowToast("لا توجد نسخ احتياطية محفوظة بعد");
            return;
        }

        var labels = allBackups.Select(b =>
            Fmt($"{(b.IsExternalDownload ? "📁 [Download/Fatoraty] " : "🔒 [داخلي] ")}{b.FileName}\n{b.CreatedAt} ({FmtN(Math.Max(1, b.SizeBytes / 1024))} KB)")
        ).ToArray();

        UiKit.DialogBuilder(this, _theme)
            .SetTitle("اختر نسخة للاسترجاع")
            .SetItems(labels, (_, e) =>
            {
                var chosen = allBackups[e.Which];
                UiKit.DialogBuilder(this, _theme)
                    .SetTitle("تأكيد الاسترجاع")
                    .SetMessage($"هل تريد استرجاع النسخة:\n{chosen.FileName}؟")
                    .SetPositiveButton("استرجاع الآن", (_, _) =>
                    {
                        if (chosen.IsExternalDownload)
                        {
                            var cp = BackupStorageHelper.CopyExternalBackupToTemp(this, chosen);
                            if (!cp.Ok) { ShowToast(cp.TempPathOrError); return; }
                            var res = _db.RestoreMainDatabaseFromFile(cp.TempPathOrError);
                            try { File.Delete(cp.TempPathOrError); } catch { }
                            ReloadDataAndRefreshCurrent(res.Message);
                        }
                        else
                        {
                            var res = _db.RestoreBackupByName(chosen.FileName);
                            ReloadDataAndRefreshCurrent(res.Message);
                        }
                    })
                    .SetNegativeButton("إلغاء", (_, _) => { })
                    .Show();
            })
            .SetNegativeButton("إغلاق", (_, _) => { })
            .Show();
    }

    private void OpenContactsDialog()
    {
        int matched = _data.Collecting.Count(s => s.MatchType == "exact_phone" || s.MatchType == "manual" || s.MatchType == "db_only");
        int suggested = _data.Collecting.Count(s => s.MatchType == "suggested_name");
        int unlinked = _data.Collecting.Count - matched - suggested;

        var box = UiKit.DialogBox(this, _theme);
        box.AddView(UiKit.Label(this, Fmt($"مطابق: {FmtN(matched)} | اقتراحات بالاسم: {FmtN(suggested)} | غير مربوط: {FmtN(unlinked)}"), _theme.Text, 13f, true));
        box.AddView(UiKit.Label(this, "جميع الأرقام المرتبطة تُحفظ محلياً في local_extra.db فقط ولن تُكتب في قاعدة المسؤول fatoraty.db.", _theme.Success, 11.5f));

        AddActionButton(box, "🔄 فحص ومطابقة جهات الاتصال الآن", _theme.Primary, () => _ = SyncContactsAsync());
        AddActionButton(box, Fmt($"✅ اعتماد كل الاقتراحات محلياً ({FmtN(suggested)})"), _theme.Success, () =>
        {
            var res = _db.AcceptAllContactSuggestions();
            ReloadDataAndRefreshCurrent(res.Message);
        });
        AddActionButton(box, "👤 ربط مشترك معين يدوياً بجهة اتصال", _theme.Warning, () =>
        {
            OpenSearchableSubscriberPicker(sub => LaunchContactPicker(sub.Id));
        });

        UiKit.DialogBuilder(this, _theme)
            .SetTitle("ربط جهات الاتصال (محلي فقط)")
            .SetView(box)
            .SetNegativeButton("إغلاق", (_, _) => { })
            .Show();
    }

    private void OpenCustomSortDialog()
    {
        var ordered = _data.Collecting.OrderBy(s => s.CustomOrder).ThenBy(s => s.Id).ToList();
        if (ordered.Count == 0) { ShowToast("لا يوجد مشتركين لترتيبهم"); return; }

        int selectedIdx = 0;
        var box = UiKit.DialogBox(this, _theme, 10);
        box.AddView(UiKit.Label(this, "اختر مشتركاً ثم حرّكه للأعلى أو للأسفل واضغط «حفظ الترتيب»:", _theme.Muted, 12f));

        var lv = new ListView(this)
        {
            DividerHeight = UiKit.Dp(this, 1),
            LayoutParameters = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, UiKit.Dp(this, 290))
        };

        void RefreshList()
        {
            var labels = ordered.Select((s, idx) => Fmt($"{(idx == selectedIdx ? "▶ " : "")}{FmtN(idx + 1)}. {s.Name} ({FmtN(s.Id)})")).ToList();
            lv.Adapter = UiKit.SimpleListAdapter(this, _theme, labels);
            lv.SetSelection(Math.Max(0, selectedIdx - 2));
        }

        lv.ItemClick += (_, e) => { selectedIdx = e.Position; RefreshList(); };
        RefreshList();
        box.AddView(lv);

        var moveRow = UiKit.HBox(this);
        var mlp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent);
        mlp.TopMargin = UiKit.Dp(this, 8);
        moveRow.LayoutParameters = mlp;

        var upBtn = UiKit.StyledBtn(this, "⬆️ أعلى", _theme.Primary, Color.White, 8, 12f);
        upBtn.LayoutParameters = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f);
        upBtn.Click += (_, _) =>
        {
            if (selectedIdx > 0)
            {
                (ordered[selectedIdx - 1], ordered[selectedIdx]) = (ordered[selectedIdx], ordered[selectedIdx - 1]);
                selectedIdx--;
                RefreshList();
            }
        };

        var downBtn = UiKit.StyledBtn(this, "⬇️ أسفل", _theme.Primary, Color.White, 8, 12f);
        var dlp = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f);
        dlp.RightMargin = UiKit.Dp(this, 8);
        downBtn.LayoutParameters = dlp;
        downBtn.Click += (_, _) =>
        {
            if (selectedIdx < ordered.Count - 1)
            {
                (ordered[selectedIdx + 1], ordered[selectedIdx]) = (ordered[selectedIdx], ordered[selectedIdx + 1]);
                selectedIdx++;
                RefreshList();
            }
        };

        moveRow.AddView(upBtn);
        moveRow.AddView(downBtn);
        box.AddView(moveRow);

        UiKit.DialogBuilder(this, _theme)
            .SetTitle("الترتيب اليدوي للمشتركين")
            .SetView(box)
            .SetPositiveButton("💾 حفظ الترتيب", (_, _) =>
            {
                var items = ordered.Select((s, idx) => new OrderUpdateItem { Id = s.Id, Order = idx + 1 }).ToList();
                _db.SaveCustomOrders(items);
                ReloadDataAndRefreshCurrent("تم حفظ الترتيب اليدوي محلياً");
            })
            .SetNegativeButton("إلغاء", (_, _) => { })
            .Show();
    }

    private void OpenTemplatesDialog()
    {
        var box = UiKit.DialogBox(this, _theme, 12);
        box.AddView(UiKit.Label(this, "المتغيرات: {الاسم} {رقم_المشترك} {الدورة} {قيمة_الفاتورة} {المحصل} {المتبقي}", _theme.Muted, 11f));

        box.AddView(UiKit.Label(this, "قالب المسدد كاملاً:", _theme.Text, 12f, true));
        var tPaid = UiKit.Input(this, _theme, "");
        tPaid.SetSingleLine(false);
        tPaid.Text = _data.Settings.TplPaid;
        box.AddView(tPaid);

        box.AddView(UiKit.Label(this, "قالب السداد الجزئي:", _theme.Text, 12f, true));
        var tPart = UiKit.Input(this, _theme, "");
        tPart.SetSingleLine(false);
        tPart.Text = _data.Settings.TplPartial;
        box.AddView(tPart);

        box.AddView(UiKit.Label(this, "قالب غير المسدد:", _theme.Text, 12f, true));
        var tUnp = UiKit.Input(this, _theme, "");
        tUnp.SetSingleLine(false);
        tUnp.Text = _data.Settings.TplUnpaid;
        box.AddView(tUnp);

        UiKit.DialogBuilder(this, _theme)
            .SetTitle("قوالب الرسائل")
            .SetView(box)
            .SetPositiveButton("حفظ", (_, _) =>
            {
                _data.Settings.TplPaid = tPaid.Text ?? "";
                _data.Settings.TplPartial = tPart.Text ?? "";
                _data.Settings.TplUnpaid = tUnp.Text ?? "";
                _db.SaveSettings(_data.Settings);
                ShowToast("تم حفظ قوالب الرسائل");
            })
            .SetNegativeButton("إلغاء", (_, _) => { })
            .Show();
    }

    private void OpenArchiveDialog()
    {
        var box = UiKit.DialogBox(this, _theme, 12);
        AddActionButton(box, "📦 أرشفة الدورة الحالية في local_extra.db", _theme.Primary, () =>
        {
            var res = _db.ArchiveCurrentMonth(new ArchiveActionRequest());
            ReloadDataAndRefreshCurrent(res.Message);
        });
        AddActionButton(box, "📥 استيراد ملف شهر سابق للأرشيف فقط", _theme.Success, () => LaunchDbPicker(true));

        if (_data.Archives.Count > 0)
        {
            box.AddView(UiKit.Label(this, "الشهور المؤرشفة (اضغط للحذف):", _theme.Muted, 12f, true));
            var labels = _data.Archives.Select(a => Fmt($"{a.Label} | المحصل: {FmtN(a.TotalCollected, true)} من {FmtN(a.TotalBill, true)}")).ToList();
            var lv = new ListView(this)
            {
                DividerHeight = UiKit.Dp(this, 1),
                LayoutParameters = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, UiKit.Dp(this, 200)),
                Adapter = UiKit.SimpleListAdapter(this, _theme, labels)
            };
            lv.ItemClick += (_, e) =>
            {
                var arch = _data.Archives[e.Position];
                UiKit.DialogBuilder(this, _theme)
                    .SetTitle("حذف أرشيف")
                    .SetMessage($"هل تريد حذف أرشيف {arch.Label}؟")
                    .SetPositiveButton("حذف", (_, _) =>
                    {
                        var r = _db.DeleteArchive(arch.ArchiveId);
                        ReloadDataAndRefreshCurrent(r.Message);
                    })
                    .SetNegativeButton("إلغاء", (_, _) => { })
                    .Show();
            };
            box.AddView(lv);
        }

        UiKit.DialogBuilder(this, _theme)
            .SetTitle("أرشيف الشهور السابقة")
            .SetView(box)
            .SetNegativeButton("إغلاق", (_, _) => { })
            .Show();
    }
}
