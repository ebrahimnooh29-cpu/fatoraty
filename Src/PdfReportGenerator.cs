using Android.Graphics;
using Android.Graphics.Pdf;

namespace FatoratyApp;

public static class PdfReportGenerator
{
    public static string GenerateReportPdf(string shareDir, string projectName, ReportResult report, bool arabicDigits)
    {
        Directory.CreateDirectory(shareDir);

        string typePart = report.ReportType switch
        {
            "paid" => "المتحصل",
            "deferred" => "المؤجل",
            "unpaid" => "غير_المسددين",
            "village" => "منطقة",
            "single" => report.Subscriber != null ? $"فردي_{report.Subscriber.SubscriberId}" : "فردي",
            "settlements" => "المفصولين_والتسوية",
            _ => "شامل"
        };

        string villPart = (!string.IsNullOrEmpty(report.SelectedVillage) && report.SelectedVillage != "الكل")
            ? "_" + ArabicUtils.SanitizeFileSegment(report.SelectedVillage)
            : "";

        string cyclePart;
        if (report.SelectedCycle == "all")
            cyclePart = "_جميع_الشهور";
        else if (!string.IsNullOrEmpty(report.SelectedCycle) && report.SelectedCycle.Contains('|'))
        {
            var cp = report.SelectedCycle.Split('|');
            cyclePart = $"_{ArabicUtils.SanitizeFileSegment(cp[1])}-{ArabicUtils.SanitizeFileSegment(cp[0])}";
        }
        else
        {
            string pClean = ArabicUtils.SanitizeFileSegment(report.PeriodText.Replace("الدورة الحالية:", "").Replace("دورة", ""));
            cyclePart = string.IsNullOrEmpty(pClean) ? "" : "_" + pClean;
        }

        string fileName = $"فاتورتي_{typePart}{villPart}{cyclePart}_{DateTime.Now:HHmm}.pdf";
        string outputPath = System.IO.Path.Combine(shareDir, fileName);

        const int pageW = 595;
        const int pageH = 842;
        const int margin = 28;

        string D(string s) => ArabicUtils.FormatDisplay(s, arabicDigits);
        string N(long v, bool sep = false) => ArabicUtils.FormatNum(v, arabicDigits, sep);

        using var doc = new PdfDocument();

        using var headerBgPaint = new Paint { Color = Color.Rgb(30, 58, 138), AntiAlias = true };
        headerBgPaint.SetStyle(Paint.Style.Fill);

        using var titlePaint = new Paint { Color = Color.White, TextSize = 15.5f, AntiAlias = true, TextAlign = Paint.Align.Right };
        titlePaint.SetTypeface(Typeface.Create(Typeface.Default ?? Typeface.SansSerif, TypefaceStyle.Bold));

        using var subTitlePaint = new Paint { Color = Color.Rgb(219, 234, 254), TextSize = 10f, AntiAlias = true, TextAlign = Paint.Align.Right };

        using var cardBgPaint = new Paint { Color = Color.Rgb(241, 245, 249), AntiAlias = true };
        cardBgPaint.SetStyle(Paint.Style.Fill);

        using var tableHeadBg = new Paint { Color = Color.Rgb(59, 85, 198), AntiAlias = true };
        tableHeadBg.SetStyle(Paint.Style.Fill);

        using var totalRowBg = new Paint { Color = Color.Rgb(220, 252, 231), AntiAlias = true };
        totalRowBg.SetStyle(Paint.Style.Fill);

        using var altRowBg = new Paint { Color = Color.Rgb(248, 250, 252), AntiAlias = true };
        altRowBg.SetStyle(Paint.Style.Fill);

        using var linePaint = new Paint { Color = Color.Rgb(203, 213, 225), StrokeWidth = 0.8f, AntiAlias = true };
        linePaint.SetStyle(Paint.Style.Stroke);

        using var headText = new Paint { Color = Color.White, TextSize = 9.5f, AntiAlias = true, TextAlign = Paint.Align.Center };
        headText.SetTypeface(Typeface.Create(Typeface.Default ?? Typeface.SansSerif, TypefaceStyle.Bold));

        using var cellRight = new Paint { Color = Color.Rgb(15, 23, 42), TextSize = 9f, AntiAlias = true, TextAlign = Paint.Align.Right };
        using var cellCenter = new Paint { Color = Color.Rgb(15, 23, 42), TextSize = 9f, AntiAlias = true, TextAlign = Paint.Align.Center };
        using var cellGreen = new Paint { Color = Color.Rgb(5, 150, 105), TextSize = 9f, AntiAlias = true, TextAlign = Paint.Align.Center };
        cellGreen.SetTypeface(Typeface.Create(Typeface.Default ?? Typeface.SansSerif, TypefaceStyle.Bold));
        using var cellRed = new Paint { Color = Color.Rgb(220, 38, 38), TextSize = 9f, AntiAlias = true, TextAlign = Paint.Align.Center };
        using var boldDark = new Paint { Color = Color.Rgb(15, 23, 42), TextSize = 10.5f, AntiAlias = true, TextAlign = Paint.Align.Right };
        boldDark.SetTypeface(Typeface.Create(Typeface.Default ?? Typeface.SansSerif, TypefaceStyle.Bold));
        using var boldCenter = new Paint { Color = Color.Rgb(15, 23, 42), TextSize = 9.5f, AntiAlias = true, TextAlign = Paint.Align.Center };
        boldCenter.SetTypeface(Typeface.Create(Typeface.Default ?? Typeface.SansSerif, TypefaceStyle.Bold));
        using var footerPaint = new Paint { Color = Color.Rgb(100, 116, 139), TextSize = 8.5f, AntiAlias = true, TextAlign = Paint.Align.Center };

        bool isSingle = report.ReportType == "single";
        bool isSettlement = report.ReportType == "settlements";
        bool hideVillageCol = report.ReportType == "village" || (!string.IsNullOrEmpty(report.FixedHeaderSubtitle) && report.FixedHeaderSubtitle.StartsWith("المنطقة:"));

        int[] colX;
        string[] headers;
        if (isSingle)
        {
            colX = new[] { pageW - margin, 485, 415, 345, 275, 195, 115, margin };
            headers = new[] { "الدورة", "السابقة", "الحالية", "الاستهلاك", "المبلغ", "المحصل", "الباقي" };
        }
        else if (isSettlement)
        {
            colX = new[] { pageW - margin, 515, 355, 275, 205, 130, margin };
            headers = new[] { "الرقم", "اسم المشترك", "المنطقة", "النوع", "المبلغ", "ملاحظة" };
        }
        else if (hideVillageCol)
        {
            colX = new[] { pageW - margin, 515, 300, 235, 165, 95, margin };
            headers = new[] { "الرقم", "اسم المشترك", "الاستهلاك", "المبلغ", "المحصل", "الباقي" };
        }
        else
        {
            colX = new[] { pageW - margin, 518, 348, 278, 222, 158, 94, margin };
            headers = new[] { "الرقم", "اسم المشترك", "المنطقة", "الاستهلاك", "المبلغ", "المحصل", "الباقي" };
        }

        int pageNum = 1;
        int rowIdx = 0;
        bool drewTotalRow = false;
        var rows = report.Rows;

        do
        {
            var pageInfo = new PdfDocument.PageInfo.Builder(pageW, pageH, pageNum).Create();
            var page = doc.StartPage(pageInfo);
            if (page == null) break;
            var canvas = page.Canvas;
            if (canvas == null) { doc.FinishPage(page); break; }
            canvas.DrawColor(Color.White);

            int y = margin;

            if (pageNum == 1)
            {
                canvas.DrawRoundRect(new RectF(margin, y, pageW - margin, y + 66), 8, 8, headerBgPaint);
                canvas.DrawText(D(projectName), pageW - margin - 12, y + 24, titlePaint);
                canvas.DrawText(D($"{report.Title}  |  {report.PeriodText}"), pageW - margin - 12, y + 44, subTitlePaint);
                canvas.DrawText(D($"تاريخ الطباعة: {DateTime.Now:yyyy-MM-dd HH:mm}"), pageW - margin - 12, y + 58, subTitlePaint);
                y += 74;

                if (isSingle && report.Subscriber != null)
                {
                    var s = report.Subscriber;
                    canvas.DrawRoundRect(new RectF(margin, y, pageW - margin, y + 66), 6, 6, cardBgPaint);
                    canvas.DrawText(D($"المشترك: {s.Name}  (رقم: {N(s.SubscriberId)})  |  الحالة: {(s.State == "1" ? "موقوف" : "نشط")}"), pageW - margin - 10, y + 18, boldDark);
                    string phoneDisp = !string.IsNullOrEmpty(s.LinkedContactPhone) ? s.LinkedContactPhone : (string.IsNullOrEmpty(s.Phone) ? "—" : s.Phone);
                    canvas.DrawText(D($"المنطقة: {s.Village}  |  رقم العداد: {s.MeterNo}  |  الهاتف: {phoneDisp}"), pageW - margin - 10, y + 36, cellRight);
                    string curR = s.CurrentReading.HasValue ? N(s.CurrentReading.Value) : "لم تُقرأ";
                    canvas.DrawText(D($"آخر قراءة: السابقة {N(s.PrevReading)} | الحالية {curR} | الاستهلاك {N(s.CurrentReading.HasValue ? Math.Max(0, s.CurrentReading.Value - s.PrevReading) : 0)}"), pageW - margin - 10, y + 54, cellRight);
                    y += 74;
                }
                else if (isSettlement)
                {
                    canvas.DrawRoundRect(new RectF(margin, y, pageW - margin, y + 52), 6, 6, cardBgPaint);
                    canvas.DrawText(D($"إجمالي فواتير النشطين: {N(report.ActiveBillTotal, true)} ريال"), pageW - margin - 10, y + 20, boldDark);
                    canvas.DrawText(D($"مجموع المفصولين والتسوية: {N(report.SettlementTotal, true)} ريال"), pageW - margin - 10, y + 40, boldDark);
                    canvas.DrawText(D($"الصافي بعد الخصم: {N(report.NetBillAfterDeduction, true)} ريال"), 275, y + 20, boldDark);
                    canvas.DrawText(D($"نسبة التحصيل بعد الخصم: {ArabicUtils.FormatPercent(report.CollectionRateAfterDeduction, arabicDigits)}"), 275, y + 40, boldDark);
                    y += 60;
                }
                else
                {
                    int cardH = string.IsNullOrEmpty(report.FixedHeaderSubtitle) ? 44 : 60;
                    canvas.DrawRoundRect(new RectF(margin, y, pageW - margin, y + cardH), 6, 6, cardBgPaint);
                    int cy = y + 18;
                    if (!string.IsNullOrEmpty(report.FixedHeaderSubtitle))
                    {
                        canvas.DrawText(D(report.FixedHeaderSubtitle), pageW - margin - 10, cy, boldDark);
                        cy += 18;
                    }
                    canvas.DrawText(D($"المبلغ: {N(report.TotalBill, true)}  |  المحصل: {N(report.TotalCollected, true)}"), pageW - margin - 10, cy, boldDark);
                    canvas.DrawText(D($"الباقي: {N(report.TotalRemaining, true)}  |  الاستهلاك: {N(report.TotalUsage, true)}  |  العدد: {N(report.RowCount)}"), pageW - margin - 10, cy + 18, cellRight);
                    y += cardH + 8;
                }
            }

            canvas.DrawRect(margin, y, pageW - margin, y + 24, tableHeadBg);
            for (int c = 0; c < headers.Length; c++)
            {
                float cx = (colX[c] + colX[c + 1]) / 2f;
                canvas.DrawText(headers[c], cx, y + 16, headText);
            }
            y += 24;

            int rowH = 21;
            int bottomLimit = pageH - margin - 26;

            while (rowIdx < rows.Count && y + rowH <= bottomLimit)
            {
                var r = rows[rowIdx];
                if (rowIdx % 2 == 1)
                    canvas.DrawRect(margin, y, pageW - margin, y + rowH, altRowBg);

                if (isSingle)
                {
                    string cycTxt = $"{r.Month}/{r.Year}" + (string.IsNullOrEmpty(r.KindLabel) ? "" : $" ({r.KindLabel})");
                    canvas.DrawText(D(cycTxt), (colX[0] + colX[1]) / 2f, y + 14, cellCenter);
                    canvas.DrawText(N(r.PrevReading), (colX[1] + colX[2]) / 2f, y + 14, cellCenter);
                    canvas.DrawText(r.CurrentReading.HasValue ? N(r.CurrentReading.Value) : "—", (colX[2] + colX[3]) / 2f, y + 14, cellCenter);
                    canvas.DrawText(N(r.Usage), (colX[3] + colX[4]) / 2f, y + 14, cellCenter);
                    canvas.DrawText(N(r.Bill, true), (colX[4] + colX[5]) / 2f, y + 14, cellCenter);
                    canvas.DrawText(N(r.Paid, true), (colX[5] + colX[6]) / 2f, y + 14, cellGreen);
                    canvas.DrawText(N(r.Remaining, true), (colX[6] + colX[7]) / 2f, y + 14, r.Remaining > 0 ? cellRed : cellCenter);
                }
                else if (isSettlement)
                {
                    canvas.DrawText(N(r.SubscriberId), (colX[0] + colX[1]) / 2f, y + 14, cellCenter);
                    string nm = r.Name.Length > 26 ? r.Name.Substring(0, 25) + "…" : r.Name;
                    canvas.DrawText(nm, colX[1] - 4, y + 14, cellRight);
                    canvas.DrawText(r.Village, (colX[2] + colX[3]) / 2f, y + 14, cellCenter);
                    canvas.DrawText(r.KindLabel, (colX[3] + colX[4]) / 2f, y + 14, r.KindLabel == "مفصول" ? cellRed : cellGreen);
                    canvas.DrawText(N(r.Bill, true), (colX[4] + colX[5]) / 2f, y + 14, cellCenter);
                    string nt = r.Note.Length > 14 ? r.Note.Substring(0, 13) + "…" : (string.IsNullOrEmpty(r.Note) ? "—" : r.Note);
                    canvas.DrawText(D(nt), (colX[5] + colX[6]) / 2f, y + 14, cellCenter);
                }
                else if (hideVillageCol)
                {
                    canvas.DrawText(N(r.SubscriberId), (colX[0] + colX[1]) / 2f, y + 14, cellCenter);
                    string nm = r.Name.Length > 34 ? r.Name.Substring(0, 33) + "…" : r.Name;
                    canvas.DrawText(nm, colX[1] - 4, y + 14, cellRight);
                    canvas.DrawText(N(r.Usage), (colX[2] + colX[3]) / 2f, y + 14, cellCenter);
                    canvas.DrawText(N(r.Bill, true), (colX[3] + colX[4]) / 2f, y + 14, cellCenter);
                    canvas.DrawText(N(r.Paid, true), (colX[4] + colX[5]) / 2f, y + 14, cellGreen);
                    canvas.DrawText(N(r.Remaining, true), (colX[5] + colX[6]) / 2f, y + 14, r.Remaining > 0 ? cellRed : cellCenter);
                }
                else
                {
                    canvas.DrawText(N(r.SubscriberId), (colX[0] + colX[1]) / 2f, y + 14, cellCenter);
                    string nm = r.Name.Length > 26 ? r.Name.Substring(0, 25) + "…" : r.Name;
                    canvas.DrawText(nm, colX[1] - 4, y + 14, cellRight);
                    canvas.DrawText(r.Village, (colX[2] + colX[3]) / 2f, y + 14, cellCenter);
                    canvas.DrawText(N(r.Usage), (colX[3] + colX[4]) / 2f, y + 14, cellCenter);
                    canvas.DrawText(N(r.Bill, true), (colX[4] + colX[5]) / 2f, y + 14, cellCenter);
                    canvas.DrawText(N(r.Paid, true), (colX[5] + colX[6]) / 2f, y + 14, cellGreen);
                    canvas.DrawText(N(r.Remaining, true), (colX[6] + colX[7]) / 2f, y + 14, r.Remaining > 0 ? cellRed : cellCenter);
                }

                canvas.DrawLine(margin, y + rowH, pageW - margin, y + rowH, linePaint);
                y += rowH;
                rowIdx++;
            }

            if (rows.Count == 0 && pageNum == 1)
            {
                canvas.DrawText("لا توجد سجلات مطابقة لمعايير التقرير", pageW / 2f, y + 24, cellCenter);
                y += 32;
            }

            if (rowIdx >= rows.Count && !drewTotalRow && y + 26 <= bottomLimit)
            {
                int th = 25;
                canvas.DrawRect(margin, y, pageW - margin, y + th, totalRowBg);
                canvas.DrawLine(margin, y, pageW - margin, y, linePaint);
                canvas.DrawLine(margin, y + th, pageW - margin, y + th, linePaint);

                if (isSingle)
                {
                    canvas.DrawText(D($"الإجمالي ({N(rows.Count)})"), (colX[0] + colX[3]) / 2f, y + 16, boldCenter);
                    canvas.DrawText(N(report.TotalUsage, true), (colX[3] + colX[4]) / 2f, y + 16, boldCenter);
                    canvas.DrawText(N(report.TotalBill, true), (colX[4] + colX[5]) / 2f, y + 16, boldCenter);
                    canvas.DrawText(N(report.TotalCollected, true), (colX[5] + colX[6]) / 2f, y + 16, cellGreen);
                    canvas.DrawText(N(report.TotalRemaining, true), (colX[6] + colX[7]) / 2f, y + 16, boldCenter);
                }
                else if (isSettlement)
                {
                    canvas.DrawText(D($"الإجمالي ({N(rows.Count)} مشترك)"), (colX[0] + colX[4]) / 2f, y + 16, boldCenter);
                    canvas.DrawText(N(report.TotalBill, true), (colX[4] + colX[5]) / 2f, y + 16, boldCenter);
                    canvas.DrawText(D($"استهلاك: {N(report.TotalUsage)}"), (colX[5] + colX[6]) / 2f, y + 16, boldCenter);
                }
                else if (hideVillageCol)
                {
                    canvas.DrawText(D($"الإجمالي الكلي ({N(rows.Count)} مشترك)"), (colX[0] + colX[2]) / 2f, y + 16, boldCenter);
                    canvas.DrawText(N(report.TotalUsage, true), (colX[2] + colX[3]) / 2f, y + 16, boldCenter);
                    canvas.DrawText(N(report.TotalBill, true), (colX[3] + colX[4]) / 2f, y + 16, boldCenter);
                    canvas.DrawText(N(report.TotalCollected, true), (colX[4] + colX[5]) / 2f, y + 16, cellGreen);
                    canvas.DrawText(N(report.TotalRemaining, true), (colX[5] + colX[6]) / 2f, y + 16, boldCenter);
                }
                else
                {
                    canvas.DrawText(D($"الإجمالي الكلي ({N(rows.Count)} مشترك)"), (colX[0] + colX[3]) / 2f, y + 16, boldCenter);
                    canvas.DrawText(N(report.TotalUsage, true), (colX[3] + colX[4]) / 2f, y + 16, boldCenter);
                    canvas.DrawText(N(report.TotalBill, true), (colX[4] + colX[5]) / 2f, y + 16, boldCenter);
                    canvas.DrawText(N(report.TotalCollected, true), (colX[5] + colX[6]) / 2f, y + 16, cellGreen);
                    canvas.DrawText(N(report.TotalRemaining, true), (colX[6] + colX[7]) / 2f, y + 16, boldCenter);
                }
                drewTotalRow = true;
            }

            canvas.DrawText(D($"صفحة {N(pageNum)}  —  تطبيق فاتورتي لمشروع المياه"), pageW / 2f, pageH - 14, footerPaint);
            doc.FinishPage(page);
            pageNum++;
        }
        while (rowIdx < rows.Count || !drewTotalRow);

        using var fs = new FileStream(outputPath, FileMode.Create, FileAccess.Write);
        doc.WriteTo(fs);
        return outputPath;
    }
}
