#pragma warning disable CA1422

using Android.App;
using Android.Graphics;
using Android.Text;
using Android.Views;
using Android.Views.InputMethods;
using Android.Widget;

namespace FatoratyApp;

public sealed partial class MainActivity
{
    // ==================== FULL-SCREEN PAYMENT PAGE ====================
    private void OpenPaymentPage(int listIdx, bool replaceTop = false)
    {
        var list = _colAdapter?.CurrentItems ?? ComputeFilteredCollectingList();
        if (list.Count == 0) return;
        listIdx = Math.Clamp(listIdx, 0, list.Count - 1);
        var sub = list[listIdx];
        bool hasPrev = listIdx > 0;
        bool hasNext = listIdx < list.Count - 1;
        bool isLocked = sub.Paid > 0 || sub.HasPayment;

        string title = isLocked ? "تفاصيل التحصيل (مقفل 🔒)" : "إدخال مبلغ متحصل";
        string subtitle = Fmt($"المشترك {FmtN(listIdx + 1)} من {FmtN(list.Count)}  |  {sub.Village}");

        var page = CreateSubPageScaffold(title, subtitle, out var bodyHost, out var footer);

        var scroll = new ScrollView(this)
        {
            LayoutDirection = Android.Views.LayoutDirection.Rtl,
            LayoutParameters = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, 0, 1f)
        };
        var content = UiKit.VBox(this, 2);

        // Subscriber Info Card
        var infoCard = UiKit.Card(this, _theme, 12, 10);
        infoCard.AddView(UiKit.Label(this, Fmt($"{sub.Name}  (رقم: {FmtN(sub.Id)})"), _theme.Text, 15.5f, true));
        infoCard.AddView(UiKit.Label(this, Fmt($"المنطقة: {sub.Village}  |  رقم العداد: {sub.MeterNum}  |  الحالة: {(sub.State == "1" ? "موقوف" : "نشط")}"), _theme.Muted, 12.5f));

        var kpiRow = UiKit.HBox(this);
        var klp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent);
        klp.TopMargin = UiKit.Dp(this, 8);
        kpiRow.LayoutParameters = klp;
        var kBill = MakeKpiBox(kpiRow, _theme.Text);
        kBill.Text = Fmt($"الفاتورة\n{FmtN(sub.Bill, true)}");
        var kPaid = MakeKpiBox(kpiRow, _theme.Success);
        kPaid.Text = Fmt($"المحصل\n{FmtN(sub.Paid, true)}{(isLocked ? " 🔒" : "")}");
        var kRem = MakeKpiBox(kpiRow, sub.Remaining > 0 ? _theme.Danger : _theme.Success);
        kRem.Text = Fmt($"الباقي\n{FmtN(sub.Remaining, true)}");
        infoCard.AddView(kpiRow);
        content.AddView(infoCard);

        EditText? amtInput = null;
        EditText noteInput;

        if (isLocked)
        {
            var lockCard = UiKit.Card(this, _theme, 12, 10);
            lockCard.Background = UiKit.RoundedBg(this, Color.Argb(32, 245, 158, 11), 12, _theme.Warning, 1);
            lockCard.AddView(UiKit.Label(this,
                "🔒 المبلغ المتحصل مقفل بعد إدخاله ولا يمكن تعديله من التطبيق؛ المسؤول فقط يقوم بتعديله عند استلام النسخة.",
                _theme.Warning, 12.5f, true));
            if (!string.IsNullOrEmpty(sub.Date))
                lockCard.AddView(UiKit.Label(this, Fmt($"تاريخ السداد: {sub.Date}"), _theme.Muted, 11.5f));
            content.AddView(lockCard);

            var noteCard = UiKit.Card(this, _theme, 12, 10);
            noteCard.AddView(UiKit.Label(this, "ملاحظة محلية (تُحفظ في local_extra.db فقط):", _theme.Muted, 12f, true));
            noteInput = UiKit.Input(this, _theme, "اكتب ملاحظة...");
            var nlp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent);
            nlp.TopMargin = UiKit.Dp(this, 6);
            noteInput.LayoutParameters = nlp;
            noteInput.Text = sub.Note;
            noteCard.AddView(noteInput);

            var msgBtn = UiKit.StyledBtn(this, "💬 مراسلة المشترك (واتساب / SMS / اتصال)", _theme.Primary, Color.White, 10, 12.5f);
            var mlp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent);
            mlp.TopMargin = UiKit.Dp(this, 10);
            msgBtn.LayoutParameters = mlp;
            msgBtn.Click += (_, _) => OpenSubscriberActionsDialog(sub);
            noteCard.AddView(msgBtn);
            content.AddView(noteCard);

            AddNavFooterButtons(footer, hasPrev, hasNext,
                onPrev: () => OpenPaymentPage(listIdx - 1, replaceTop: true),
                onNextSkip: () => OpenPaymentPage(listIdx + 1, replaceTop: true),
                primaryLabel: "حفظ الملاحظة",
                onPrimary: () =>
                {
                    _db.SaveLocalNoteOnly(sub.Id, noteInput.Text?.Trim() ?? "");
                    ReloadDataAndRefreshCurrent("تم حفظ الملاحظة المحلية");
                    CloseSubPage();
                },
                saveNextLabel: hasNext ? "حفظ والتالي ◀" : null,
                onSaveNext: () =>
                {
                    _db.SaveLocalNoteOnly(sub.Id, noteInput.Text?.Trim() ?? "");
                    ReloadDataAndRefreshCurrent("تم حفظ الملاحظة");
                    OpenPaymentPage(listIdx + 1, replaceTop: true);
                });
        }
        else if (!_data.Settings.AllowEditData)
        {
            var closedCard = UiKit.Card(this, _theme, 12, 10);
            closedCard.Background = UiKit.RoundedBg(this, Color.Argb(35, 239, 68, 68), 12, _theme.Danger, 1);
            closedCard.AddView(UiKit.Label(this, "🔒 وضع الإدخال والتعديل مغلق حالياً من الإعدادات. افتح تبويب الإعدادات لتفعيله.", _theme.Danger, 13f, true));
            content.AddView(closedCard);

            var msgBtn = UiKit.StyledBtn(this, "💬 مراسلة المشترك (واتساب / SMS / اتصال)", _theme.Primary, Color.White, 10, 12.5f);
            msgBtn.Click += (_, _) => OpenSubscriberActionsDialog(sub);
            content.AddView(msgBtn);

            AddSimpleNavFooter(footer, hasPrev, hasNext,
                onPrev: () => OpenPaymentPage(listIdx - 1, replaceTop: true),
                onNextSkip: () => OpenPaymentPage(listIdx + 1, replaceTop: true));
        }
        else
        {
            var entryCard = UiKit.Card(this, _theme, 12, 10);
            entryCard.AddView(UiKit.Label(this, "⚠️ تنبيه: بمجرد حفظ المبلغ سيُقفل تلقائياً ولا يمكن تعديله من التطبيق.", _theme.Warning, 11.5f, true));

            amtInput = UiKit.Input(this, _theme, "أدخل المبلغ المتحصل...", InputTypes.ClassNumber);
            amtInput.ImeOptions = hasNext ? ImeAction.Next : ImeAction.Done;
            var ilp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent);
            ilp.TopMargin = UiKit.Dp(this, 8);
            amtInput.LayoutParameters = ilp;
            entryCard.AddView(amtInput);

            var fullBtn = UiKit.StyledBtn(this, Fmt($"تعبئة المبلغ كاملاً ({FmtN(sub.Bill, true)} ريال)"), _theme.Primary, Color.White, 10, 12.5f);
            var flp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent);
            flp.TopMargin = UiKit.Dp(this, 8);
            flp.BottomMargin = UiKit.Dp(this, 10);
            fullBtn.LayoutParameters = flp;
            fullBtn.Click += (_, _) =>
            {
                amtInput.Text = sub.Bill.ToString();
                amtInput.SetSelection(amtInput.Text?.Length ?? 0);
            };
            entryCard.AddView(fullBtn);

            noteInput = UiKit.Input(this, _theme, "ملاحظة محلية (اختياري)...");
            noteInput.Text = sub.Note;
            entryCard.AddView(noteInput);

            var msgBtn = UiKit.StyledBtn(this, "💬 مراسلة المشترك (واتساب / SMS / اتصال)", _theme.CardAlt, _theme.Text, 10, 12f);
            var mlp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent);
            mlp.TopMargin = UiKit.Dp(this, 10);
            msgBtn.LayoutParameters = mlp;
            msgBtn.Click += (_, _) => OpenSubscriberActionsDialog(sub);
            entryCard.AddView(msgBtn);
            content.AddView(entryCard);

            void SavePayment(bool goNext)
            {
                string raw = ArabicUtils.ToAsciiDigits(amtInput.Text ?? "").Trim();
                if (!int.TryParse(raw, out int amt) || amt <= 0)
                {
                    ShowToast("يرجى إدخال مبلغ صحيح أكبر من صفر");
                    return;
                }
                var res = _db.RecordPayment(new PayRequest
                {
                    Id = sub.Id,
                    AmountAdded = amt,
                    Note = noteInput.Text?.Trim() ?? ""
                });
                if (!res.Ok)
                {
                    ShowToast(res.Message);
                    return;
                }
                ReloadDataAndRefreshCurrent(res.Message);
                if (goNext)
                {
                    var updatedList = _colAdapter?.CurrentItems ?? ComputeFilteredCollectingList();
                    int nextIdx = _colStatus == "unpaid" ? listIdx : listIdx + 1;
                    if (nextIdx >= 0 && nextIdx < updatedList.Count)
                        OpenPaymentPage(nextIdx, replaceTop: true);
                    else
                        CloseSubPage();
                }
                else
                {
                    CloseSubPage();
                }
            }

            amtInput.EditorAction += (_, e) =>
            {
                if (e.ActionId == ImeAction.Next || e.ActionId == ImeAction.Done || e.ActionId == ImeAction.Go)
                {
                    e.Handled = true;
                    SavePayment(hasNext);
                }
            };

            AddNavFooterButtons(footer, hasPrev, hasNext,
                onPrev: () => OpenPaymentPage(listIdx - 1, replaceTop: true),
                onNextSkip: () => OpenPaymentPage(listIdx + 1, replaceTop: true),
                primaryLabel: "تأكيد وقفل",
                onPrimary: () => SavePayment(false),
                saveNextLabel: hasNext ? "حفظ والتالي ◀" : null,
                onSaveNext: () => SavePayment(true));
        }

        scroll.AddView(content);
        bodyHost.AddView(scroll);
        OpenSubPage(page, replaceTop);

        if (amtInput != null)
            UiKit.ShowKeyboardFor(this, amtInput);
    }

    // ==================== FULL-SCREEN READING PAGE ====================
    private void OpenReadingPage(int listIdx, bool replaceTop = false)
    {
        var list = _readAdapter?.CurrentItems ?? ComputeFilteredReadingList();
        if (list.Count == 0) return;
        listIdx = Math.Clamp(listIdx, 0, list.Count - 1);
        var sub = list[listIdx];
        bool hasPrev = listIdx > 0;
        bool hasNext = listIdx < list.Count - 1;

        var baseAnalysis = ArabicUtils.AnalyzeConsumption(sub.HistoricalUsages, 0, _data.Settings.HighConsumptionLimit);
        string subtitle = Fmt($"المشترك {FmtN(listIdx + 1)} من {FmtN(list.Count)}  |  {sub.Village}");
        var page = CreateSubPageScaffold("إدخال / تعديل القراءة", subtitle, out var bodyHost, out var footer);

        var scroll = new ScrollView(this)
        {
            LayoutDirection = Android.Views.LayoutDirection.Rtl,
            LayoutParameters = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, 0, 1f)
        };
        var content = UiKit.VBox(this, 2);

        // Info & Historical Consumptions Card
        var infoCard = UiKit.Card(this, _theme, 12, 10);
        infoCard.AddView(UiKit.Label(this, Fmt($"{sub.Name}  (رقم: {FmtN(sub.Id)})"), _theme.Text, 15.5f, true));
        infoCard.AddView(UiKit.Label(this, Fmt($"المنطقة: {sub.Village}  |  القراءة السابقة: {FmtN(sub.PrevReading)}"), _theme.Muted, 13f, true));

        var histBox = UiKit.VBox(this, 9);
        histBox.Background = UiKit.RoundedBg(this, _theme.CardAlt, 10, _theme.Border, 1);
        var hlp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent);
        hlp.TopMargin = UiKit.Dp(this, 8);
        histBox.LayoutParameters = hlp;

        if (baseAnalysis.HasHistory)
        {
            string histNums = string.Join(" ، ", sub.HistoricalUsages.Take(6).Select(u => FmtN(u)));
            histBox.AddView(UiKit.Label(this, Fmt($"📈 سجل استهلاكاته السابقة: {histNums} وحدة"), _theme.Text, 12f, false));
            histBox.AddView(UiKit.Label(this,
                Fmt($"📊 المتوسط: {Fmt(baseAnalysis.AverageUsage.ToString("0.0"))} | الأعلى سابقاً: {FmtN(baseAnalysis.MaxPrevUsage)} | تنبيه تلقائي عند: ≥ {FmtN(baseAnalysis.AlertThreshold)}"),
                _theme.Success, 12f, true));
        }
        else
        {
            histBox.AddView(UiKit.Label(this,
                Fmt($"📊 لا يوجد أرشيف قراءات سابق لهذا المشترك — الحد التلقائي للتنبيه: ≥ {FmtN(baseAnalysis.AlertThreshold)} وحدة"),
                _theme.Muted, 12f, false));
        }
        infoCard.AddView(histBox);
        content.AddView(infoCard);

        EditText? curEt = null;

        if (!_data.Settings.AllowEditData)
        {
            var closedCard = UiKit.Card(this, _theme, 12, 10);
            closedCard.Background = UiKit.RoundedBg(this, Color.Argb(35, 239, 68, 68), 12, _theme.Danger, 1);
            closedCard.AddView(UiKit.Label(this, "🔒 وضع الإدخال والتعديل مغلق حالياً من الإعدادات.", _theme.Danger, 13f, true));
            content.AddView(closedCard);

            AddSimpleNavFooter(footer, hasPrev, hasNext,
                onPrev: () => OpenReadingPage(listIdx - 1, replaceTop: true),
                onNextSkip: () => OpenReadingPage(listIdx + 1, replaceTop: true));
        }
        else
        {
            var entryCard = UiKit.Card(this, _theme, 12, 10);

            curEt = UiKit.Input(this, _theme, "أدخل القراءة الحالية...", InputTypes.ClassNumber);
            curEt.ImeOptions = hasNext ? ImeAction.Next : ImeAction.Done;
            if (sub.CurrentReading.HasValue)
            {
                curEt.Text = sub.CurrentReading.Value.ToString();
                curEt.SetSelection(curEt.Text?.Length ?? 0);
            }
            entryCard.AddView(curEt);

            var previewTv = UiKit.Label(this, Fmt($"أدخل قراءة ≥ {FmtN(sub.PrevReading)} (التعديل فوق السابقة متاح)"), _theme.Muted, 12.5f, true);
            var plp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent);
            plp.TopMargin = UiKit.Dp(this, 8);
            plp.BottomMargin = UiKit.Dp(this, 10);
            previewTv.LayoutParameters = plp;
            entryCard.AddView(previewTv);

            void UpdatePreview()
            {
                string raw = ArabicUtils.ToAsciiDigits(curEt.Text ?? "").Trim();
                if (!int.TryParse(raw, out int val))
                {
                    previewTv.SetTextColor(_theme.Muted);
                    previewTv.Text = Fmt($"أدخل قراءة ≥ {FmtN(sub.PrevReading)}");
                    return;
                }
                if (val < sub.PrevReading)
                {
                    previewTv.SetTextColor(_theme.Danger);
                    previewTv.Text = Fmt($"❌ مرفوض: القراءة ({FmtN(val)}) أقل من السابقة ({FmtN(sub.PrevReading)}) ولن تُحفظ!");
                    return;
                }
                int diff = val - sub.PrevReading;
                var check = ArabicUtils.AnalyzeConsumption(sub.HistoricalUsages, diff, _data.Settings.HighConsumptionLimit);
                if (check.IsUnusual)
                {
                    previewTv.SetTextColor(_theme.Warning);
                    string refTxt = check.HasHistory
                        ? $"أعلى سابق له: {FmtN(check.MaxPrevUsage)}"
                        : $"الحد الاحتياطي: {FmtN(check.AlertThreshold)}";
                    previewTv.Text = Fmt($"⚠️ استهلاك غير معتاد: {FmtN(diff)} وحدة ({refTxt}) — سيُطلب التأكيد قبل الحفظ");
                }
                else
                {
                    previewTv.SetTextColor(_theme.Success);
                    previewTv.Text = Fmt($"✅ الاستهلاك المحسوب: {FmtN(diff)} وحدة (ضمن المعدل الطبيعي)");
                }
            }

            curEt.TextChanged += (_, _) => UpdatePreview();
            if (sub.CurrentReading.HasValue) UpdatePreview();

            var noteEt = UiKit.Input(this, _theme, "ملاحظة محلية (اختياري)...");
            noteEt.Text = sub.Note;
            entryCard.AddView(noteEt);
            content.AddView(entryCard);

            void CommitSave(int val, bool goNext)
            {
                var res = _db.SaveReading(new ReadRequest
                {
                    Id = sub.Id,
                    CurrentReading = val,
                    Note = noteEt.Text?.Trim() ?? ""
                });
                if (!res.Ok)
                {
                    ShowToast(res.Message);
                    return;
                }
                ReloadDataAndRefreshCurrent(res.Message);
                if (goNext)
                {
                    var updatedList = _readAdapter?.CurrentItems ?? ComputeFilteredReadingList();
                    int nextIdx = _readStatus == "unread" ? listIdx : listIdx + 1;
                    if (nextIdx >= 0 && nextIdx < updatedList.Count)
                        OpenReadingPage(nextIdx, replaceTop: true);
                    else
                        CloseSubPage();
                }
                else
                {
                    CloseSubPage();
                }
            }

            void AttemptSave(bool goNext)
            {
                string raw = ArabicUtils.ToAsciiDigits(curEt.Text ?? "").Trim();
                if (!int.TryParse(raw, out int val))
                {
                    ShowToast("يرجى إدخال قيمة رقمية صحيحة");
                    return;
                }
                if (val < sub.PrevReading)
                {
                    ShowToast($"مرفوض: لا يمكن حفظ قراءة ({FmtN(val)}) أقل من السابقة ({FmtN(sub.PrevReading)})");
                    return;
                }
                int diff = val - sub.PrevReading;
                var check = ArabicUtils.AnalyzeConsumption(sub.HistoricalUsages, diff, _data.Settings.HighConsumptionLimit);
                if (check.IsUnusual)
                {
                    string histLine = check.HasHistory
                        ? $"• أعلى استهلاك سابق له: {FmtN(check.MaxPrevUsage)} وحدة (المتوسط: {Fmt(check.AverageUsage.ToString("0.0"))})\n"
                        : $"• الحد الاحتياطي للتنبيه: {FmtN(check.AlertThreshold)} وحدة\n";

                    string msg = Fmt(
                        $"المشترك: {sub.Name}\n" +
                        $"• القراءة المدخلة: {FmtN(val)} (السابقة: {FmtN(sub.PrevReading)})\n" +
                        $"• الاستهلاك المحسوب: {FmtN(diff)} وحدة\n" +
                        histLine +
                        "الفارق غير مسبوق مقارنة باستهلاكاته السابقة. هل أنت متأكد من صحة القراءة؟");

                    UiKit.DialogBuilder(this, _theme)
                        .SetTitle("⚠️ تأكيد استهلاك غير معتاد")
                        .SetMessage(msg)
                        .SetPositiveButton("نعم، القراءة صحيحة واحفظ", (_, _) => CommitSave(val, goNext))
                        .SetNegativeButton("تعديل القراءة", (_, _) => { })
                        .Show();
                    return;
                }
                CommitSave(val, goNext);
            }

            curEt.EditorAction += (_, e) =>
            {
                if (e.ActionId == ImeAction.Next || e.ActionId == ImeAction.Done || e.ActionId == ImeAction.Go)
                {
                    e.Handled = true;
                    AttemptSave(hasNext);
                }
            };

            AddNavFooterButtons(footer, hasPrev, hasNext,
                onPrev: () => OpenReadingPage(listIdx - 1, replaceTop: true),
                onNextSkip: () => OpenReadingPage(listIdx + 1, replaceTop: true),
                primaryLabel: "حفظ",
                onPrimary: () => AttemptSave(false),
                saveNextLabel: hasNext ? "حفظ والتالي ◀" : null,
                onSaveNext: () => AttemptSave(true));
        }

        scroll.AddView(content);
        bodyHost.AddView(scroll);
        OpenSubPage(page, replaceTop);

        if (curEt != null)
            UiKit.ShowKeyboardFor(this, curEt);
    }

    private void AddSimpleNavFooter(LinearLayout footer, bool hasPrev, bool hasNext, Action onPrev, Action onNextSkip)
    {
        if (hasPrev)
        {
            var prevBtn = UiKit.StyledBtn(this, "▶ السابق", _theme.CardAlt, _theme.Text, 10, 12f);
            prevBtn.LayoutParameters = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f);
            prevBtn.Click += (_, _) => onPrev();
            footer.AddView(prevBtn);
        }
        if (hasNext)
        {
            var nextBtn = UiKit.StyledBtn(this, "التالي ◀", _theme.CardAlt, _theme.Text, 10, 12f);
            var nlp = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f);
            if (hasPrev) nlp.RightMargin = UiKit.Dp(this, 6);
            nextBtn.LayoutParameters = nlp;
            nextBtn.Click += (_, _) => onNextSkip();
            footer.AddView(nextBtn);
        }
    }

    private void AddNavFooterButtons(
        LinearLayout footer,
        bool hasPrev,
        bool hasNext,
        Action onPrev,
        Action onNextSkip,
        string primaryLabel,
        Action onPrimary,
        string? saveNextLabel,
        Action onSaveNext)
    {
        var prevBtn = UiKit.StyledBtn(this, "▶", _theme.CardAlt, hasPrev ? _theme.Text : _theme.Muted, 10, 13f);
        prevBtn.Enabled = hasPrev;
        prevBtn.LayoutParameters = new LinearLayout.LayoutParams(UiKit.Dp(this, 44), ViewGroup.LayoutParams.WrapContent);
        prevBtn.Click += (_, _) => onPrev();
        footer.AddView(prevBtn);

        var skipBtn = UiKit.StyledBtn(this, "تجاوز", _theme.CardAlt, hasNext ? _theme.Text : _theme.Muted, 10, 11.5f);
        skipBtn.Enabled = hasNext;
        var slp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.WrapContent, ViewGroup.LayoutParams.WrapContent);
        slp.RightMargin = UiKit.Dp(this, 5);
        skipBtn.LayoutParameters = slp;
        skipBtn.Click += (_, _) => onNextSkip();
        footer.AddView(skipBtn);

        var saveBtn = UiKit.StyledBtn(this, primaryLabel, _theme.Success, Color.White, 10, 12f);
        var svlp = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f);
        svlp.RightMargin = UiKit.Dp(this, 5);
        saveBtn.LayoutParameters = svlp;
        saveBtn.Click += (_, _) => onPrimary();
        footer.AddView(saveBtn);

        if (!string.IsNullOrEmpty(saveNextLabel))
        {
            var saveNextBtn = UiKit.StyledBtn(this, saveNextLabel, _theme.Primary, Color.White, 10, 12f);
            var snlp = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1.25f);
            snlp.RightMargin = UiKit.Dp(this, 5);
            saveNextBtn.LayoutParameters = snlp;
            saveNextBtn.Click += (_, _) => onSaveNext();
            footer.AddView(saveNextBtn);
        }
    }

    // ==================== FULL-SCREEN TODAY RECEIPTS PAGE ====================
    private void OpenTodayReceiptsPage()
    {
        var page = CreateSubPageScaffold(
            "سجل سندات تحصيل اليوم",
            Fmt($"تاريخ: {DateTime.Now:yyyy-MM-dd}  |  الإجمالي: {FmtN(_data.TodayCollectedSum, true)} ريال"),
            out var bodyHost,
            out var footer);

        var sumCard = UiKit.Card(this, _theme, 10, 8);
        sumCard.AddView(UiKit.Label(this,
            Fmt($"إجمالي المحصل اليوم: {FmtN(_data.TodayCollectedSum, true)} ريال  |  عدد السندات: {FmtN(_data.TodayReceiptCount)}"),
            _theme.Success, 13.5f, true, GravityFlags.Center));
        bodyHost.AddView(sumCard);

        if (_data.TodayReceipts.Count == 0)
        {
            bodyHost.AddView(UiKit.Label(this, "لم يتم تسجيل أي سند تحصيل اليوم حتى الآن.", _theme.Muted, 13.5f, false, GravityFlags.Center));
        }
        else
        {
            var scroll = new ScrollView(this)
            {
                LayoutDirection = Android.Views.LayoutDirection.Rtl,
                LayoutParameters = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, 0, 1f)
            };
            var listBox = UiKit.VBox(this);
            foreach (var r in _data.TodayReceipts)
            {
                var card = UiKit.Card(this, _theme, 10, 6);
                var row = UiKit.HBox(this);
                row.SetGravity(GravityFlags.CenterVertical);
                var nm = UiKit.Label(this, Fmt($"{r.Name} ({FmtN(r.SubscriberId)})"), _theme.Text, 13f, true);
                nm.LayoutParameters = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f);
                row.AddView(nm);
                row.AddView(UiKit.Label(this, Fmt($"{FmtN(r.Amount, true)} ريال"), _theme.Success, 13f, true));
                card.AddView(row);
                card.AddView(UiKit.Label(this, Fmt($"الوقت: {r.TimeText}"), _theme.Muted, 11.5f));
                listBox.AddView(card);
            }
            scroll.AddView(listBox);
            bodyHost.AddView(scroll);
        }

        var sendSupBtn = UiKit.StyledBtn(this, "📤 إرسال ملخص اليوم للمشرفين (واتساب)", _theme.Success, Color.White, 10, 12.5f);
        sendSupBtn.LayoutParameters = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f);
        sendSupBtn.Click += (_, _) => SendTodaySummaryToSupervisors();
        footer.AddView(sendSupBtn);

        OpenSubPage(page);
    }

    // ==================== FULL-SCREEN SEARCHABLE SUBSCRIBER PICKER ====================
    private void OpenSearchableSubscriberPage(string title, Action<CollectingRow> onPicked)
    {
        var page = CreateSubPageScaffold(title, "ابحث بالاسم أو رقم الاشتراك ثم اضغط على المشترك", out var bodyHost, out var footer);

        var searchEt = UiKit.Input(this, _theme, "🔍 ابحث بالاسم أو رقم الاشتراك...");
        bodyHost.AddView(searchEt);

        var lv = new ListView(this)
        {
            DividerHeight = UiKit.Dp(this, 1),
            FastScrollEnabled = true,
            LayoutParameters = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, 0, 1f)
        };
        var lvlp = (LinearLayout.LayoutParams)lv.LayoutParameters;
        lvlp.TopMargin = UiKit.Dp(this, 8);
        bodyHost.AddView(lv);

        List<CollectingRow> filtered = _data.Collecting.ToList();
        void Bind()
        {
            string q = (searchEt.Text ?? "").Trim();
            if (string.IsNullOrEmpty(q))
                filtered = _data.Collecting.ToList();
            else
                filtered = _data.Collecting
                    .Select(s => (s, sc: ArabicUtils.SearchMatchScore(s.IdStr, s.NormName, q)))
                    .Where(x => x.sc >= 0)
                    .OrderByDescending(x => x.sc)
                    .Select(x => x.s)
                    .ToList();

            var labels = filtered.Select(s => Fmt($"{FmtN(s.Id)} - {s.Name} ({s.Village})")).ToList();
            lv.Adapter = UiKit.SimpleListAdapter(this, _theme, labels);
        }

        Bind();
        Java.Lang.Runnable? deb = null;
        searchEt.TextChanged += (_, _) => ScheduleDebounced(ref deb, Bind, 120);

        lv.ItemClick += (_, e) =>
        {
            if (e.Position >= 0 && e.Position < filtered.Count)
            {
                var chosen = filtered[e.Position];
                CloseSubPage();
                onPicked(chosen);
            }
        };

        var cancelBtn = UiKit.StyledBtn(this, "إلغاء", _theme.CardAlt, _theme.Text, 10, 12.5f);
        cancelBtn.LayoutParameters = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f);
        cancelBtn.Click += (_, _) => CloseSubPage();
        footer.AddView(cancelBtn);

        OpenSubPage(page);
        UiKit.ShowKeyboardFor(this, searchEt);
    }

    // ==================== SUBSCRIBER MESSAGING DIALOG ====================
    private void OpenSubscriberActionsDialog(CollectingRow sub)
    {
        string phone = sub.EffectivePhone;
        string tpl = sub.Paid > 0 && sub.Remaining <= 0
            ? _data.Settings.TplPaid
            : (sub.Paid > 0 ? _data.Settings.TplPartial : _data.Settings.TplUnpaid);

        string msgText = tpl
            .Replace("{الاسم}", sub.Name)
            .Replace("{رقم_المشترك}", FmtN(sub.Id))
            .Replace("{الدورة}", Fmt($"{sub.Month}/{sub.Year}"))
            .Replace("{قيمة_الفاتورة}", FmtN(sub.Bill, true))
            .Replace("{المحصل}", FmtN(sub.Paid, true))
            .Replace("{المتبقي}", FmtN(sub.Remaining, true));

        var box = UiKit.DialogBox(this, _theme);
        box.AddView(UiKit.Label(this, Fmt($"{sub.Name} ({FmtN(sub.Id)})"), _theme.Text, 14f, true));
        box.AddView(UiKit.Label(this, Fmt($"الهاتف: {(string.IsNullOrEmpty(phone) ? "غير مسجل" : phone)}"), _theme.Muted, 12.5f));

        var phoneEt = UiKit.Input(this, _theme, "رقم الهاتف...", InputTypes.ClassPhone);
        phoneEt.Text = phone;
        var plp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent);
        plp.TopMargin = UiKit.Dp(this, 6);
        plp.BottomMargin = UiKit.Dp(this, 6);
        phoneEt.LayoutParameters = plp;
        box.AddView(phoneEt);

        var msgEt = new EditText(this)
        {
            Text = msgText,
            Gravity = GravityFlags.Right | GravityFlags.Top
        };
        msgEt.SetMinLines(3);
        msgEt.SetTextColor(_theme.Text);
        msgEt.Background = UiKit.RoundedBg(this, _theme.CardAlt, 8, _theme.Border, 1);
        int mp = UiKit.Dp(this, 8);
        msgEt.SetPadding(mp, mp, mp, mp);
        box.AddView(msgEt);

        UiKit.DialogBuilder(this, _theme)
            .SetTitle("تواصل مع المشترك")
            .SetView(box)
            .SetPositiveButton("واتساب", (_, _) => SendMessageExternal("whatsapp", phoneEt.Text ?? "", msgEt.Text ?? ""))
            .SetNeutralButton("رسالة SMS", (_, _) => SendMessageExternal("sms", phoneEt.Text ?? "", msgEt.Text ?? ""))
            .SetNegativeButton("اتصال", (_, _) => SendMessageExternal("call", phoneEt.Text ?? "", ""))
            .Show();
    }
}
