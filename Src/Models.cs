namespace FatoratyApp;

public sealed class CollectingRow
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string MeterNum { get; set; } = "";
    public int Year { get; set; }
    public string Month { get; set; } = "";
    public int Bill { get; set; }
    public string CollectorNo { get; set; } = "3";
    public string Phone { get; set; } = "";
    public int Paid { get; set; }
    public bool HasPayment { get; set; }
    public string Date { get; set; } = "";
    public int Remaining { get; set; }
    public string Village { get; set; } = "";
    public string State { get; set; } = "0";
    public int CustomOrder { get; set; }
    public string Note { get; set; } = "";
    public string LinkedContactName { get; set; } = "";
    public string LinkedContactPhone { get; set; } = "";
    public string MatchType { get; set; } = "unlinked"; // exact_phone | manual | db_only | suggested_name | unlinked
    public int MatchScore { get; set; } = 0; // strictly 0..100
    public int PrevReading { get; set; }
    public int? CurrentReading { get; set; }

    public string NormName { get; set; } = "";
    public string IdStr { get; set; } = "";

    public string EffectivePhone => !string.IsNullOrEmpty(LinkedContactPhone) ? LinkedContactPhone : Phone;
    public bool IsSyncedToMainDb =>
        !string.IsNullOrEmpty(EffectivePhone) &&
        ArabicUtils.NormalizePhoneLast9(Phone) == ArabicUtils.NormalizePhoneLast9(EffectivePhone) &&
        ArabicUtils.IsValidPhone(Phone);
}

public sealed class ReadingRow
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string MeterNum { get; set; } = "";
    public int Year { get; set; }
    public string Month { get; set; } = "";
    public int PrevReading { get; set; }
    public string Phone { get; set; } = "";
    public int? CurrentReading { get; set; }
    public string Village { get; set; } = "";
    public string State { get; set; } = "0";
    public int CustomOrder { get; set; }
    public string Note { get; set; } = "";

    public List<int> HistoricalUsages { get; set; } = new();

    public string NormName { get; set; } = "";
    public string IdStr { get; set; } = "";

    public int Usage => CurrentReading.HasValue ? Math.Max(0, CurrentReading.Value - PrevReading) : 0;
}

public sealed class ConsumptionAnalysis
{
    public bool HasHistory { get; set; }
    public bool IsUnusual { get; set; }
    public double AverageUsage { get; set; }
    public int MaxPrevUsage { get; set; }
    public int AlertThreshold { get; set; }
}

public sealed class TodayReceiptItem
{
    public int SubscriberId { get; set; }
    public string Name { get; set; } = "";
    public int Amount { get; set; }
    public string TimeText { get; set; } = "";
}

public sealed class SettlementEntry
{
    public int SubscriberId { get; set; }
    public string Name { get; set; } = "";
    public string Village { get; set; } = "";
    public string Kind { get; set; } = "مفصول"; // مفصول | تسوية
    public int Amount { get; set; }
    public string Note { get; set; } = "";
    public string CreatedAt { get; set; } = "";
    public int Year { get; set; }
    public string Month { get; set; } = "";
}

public sealed class ReadingConflictItem
{
    public int SubscriberId { get; set; }
    public string Name { get; set; } = "";
    public int LocalEnteredReading { get; set; }
    public int IncomingPrevReading { get; set; }
}

public sealed class RestoreDbResult
{
    public bool Ok { get; set; }
    public string Message { get; set; } = "";
    public List<ReadingConflictItem> ReadingConflicts { get; set; } = new();
}

public sealed class AppSettingsModel
{
    public bool DarkMode { get; set; } = true;
    public string ViewMode { get; set; } = "table";
    public string SortMode { get; set; } = "custom";
    public string ProjectName { get; set; } = "مشروع المياه - فاتورتي";
    public int HighConsumptionLimit { get; set; } = 60;
    public string TplPaid { get; set; } = "شكراً لكم أخي {الاسم} (رقم: {رقم_المشترك}). تم سداد فاتورة المياه لدورة {الدورة} كاملة بمبلغ {المحصل} ريال. جزاكم الله خيراً.";
    public string TplPartial { get; set; } = "الأخ {الاسم} (رقم: {رقم_المشترك})، تم استلام مبلغ {المحصل} ريال من أصل {قيمة_الفاتورة} ريال لدورة {الدورة}، والمتبقي {المتبقي} ريال.";
    public string TplUnpaid { get; set; } = "تذكير ودي للأخ {الاسم} (رقم: {رقم_المشترك})، نأمل سداد فاتورة المياه لدورة {الدورة} بمبلغ {المتبقي} ريال. شاكرين تعاونكم.";
    public string SupervisorPhones { get; set; } = "";
    public bool ArabicDigits { get; set; } = false;
    public bool AllowEditData { get; set; } = true;
    public bool EnableFastScroll { get; set; } = false;
}

public sealed class ArchiveMonthSummary
{
    public int ArchiveId { get; set; }
    public int Year { get; set; }
    public string Month { get; set; } = "";
    public string ArchivedAt { get; set; } = "";
    public int SubscriberCount { get; set; }
    public int ActiveCount { get; set; }
    public long TotalBill { get; set; }
    public long TotalCollected { get; set; }
    public string Label { get; set; } = "";
}

public sealed class BackupEntry
{
    public string FileName { get; set; } = "";
    public string Reason { get; set; } = "";
    public string CreatedAt { get; set; } = "";
    public long SizeBytes { get; set; }
    public bool IsExternalDownload { get; set; }
    public string ExternalUriOrPath { get; set; } = "";
    public bool IsLocalExtra { get; set; }
    public string PreviewText { get; set; } = "";
}

public sealed class ContactMatchResult
{
    public int TotalSubscribers { get; set; }
    public int MatchedByPhone { get; set; }
    public int SuggestedByName { get; set; }
    public int Unlinked { get; set; }
    public int TotalPhoneContacts { get; set; }
}

public sealed class BootstrapPayload
{
    public bool HasData { get; set; }
    public int CycleYear { get; set; }
    public string CycleMonth { get; set; } = "";
    public string TodayDate { get; set; } = "";
    public int ActiveCount { get; set; }
    public int StoppedCount { get; set; }
    public long ActiveBillSum { get; set; }
    public long CollectedSum { get; set; }
    public long TodayCollectedSum { get; set; }
    public int TodayReceiptCount { get; set; }
    public List<TodayReceiptItem> TodayReceipts { get; set; } = new();
    public List<string> Villages { get; set; } = new();
    public List<CollectingRow> Collecting { get; set; } = new();
    public List<ReadingRow> Readings { get; set; } = new();
    public List<SettlementEntry> Settlements { get; set; } = new();
    public AppSettingsModel Settings { get; set; } = new();
    public List<ArchiveMonthSummary> Archives { get; set; } = new();
    public List<BackupEntry> Backups { get; set; } = new();
}

public sealed class ReportRequest
{
    public string ReportType { get; set; } = "all"; // all | paid | deferred | unpaid | village | single | settlements
    public int SubscriberId { get; set; }
    public string Village { get; set; } = "الكل";
    public string SelectedCycle { get; set; } = "current"; // current | all | YYYY|MM
    public string SortMode { get; set; } = "custom"; // custom | id | name | remaining_desc | paid_desc | bill_desc | usage_desc
    public bool IncludeStopped { get; set; } = false;
}

public sealed class ReportRowItem
{
    public int SubscriberId { get; set; }
    public string Name { get; set; } = "";
    public string Village { get; set; } = "";
    public int Year { get; set; }
    public string Month { get; set; } = "";
    public int Bill { get; set; }
    public int Paid { get; set; }
    public int Remaining { get; set; }
    public int PrevReading { get; set; }
    public int? CurrentReading { get; set; }
    public int Usage => CurrentReading.HasValue ? Math.Max(0, CurrentReading.Value - PrevReading) : 0;
    public string DateIso { get; set; } = "";
    public string State { get; set; } = "0";
    public string KindLabel { get; set; } = "";
    public string Note { get; set; } = "";
    public int CustomOrder { get; set; }
    public string Source { get; set; } = "الحالي";
}

public sealed class SubscriberProfile
{
    public int SubscriberId { get; set; }
    public string Name { get; set; } = "";
    public string MeterNo { get; set; } = "";
    public string Phone { get; set; } = "";
    public string LinkedContactName { get; set; } = "";
    public string LinkedContactPhone { get; set; } = "";
    public string Village { get; set; } = "";
    public string State { get; set; } = "0";
    public string CollectorNo { get; set; } = "";
    public string LastDate { get; set; } = "";
    public int Year { get; set; }
    public string Month { get; set; } = "";
    public int Bill { get; set; }
    public int Collected { get; set; }
    public int Remaining { get; set; }
    public int PrevReading { get; set; }
    public int? CurrentReading { get; set; }
    public string Note { get; set; } = "";
}

public sealed class ReportResult
{
    public string ReportType { get; set; } = "all";
    public string Title { get; set; } = "";
    public string PeriodText { get; set; } = "";
    public string SelectedVillage { get; set; } = "الكل";
    public string SelectedCycle { get; set; } = "current";
    public string FixedHeaderSubtitle { get; set; } = "";
    public long TotalBill { get; set; }
    public long TotalCollected { get; set; }
    public long TotalRemaining { get; set; }
    public long TotalUsage { get; set; }
    public int RowCount { get; set; }
    public long ActiveBillTotal { get; set; }
    public long SettlementTotal { get; set; }
    public long NetBillAfterDeduction { get; set; }
    public double CollectionRateAfterDeduction { get; set; }
    public SubscriberProfile? Subscriber { get; set; }
    public List<ReportRowItem> Rows { get; set; } = new();
}

public sealed class PayRequest
{
    public int Id { get; set; }
    public int AmountAdded { get; set; }
    public string Note { get; set; } = "";
}

public sealed class ReadRequest
{
    public int Id { get; set; }
    public int? CurrentReading { get; set; }
    public string Note { get; set; } = "";
}

public sealed class OrderUpdateItem
{
    public int Id { get; set; }
    public int Order { get; set; }
}

public sealed class UpdatePhoneRequest
{
    public int Id { get; set; }
    public string Phone { get; set; } = "";
    public string ContactName { get; set; } = "";
    public string MatchType { get; set; } = "manual";
    public bool SaveToMainDb { get; set; } = false;
}
