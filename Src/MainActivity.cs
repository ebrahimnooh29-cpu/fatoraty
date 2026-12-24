#pragma warning disable CA1422

using Android;
using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.Graphics;
using Android.OS;
using Android.Provider;
using Android.Runtime;
using Android.Text;
using Android.Util;
using Android.Views;
using Android.Widget;

namespace FatoratyApp;

[Activity(
    Label = "فاتورتي",
    MainLauncher = true,
    Exported = true,
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.KeyboardHidden | ConfigChanges.UiMode,
    WindowSoftInputMode = SoftInput.AdjustResize)]
public sealed partial class MainActivity : Activity
{
    private const int ReqPickDb = 1001;
    private const int ReqPickContact = 1002;
    private const int ReqPickArchiveDb = 1003;
    private const int ReqContactsPerm = 2001;

    private DatabaseManager _db = null!;
    private BootstrapPayload _data = new();
    private AppTheme _theme = new(true);

    // Tab management with dirty flags for instant switching
    private int _currentTab = 0;
    private readonly bool[] _dirtyTabs = { true, true, true, true, true };
    private readonly View[] _tabViews = new View[5];
    private readonly LinearLayout[] _navBtns = new LinearLayout[5];
    private readonly TextView[] _navLabels = new TextView[5];

    // Header elements (Edit status indicator is READ-ONLY, NO dark mode button here)
    private TextView _hdrTitle = null!;
    private TextView _hdrSubtitle = null!;
    private TextView _editStatusBadge = null!;

    // Collecting Tab state & views
    private string _colVillage = "الكل";
    private string _colStatus = "active";
    private string _colSort = "custom";
    private EditText _colSearch = null!;
    private LinearLayout _colExtraFilterBox = null!;
    private Spinner _colSortSpinner = null!;
    private Spinner _colAmtFieldSpinner = null!;
    private Spinner _colAmtOpSpinner = null!;
    private EditText _colAmtVal = null!;
    private LinearLayout _colVillagesRow = null!;
    private LinearLayout _colStatusRow = null!;
    private TextView _colSummaryTv = null!;
    private ListView _colListView = null!;
    private CollectingAdapter? _colAdapter;

    // Readings Tab state & views
    private string _readVillage = "الكل";
    private string _readStatus = "active";
    private string _readSort = "custom";
    private EditText _readSearch = null!;
    private Spinner _readSortSpinner = null!;
    private LinearLayout _readVillagesRow = null!;
    private LinearLayout _readStatusRow = null!;
    private TextView _readSummaryTv = null!;
    private ListView _readListView = null!;
    private ReadingAdapter? _readAdapter;

    // Reports Tab state & views
    private Spinner _repTypeSpinner = null!;
    private Spinner _repCycleSpinner = null!;
    private Spinner _repVillageSpinner = null!;
    private Spinner _repSortSpinner = null!;
    private Button _repPickSubBtn = null!;
    private int _repSelectedSubId = 0;
    private string _repSelectedSubLabel = "اختر مشتركاً...";
    private List<string> _repCycleValues = new();
    private TextView _repHeaderCardTv = null!;
    private LinearLayout _repTableHeadRow = null!;
    private ListView _repListView = null!;
    private ReportRowAdapter _repAdapter = null!;
    private TextView _repFooterTotalTv = null!;
    private ReportResult? _lastReport;

    // Settlements Tab views
    private TextView _setKpiActiveTv = null!;
    private TextView _setKpiDeductTv = null!;
    private TextView _setKpiNetTv = null!;
    private TextView _setKpiRateTv = null!;
    private ListView _setListView = null!;
    private SettlementAdapter _setAdapter = null!;

    // Settings Tab container
    private ScrollView _settingsScroll = null!;

    // Async helpers
    private int _pendingContactSubId = 0;
    private TaskCompletionSource<bool>? _contactsPermTcs;
    private long _lastBackMs = 0;

    private bool ArabicDigits => _data.Settings.ArabicDigits;
    private string Fmt(string s) => ArabicUtils.FormatDisplay(s, ArabicDigits);
    private string FmtN(long n, bool sep = false) => ArabicUtils.FormatNum(n, ArabicDigits, sep);

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        _db = new DatabaseManager(this);
        _data = _db.GetBootstrapData();
        _theme = new AppTheme(_data.Settings.DarkMode);
        _colSort = _data.Settings.SortMode;
        _readSort = _data.Settings.SortMode;

        BuildRootUi();
        RefreshHeader();
        MarkAllDirty();
        SwitchTab(0);
    }

    private void RebuildEntireUiForThemeChange()
    {
        int prevTab = _currentTab;
        _theme = new AppTheme(_data.Settings.DarkMode);
        BuildRootUi();
        RefreshHeader();
        MarkAllDirty();
        SwitchTab(prevTab);
    }

    private void ReloadDataAndRefreshCurrent(string? toastMsg = null)
    {
        _data = _db.GetBootstrapData();
        RefreshHeader();
        MarkAllDirty();
        RefreshTabIfDirty(_currentTab);
        if (!string.IsNullOrEmpty(toastMsg))
            ShowToast(toastMsg);
    }

    private void MarkAllDirty()
    {
        for (int i = 0; i < _dirtyTabs.Length; i++)
            _dirtyTabs[i] = true;
    }

    private void ShowToast(string msg)
    {
        RunOnUiThread(() =>
        {
            Toast.MakeText(this, Fmt(msg), ToastLength.Short)?.Show();
        });
    }

    public override void OnBackPressed()
    {
        if (_currentTab != 0)
        {
            SwitchTab(0);
            return;
        }
        long now = Java.Lang.JavaSystem.CurrentTimeMillis();
        if (now - _lastBackMs < 1800)
        {
            Finish();
        }
        else
        {
            _lastBackMs = now;
            ShowToast("اضغط رجوع مرة أخرى للخروج");
        }
    }

    private void BuildRootUi()
    {
        var root = UiKit.VBox(this);
        root.SetBackgroundColor(_theme.Bg);
        root.LayoutParameters = new ViewGroup.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.MatchParent);

        // 1. Top Header Bar (Title + Cycle + READ-ONLY Edit Status Badge; NO dark mode toggle)
        var header = UiKit.HBox(this);
        header.Background = UiKit.GradientBg(this, _theme.Primary, _theme.PrimaryDark);
        int hp = UiKit.Dp(this, 12), vp = UiKit.Dp(this, 10);
        header.SetPadding(hp, vp, hp, vp);
        header.SetGravity(GravityFlags.CenterVertical);

        var titleCol = UiKit.VBox(this);
        titleCol.LayoutParameters = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f);
        _hdrTitle = UiKit.Label(this, "فاتورتي", Color.White, 16.5f, true);
        _hdrSubtitle = UiKit.Label(this, "", Color.ParseColor("#DBEAFE"), 11.5f, false);
        titleCol.AddView(_hdrTitle);
        titleCol.AddView(_hdrSubtitle);
        header.AddView(titleCol);

        // Read-only Edit Mode status indicator (does NOT toggle edit mode!)
        _editStatusBadge = UiKit.Label(this, "", Color.White, 11.5f, true, GravityFlags.Center);
        int bph = UiKit.Dp(this, 10), bpv = UiKit.Dp(this, 6);
        _editStatusBadge.SetPadding(bph, bpv, bph, bpv);
        _editStatusBadge.Click += (_, _) =>
        {
            string st = _data.Settings.AllowEditData ? "مفعل" : "مغلق";
            ShowToast($"حالة وضع التعديل: {st} (التفعيل والإغلاق من الإعدادات فقط)");
        };
        header.AddView(_editStatusBadge);

        root.AddView(header, new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent));

        // 2. Main Tab Container (5 persistent views toggled via Visibility)
        var contentFrame = new FrameLayout(this)
        {
            LayoutDirection = Android.Views.LayoutDirection.Rtl,
            LayoutParameters = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, 0, 1f)
        };

        _tabViews[0] = BuildCollectingTab();
        _tabViews[1] = BuildReadingsTab();
        _tabViews[2] = BuildReportsTab();
        _tabViews[3] = BuildSettlementsTab();
        _tabViews[4] = BuildSettingsTab();

        for (int i = 0; i < 5; i++)
        {
            _tabViews[i].Visibility = ViewStates.Gone;
            contentFrame.AddView(_tabViews[i], new FrameLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.MatchParent));
        }

        root.AddView(contentFrame);

        // 3. Bottom Navigation Bar (5 Tabs)
        var divider = new View(this) { LayoutParameters = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, UiKit.Dp(this, 1)) };
        divider.SetBackgroundColor(_theme.Border);
        root.AddView(divider);

        var navBar = UiKit.HBox(this);
        navBar.SetBackgroundColor(_theme.NavBg);
        navBar.LayoutParameters = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent);

        var tabsMeta = new (string Icon, string Label)[]
        {
            ("💰", "التحصيل"),
            ("🔢", "القراءات"),
            ("📊", "التقارير"),
            ("⚖️", "مفصول/تسوية"),
            ("⚙️", "الإعدادات")
        };

        for (int i = 0; i < tabsMeta.Length; i++)
        {
            int idx = i;
            var btn = UiKit.VBox(this);
            btn.SetGravity(GravityFlags.Center);
            int npv = UiKit.Dp(this, 7);
            btn.SetPadding(0, npv, 0, npv);
            btn.LayoutParameters = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f);

            var ico = UiKit.Label(this, tabsMeta[i].Icon, _theme.Text, 16f, false, GravityFlags.Center);
            var lbl = UiKit.Label(this, tabsMeta[i].Label, _theme.Muted, 10.5f, true, GravityFlags.Center);
            btn.AddView(ico);
            btn.AddView(lbl);
            btn.Click += (_, _) => SwitchTab(idx);

            _navBtns[i] = btn;
            _navLabels[i] = lbl;
            navBar.AddView(btn);
        }

        root.AddView(navBar);
        SetContentView(root);
    }

    private void RefreshHeader()
    {
        string tabName = _currentTab switch
        {
            0 => "التحصيل",
            1 => "القراءات",
            2 => "التقارير",
            3 => "المفصولين والتسوية",
            _ => "الإعدادات"
        };
        _hdrTitle.Text = $"فاتورتي - {tabName}";
        _hdrSubtitle.Text = Fmt($"دورة {_data.CycleMonth} - عام {_data.CycleYear} | {FmtN(_data.ActiveCount)} نشط");

        if (_data.Settings.AllowEditData)
        {
            _editStatusBadge.Text = "✏️ التعديل: مفعل";
            _editStatusBadge.SetTextColor(Color.ParseColor("#DCFCE7"));
            _editStatusBadge.Background = UiKit.RoundedBg(this, Color.ParseColor("#15803D"), 14, Color.ParseColor("#4ADE80"), 1);
        }
        else
        {
            _editStatusBadge.Text = "🔒 التعديل: مغلق";
            _editStatusBadge.SetTextColor(Color.ParseColor("#FEE2E2"));
            _editStatusBadge.Background = UiKit.RoundedBg(this, Color.ParseColor("#991B1B"), 14, Color.ParseColor("#F87171"), 1);
        }
    }

    private void SwitchTab(int tabIdx)
    {
        _currentTab = tabIdx;
        for (int i = 0; i < 5; i++)
        {
            bool active = i == tabIdx;
            _tabViews[i].Visibility = active ? ViewStates.Visible : ViewStates.Gone;
            _navLabels[i].SetTextColor(active ? _theme.Primary : _theme.Muted);
            _navBtns[i].SetBackgroundColor(active
                ? Color.Argb(35, _theme.Primary.R, _theme.Primary.G, _theme.Primary.B)
                : Color.Transparent);
        }
        RefreshHeader();
        RefreshTabIfDirty(tabIdx);
    }

    private void RefreshTabIfDirty(int tabIdx)
    {
        if (!_dirtyTabs[tabIdx]) return;
        _dirtyTabs[tabIdx] = false;
        switch (tabIdx)
        {
            case 0:
                RebuildCollectingChips();
                RenderCollectingList();
                break;
            case 1:
                RebuildReadingChips();
                RenderReadingList();
                break;
            case 2:
                PopulateReportSelectors();
                break;
            case 3:
                RenderSettlementsTab();
                break;
            case 4:
                PopulateSettingsContent();
                break;
        }
    }

    // ==================== TAB 1: COLLECTING ====================
    private View BuildCollectingTab()
    {
        var root = UiKit.VBox(this, 8);

        var topRow = UiKit.HBox(this);
        topRow.SetGravity(GravityFlags.CenterVertical);

        _colSearch = UiKit.Input(this, _theme, "🔍 بحث بالاسم أو رقم الاشتراك...");
        _colSearch.LayoutParameters = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f);
        _colSearch.TextChanged += (_, _) => RenderCollectingList();
        topRow.AddView(_colSearch);

        var filterToggle = UiKit.StyledBtn(this, "⚙️ فرز", _theme.Card, _theme.Text, 10, 11.5f);
        var flp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.WrapContent, ViewGroup.LayoutParams.WrapContent);
        flp.RightMargin = UiKit.Dp(this, 6);
        filterToggle.LayoutParameters = flp;
        filterToggle.Click += (_, _) =>
        {
            _colExtraFilterBox.Visibility = _colExtraFilterBox.Visibility == ViewStates.Visible ? ViewStates.Gone : ViewStates.Visible;
        };
        topRow.AddView(filterToggle);
        root.AddView(topRow);

        _colExtraFilterBox = UiKit.Card(this, _theme, 8, 6);
        _colExtraFilterBox.Visibility = ViewStates.Gone;

        var sortRow = UiKit.HBox(this);
        sortRow.SetGravity(GravityFlags.CenterVertical);
        sortRow.AddView(UiKit.Label(this, "الفرز: ", _theme.Muted, 12f, true));
        _colSortSpinner = UiKit.StyledSpinner(this, _theme, new List<string>
        {
            "الترتيب اليدوي", "رقم الاشتراك", "الاسم (أبجدي)", "المتبقي (الأعلى)", "المحصل (الأعلى)", "الفاتورة (الأعلى)"
        });
        _colSortSpinner.LayoutParameters = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f);
        _colSortSpinner.ItemSelected += (_, e) =>
        {
            _colSort = e.Position switch { 1 => "id", 2 => "name", 3 => "remaining_desc", 4 => "paid_desc", 5 => "bill_desc", _ => "custom" };
            RenderCollectingList();
        };
        sortRow.AddView(_colSortSpinner);
        _colExtraFilterBox.AddView(sortRow);

        var amtRow = UiKit.HBox(this);
        amtRow.SetGravity(GravityFlags.CenterVertical);
        var alp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent);
        alp.TopMargin = UiKit.Dp(this, 6);
        amtRow.LayoutParameters = alp;

        _colAmtFieldSpinner = UiKit.StyledSpinner(this, _theme, new List<string> { "المتبقي", "الفاتورة", "المحصل" });
        _colAmtFieldSpinner.LayoutParameters = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1.1f);
        _colAmtFieldSpinner.ItemSelected += (_, _) => RenderCollectingList();

        _colAmtOpSpinner = UiKit.StyledSpinner(this, _theme, new List<string> { "≥", "≤" });
        var olp = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 0.7f);
        olp.RightMargin = UiKit.Dp(this, 4);
        olp.LeftMargin = UiKit.Dp(this, 4);
        _colAmtOpSpinner.LayoutParameters = olp;
        _colAmtOpSpinner.ItemSelected += (_, _) => RenderCollectingList();

        _colAmtVal = UiKit.Input(this, _theme, "المبلغ...", InputTypes.ClassNumber);
        _colAmtVal.LayoutParameters = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1.2f);
        _colAmtVal.TextChanged += (_, _) => RenderCollectingList();

        amtRow.AddView(_colAmtFieldSpinner);
        amtRow.AddView(_colAmtOpSpinner);
        amtRow.AddView(_colAmtVal);
        _colExtraFilterBox.AddView(amtRow);
        root.AddView(_colExtraFilterBox);

        var vScroll = new HorizontalScrollView(this) { HorizontalScrollBarEnabled = false, LayoutDirection = Android.Views.LayoutDirection.Rtl };
        var vlp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent);
        vlp.TopMargin = UiKit.Dp(this, 6);
        vScroll.LayoutParameters = vlp;
        _colVillagesRow = UiKit.HBox(this);
        vScroll.AddView(_colVillagesRow);
        root.AddView(vScroll);

        var sScroll = new HorizontalScrollView(this) { HorizontalScrollBarEnabled = false, LayoutDirection = Android.Views.LayoutDirection.Rtl };
        var slp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent);
        slp.TopMargin = UiKit.Dp(this, 6);
        slp.BottomMargin = UiKit.Dp(this, 6);
        sScroll.LayoutParameters = slp;
        _colStatusRow = UiKit.HBox(this);
        sScroll.AddView(_colStatusRow);
        root.AddView(sScroll);

        _colSummaryTv = UiKit.Label(this, "", _theme.Success, 12.5f, true, GravityFlags.Center);
        _colSummaryTv.Background = UiKit.RoundedBg(this, _theme.Card, 10, _theme.Primary, 1);
        int spv = UiKit.Dp(this, 7), sph = UiKit.Dp(this, 8);
        _colSummaryTv.SetPadding(sph, spv, sph, spv);
        var sumLp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent);
        sumLp.BottomMargin = UiKit.Dp(this, 6);
        _colSummaryTv.LayoutParameters = sumLp;
        root.AddView(_colSummaryTv);

        var headRow = UiKit.HBox(this);
        headRow.Background = UiKit.RoundedBg(this, _theme.TableHeader, 8);
        int hpv = UiKit.Dp(this, 8), hph = UiKit.Dp(this, 6);
        headRow.SetPadding(hph, hpv, hph, hpv);
        headRow.AddView(MakeHeadCell("الرقم", 0.9f));
        headRow.AddView(MakeHeadCell("الاسم", 2.9f));
        headRow.AddView(MakeHeadCell("الفاتورة", 1.25f));
        headRow.AddView(MakeHeadCell("المحصل", 1.25f));
        headRow.AddView(MakeHeadCell("الباقي", 1.25f));
        root.AddView(headRow);

        _colListView = new ListView(this)
        {
            DividerHeight = UiKit.Dp(this, 1),
            FastScrollEnabled = true,
            LayoutParameters = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, 0, 1f)
        };
        _colAdapter = new CollectingAdapter(this, _theme, ArabicDigits);
        _colListView.Adapter = _colAdapter;

        _colListView.ItemClick += (_, e) =>
        {
            if (_colAdapter != null && e.Position >= 0 && e.Position < _colAdapter.Count)
                OpenPaymentDialog(_colAdapter.GetRow(e.Position));
        };
        _colListView.ItemLongClick += (_, e) =>
        {
            if (_colAdapter != null && e.Position >= 0 && e.Position < _colAdapter.Count)
            {
                OpenSubscriberActionsDialog(_colAdapter.GetRow(e.Position));
                e.Handled = true;
            }
        };

        root.AddView(_colListView);
        return root;
    }

    private TextView MakeHeadCell(string title, float weight)
    {
        var tv = UiKit.Label(this, title, Color.White, 12f, true, GravityFlags.Center);
        tv.LayoutParameters = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, weight);
        return tv;
    }

    private void RebuildCollectingChips()
    {
        _colVillagesRow.RemoveAllViews();
        var villages = new List<string> { "الكل" };
        villages.AddRange(_data.Villages);
        foreach (string v in villages)
        {
            string cap = v;
            var chip = UiKit.Chip(this, _theme, cap, _colVillage == cap);
            chip.Click += (_, _) =>
            {
                _colVillage = cap;
                RebuildCollectingChips();
                RenderCollectingList();
            };
            _colVillagesRow.AddView(chip);
        }

        _colStatusRow.RemoveAllViews();
        var statuses = new (string Key, string Label)[]
        {
            ("active", "النشطين"),
            ("all", "الكل"),
            ("unpaid", "غير مسدد"),
            ("partial", "مؤجل / جزئي"),
            ("paid", "مسدد"),
            ("stopped", "موقوفين")
        };
        foreach (var st in statuses)
        {
            var cap = st;
            var chip = UiKit.Chip(this, _theme, cap.Label, _colStatus == cap.Key);
            chip.Click += (_, _) =>
            {
                _colStatus = cap.Key;
                RebuildCollectingChips();
                RenderCollectingList();
            };
            _colStatusRow.AddView(chip);
        }
    }

    private void RenderCollectingList()
    {
        if (_colAdapter == null) return;

        string q = (_colSearch?.Text ?? "").Trim();
        string amtRaw = ArabicUtils.ToAsciiDigits(_colAmtVal?.Text ?? "").Trim();
        bool hasAmt = int.TryParse(amtRaw, out int amtVal);
        int amtFieldIdx = _colAmtFieldSpinner?.SelectedItemPosition ?? 0;
        int amtOpIdx = _colAmtOpSpinner?.SelectedItemPosition ?? 0;

        var scored = new List<(CollectingRow Row, int Score)>();
        foreach (var s in _data.Collecting)
        {
            if (_colVillage != "الكل" && s.Village != _colVillage) continue;
            if (_colStatus == "active" && s.State != "0") continue;
            if (_colStatus == "stopped" && s.State != "1") continue;
            if (_colStatus == "paid" && !(s.State == "0" && s.Paid > 0 && s.Remaining <= 0)) continue;
            if (_colStatus == "partial" && !(s.State == "0" && s.Paid > 0 && s.Remaining > 0)) continue;
            if (_colStatus == "unpaid" && !(s.State == "0" && s.Paid == 0)) continue;

            if (hasAmt)
            {
                int v = amtFieldIdx == 1 ? s.Bill : (amtFieldIdx == 2 ? s.Paid : s.Remaining);
                if (amtOpIdx == 0 && v < amtVal) continue;
                if (amtOpIdx == 1 && v > amtVal) continue;
            }

            int score = 0;
            if (!string.IsNullOrEmpty(q))
            {
                score = ArabicUtils.SearchMatchScore(s.IdStr, s.NormName, q);
                if (score < 0) continue;
            }
            scored.Add((s, score));
        }

        List<CollectingRow> list;
        if (!string.IsNullOrEmpty(q))
        {
            list = scored.OrderByDescending(x => x.Score).ThenBy(x => x.Row.CustomOrder).Select(x => x.Row).ToList();
        }
        else
        {
            IEnumerable<CollectingRow> src = scored.Select(x => x.Row);
            list = _colSort switch
            {
                "id" => src.OrderBy(r => r.Id).ToList(),
                "name" => src.OrderBy(r => r.Name, StringComparer.CurrentCulture).ToList(),
                "remaining_desc" => src.OrderByDescending(r => r.Remaining).ThenBy(r => r.Id).ToList(),
                "paid_desc" => src.OrderByDescending(r => r.Paid).ThenBy(r => r.Id).ToList(),
                "bill_desc" => src.OrderByDescending(r => r.Bill).ThenBy(r => r.Id).ToList(),
                _ => src.OrderBy(r => r.CustomOrder).ThenBy(r => r.Id).ToList()
            };
        }

        long billSum = 0, paidSum = 0;
        foreach (var r in list)
        {
            billSum += r.Bill;
            paidSum += r.Paid;
        }
        bool isFiltered = _colVillage != "الكل" || _colStatus != "active" || !string.IsNullOrEmpty(q) || hasAmt;
        string suffix = isFiltered ? $" (مصفّى - {FmtN(list.Count)} مشترك)" : $" ({FmtN(list.Count)} مشترك)";
        _colSummaryTv.Text = Fmt($"مجموع ما تم تحصيله {FmtN(paidSum, true)} من أصل {FmtN(billSum, true)}{suffix}");

        _colAdapter.UpdateData(list, _theme, ArabicDigits);
    }

    private void OpenPaymentDialog(CollectingRow sub)
    {
        if (sub.Paid > 0 || sub.HasPayment)
        {
            var box = UiKit.DialogBox(this, _theme);
            box.AddView(UiKit.Label(this, Fmt($"المشترك: {sub.Name} (رقم: {FmtN(sub.Id)})"), _theme.Text, 14f, true));
            box.AddView(UiKit.Label(this, Fmt($"المنطقة: {sub.Village} | الفاتورة: {FmtN(sub.Bill, true)}"), _theme.Muted, 12.5f));
            box.AddView(UiKit.Label(this, Fmt($"المحصل: {FmtN(sub.Paid, true)} 🔒 | الباقي: {FmtN(sub.Remaining, true)}"), _theme.Success, 13.5f, true));

            var lockWarn = UiKit.Label(this, "المبلغ المتحصل مقفل بعد إدخاله ولا يمكن تعديله من التطبيق؛ المسؤول فقط يقوم بتعديله عند استلام النسخة.", _theme.Warning, 12f, true);
            var wlp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent);
            wlp.TopMargin = UiKit.Dp(this, 8);
            wlp.BottomMargin = UiKit.Dp(this, 8);
            lockWarn.LayoutParameters = wlp;
            box.AddView(lockWarn);

            var noteInput = UiKit.Input(this, _theme, "ملاحظة محلية (تحفظ في local_extra.db فقط)...");
            noteInput.Text = sub.Note;
            box.AddView(noteInput);

            UiKit.DialogBuilder(this, _theme)
                .SetTitle("تفاصيل التحصيل (مقفل)")
                .SetView(box)
                .SetPositiveButton("حفظ الملاحظة المحلية", (_, _) =>
                {
                    _db.SaveLocalNoteOnly(sub.Id, noteInput.Text?.Trim() ?? "");
                    ReloadDataAndRefreshCurrent("تم حفظ الملاحظة المحلية فقط دون تعديل قاعدة المسؤول");
                })
                .SetNeutralButton("💬 واتساب / SMS", (_, _) => OpenSubscriberActionsDialog(sub))
                .SetNegativeButton("إغلاق", (_, _) => { })
                .Show();
            return;
        }

        if (!_data.Settings.AllowEditData)
        {
            ShowToast("وضع الإدخال والتعديل مغلق حالياً (يمكن تفعيله من الإعدادات)");
            return;
        }

        var container = UiKit.DialogBox(this, _theme);
        container.AddView(UiKit.Label(this, Fmt($"{sub.Name} (رقم: {FmtN(sub.Id)})"), _theme.Text, 14f, true));
        container.AddView(UiKit.Label(this, Fmt($"المنطقة: {sub.Village} | الفاتورة: {FmtN(sub.Bill, true)} ريال"), _theme.Muted, 12.5f));
        container.AddView(UiKit.Label(this, "تنبيه: بمجرد تأكيد المبلغ سيُقفل تلقائياً ولا يمكن تعديله لاحقاً من التطبيق.", _theme.Warning, 11.5f, true));

        var amtInput = UiKit.Input(this, _theme, "المبلغ المتحصل...", InputTypes.ClassNumber);
        var ilp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent);
        ilp.TopMargin = UiKit.Dp(this, 8);
        amtInput.LayoutParameters = ilp;
        container.AddView(amtInput);

        var fullBtn = UiKit.StyledBtn(this, Fmt($"تعبئة المبلغ كاملاً ({FmtN(sub.Bill, true)})"), _theme.Primary, Color.White, 8, 12f);
        var flp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent);
        flp.TopMargin = UiKit.Dp(this, 6);
        flp.BottomMargin = UiKit.Dp(this, 8);
        fullBtn.LayoutParameters = flp;
        fullBtn.Click += (_, _) => amtInput.Text = sub.Bill.ToString();
        container.AddView(fullBtn);

        var noteEt = UiKit.Input(this, _theme, "ملاحظة محلية (اختياري)...");
        noteEt.Text = sub.Note;
        container.AddView(noteEt);

        UiKit.DialogBuilder(this, _theme)
            .SetTitle("إدخال مبلغ متحصل")
            .SetView(container)
            .SetPositiveButton("تأكيد وقفل المبلغ", (_, _) =>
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
                    Note = noteEt.Text?.Trim() ?? ""
                });
                if (res.Ok) ReloadDataAndRefreshCurrent(res.Message);
                else ShowToast(res.Message);
            })
            .SetNeutralButton("💬 مراسلة", (_, _) => OpenSubscriberActionsDialog(sub))
            .SetNegativeButton("إلغاء", (_, _) => { })
            .Show();
    }

    private void OpenSubscriberActionsDialog(CollectingRow sub)
    {
        string phone = !string.IsNullOrEmpty(sub.LinkedContactPhone) ? sub.LinkedContactPhone : sub.Phone;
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

    // ==================== TAB 2: READINGS ====================
    private View BuildReadingsTab()
    {
        var root = UiKit.VBox(this, 8);

        var topRow = UiKit.HBox(this);
        topRow.SetGravity(GravityFlags.CenterVertical);
        _readSearch = UiKit.Input(this, _theme, "🔍 بحث بالاسم أو رقم الاشتراك...");
        _readSearch.LayoutParameters = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f);
        _readSearch.TextChanged += (_, _) => RenderReadingList();
        topRow.AddView(_readSearch);

        _readSortSpinner = UiKit.StyledSpinner(this, _theme, new List<string> { "يدوي", "الرقم", "الاسم", "الاستهلاك" });
        var slp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.WrapContent, ViewGroup.LayoutParams.WrapContent);
        slp.RightMargin = UiKit.Dp(this, 6);
        _readSortSpinner.LayoutParameters = slp;
        _readSortSpinner.ItemSelected += (_, e) =>
        {
            _readSort = e.Position switch { 1 => "id", 2 => "name", 3 => "usage_desc", _ => "custom" };
            RenderReadingList();
        };
        topRow.AddView(_readSortSpinner);
        root.AddView(topRow);

        var vScroll = new HorizontalScrollView(this) { HorizontalScrollBarEnabled = false, LayoutDirection = Android.Views.LayoutDirection.Rtl };
        var vlp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent);
        vlp.TopMargin = UiKit.Dp(this, 6);
        vScroll.LayoutParameters = vlp;
        _readVillagesRow = UiKit.HBox(this);
        vScroll.AddView(_readVillagesRow);
        root.AddView(vScroll);

        var stScroll = new HorizontalScrollView(this) { HorizontalScrollBarEnabled = false, LayoutDirection = Android.Views.LayoutDirection.Rtl };
        var stlp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent);
        stlp.TopMargin = UiKit.Dp(this, 6);
        stlp.BottomMargin = UiKit.Dp(this, 6);
        stScroll.LayoutParameters = stlp;
        _readStatusRow = UiKit.HBox(this);
        stScroll.AddView(_readStatusRow);
        root.AddView(stScroll);

        _readSummaryTv = UiKit.Label(this, "", _theme.Text, 12f, true, GravityFlags.Center);
        _readSummaryTv.Background = UiKit.RoundedBg(this, _theme.Card, 10, _theme.Primary, 1);
        int spv = UiKit.Dp(this, 7), sph = UiKit.Dp(this, 8);
        _readSummaryTv.SetPadding(sph, spv, sph, spv);
        var sumLp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent);
        sumLp.BottomMargin = UiKit.Dp(this, 6);
        _readSummaryTv.LayoutParameters = sumLp;
        root.AddView(_readSummaryTv);

        var headRow = UiKit.HBox(this);
        headRow.Background = UiKit.RoundedBg(this, _theme.TableHeader, 8);
        int hpv = UiKit.Dp(this, 8), hph = UiKit.Dp(this, 6);
        headRow.SetPadding(hph, hpv, hph, hpv);
        headRow.AddView(MakeHeadCell("الرقم", 0.9f));
        headRow.AddView(MakeHeadCell("الاسم", 3.0f));
        headRow.AddView(MakeHeadCell("السابقة", 1.1f));
        headRow.AddView(MakeHeadCell("الحالية", 1.1f));
        headRow.AddView(MakeHeadCell("الاستهلاك", 0.95f));
        root.AddView(headRow);

        _readListView = new ListView(this)
        {
            DividerHeight = UiKit.Dp(this, 1),
            FastScrollEnabled = true,
            LayoutParameters = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, 0, 1f)
        };
        _readAdapter = new ReadingAdapter(this, _theme, ArabicDigits);
        _readListView.Adapter = _readAdapter;
        _readListView.ItemClick += (_, e) =>
        {
            if (_readAdapter != null && e.Position >= 0 && e.Position < _readAdapter.Count)
                OpenReadingDialog(_readAdapter.GetRow(e.Position));
        };
        root.AddView(_readListView);
        return root;
    }

    private void RebuildReadingChips()
    {
        _readVillagesRow.RemoveAllViews();
        var villages = new List<string> { "الكل" };
        villages.AddRange(_data.Villages);
        foreach (string v in villages)
        {
            string cap = v;
            var chip = UiKit.Chip(this, _theme, cap, _readVillage == cap);
            chip.Click += (_, _) =>
            {
                _readVillage = cap;
                RebuildReadingChips();
                RenderReadingList();
            };
            _readVillagesRow.AddView(chip);
        }

        _readStatusRow.RemoveAllViews();
        var statuses = new (string Key, string Label)[]
        {
            ("active", "النشطين"),
            ("unread", "لم تُقرأ بعد"),
            ("read", "تمت قراءتها"),
            ("stopped", "موقوفين"),
            ("all", "الكل")
        };
        foreach (var st in statuses)
        {
            var cap = st;
            var chip = UiKit.Chip(this, _theme, cap.Label, _readStatus == cap.Key);
            chip.Click += (_, _) =>
            {
                _readStatus = cap.Key;
                RebuildReadingChips();
                RenderReadingList();
            };
            _readStatusRow.AddView(chip);
        }
    }

    private void RenderReadingList()
    {
        if (_readAdapter == null) return;

        string q = (_readSearch?.Text ?? "").Trim();
        var scored = new List<(ReadingRow Row, int Score)>();
        foreach (var s in _data.Readings)
        {
            if (_readVillage != "الكل" && s.Village != _readVillage) continue;
            if (_readStatus == "active" && s.State != "0") continue;
            if (_readStatus == "stopped" && s.State != "1") continue;
            if (_readStatus == "unread" && !(s.State == "0" && !s.CurrentReading.HasValue)) continue;
            if (_readStatus == "read" && !s.CurrentReading.HasValue) continue;

            int score = 0;
            if (!string.IsNullOrEmpty(q))
            {
                score = ArabicUtils.SearchMatchScore(s.IdStr, s.NormName, q);
                if (score < 0) continue;
            }
            scored.Add((s, score));
        }

        List<ReadingRow> list;
        if (!string.IsNullOrEmpty(q))
        {
            list = scored.OrderByDescending(x => x.Score).ThenBy(x => x.Row.CustomOrder).Select(x => x.Row).ToList();
        }
        else
        {
            IEnumerable<ReadingRow> src = scored.Select(x => x.Row);
            list = _readSort switch
            {
                "id" => src.OrderBy(r => r.Id).ToList(),
                "name" => src.OrderBy(r => r.Name, StringComparer.CurrentCulture).ToList(),
                "usage_desc" => src.OrderByDescending(r => r.Usage).ThenBy(r => r.Id).ToList(),
                _ => src.OrderBy(r => r.CustomOrder).ThenBy(r => r.Id).ToList()
            };
        }

        int readDone = list.Count(r => r.CurrentReading.HasValue);
        long usageSum = list.Sum(r => (long)r.Usage);
        _readSummaryTv.Text = Fmt($"تمت قراءة {FmtN(readDone)} من أصل {FmtN(list.Count)} | إجمالي الاستهلاك: {FmtN(usageSum, true)}");
        _readAdapter.UpdateData(list, _theme, ArabicDigits);
    }

    private void OpenReadingDialog(ReadingRow sub)
    {
        if (!_data.Settings.AllowEditData)
        {
            ShowToast("وضع الإدخال والتعديل مغلق حالياً (يمكن تفعيله من الإعدادات)");
            return;
        }

        var box = UiKit.DialogBox(this, _theme);
        box.AddView(UiKit.Label(this, Fmt($"{sub.Name} (رقم: {FmtN(sub.Id)})"), _theme.Text, 14f, true));
        box.AddView(UiKit.Label(this, Fmt($"المنطقة: {sub.Village} | القراءة السابقة: {FmtN(sub.PrevReading)}"), _theme.Muted, 13f, true));

        var previewTv = UiKit.Label(this, "أدخل قراءة حالية ≥ القراءة السابقة (التعديل فوق السابقة متاح)", _theme.Success, 12f, true);
        var plp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent);
        plp.TopMargin = UiKit.Dp(this, 6);
        plp.BottomMargin = UiKit.Dp(this, 6);
        previewTv.LayoutParameters = plp;
        box.AddView(previewTv);

        var curEt = UiKit.Input(this, _theme, "القراءة الحالية...", InputTypes.ClassNumber);
        if (sub.CurrentReading.HasValue) curEt.Text = sub.CurrentReading.Value.ToString();
        curEt.TextChanged += (_, _) =>
        {
            string raw = ArabicUtils.ToAsciiDigits(curEt.Text ?? "").Trim();
            if (int.TryParse(raw, out int val))
            {
                if (val < sub.PrevReading)
                {
                    previewTv.SetTextColor(_theme.Danger);
                    previewTv.Text = Fmt($"مرفوض: القراءة ({FmtN(val)}) أقل من السابقة ({FmtN(sub.PrevReading)}) ولن تُحفظ!");
                }
                else
                {
                    int diff = val - sub.PrevReading;
                    previewTv.SetTextColor(diff > _data.Settings.HighConsumptionLimit ? _theme.Warning : _theme.Success);
                    previewTv.Text = Fmt($"الاستهلاك المحسوب: {FmtN(diff)} وحدة" + (diff > _data.Settings.HighConsumptionLimit ? " (مرتفع!)" : ""));
                }
            }
            else
            {
                previewTv.SetTextColor(_theme.Muted);
                previewTv.Text = "أدخل رقماً صحيحاً";
            }
        };
        box.AddView(curEt);

        var noteEt = UiKit.Input(this, _theme, "ملاحظة محلية (اختياري)...");
        var nlp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent);
        nlp.TopMargin = UiKit.Dp(this, 8);
        noteEt.LayoutParameters = nlp;
        noteEt.Text = sub.Note;
        box.AddView(noteEt);

        var dlg = UiKit.DialogBuilder(this, _theme)
            .SetTitle("إدخال / تعديل القراءة")
            .SetView(box)
            .SetPositiveButton("حفظ القراءة", (EventHandler<DialogClickEventArgs>?)null)
            .SetNegativeButton("إلغاء", (_, _) => { })
            .Create();

        dlg.Show();
        var saveBtn = dlg.GetButton((int)DialogButtonType.Positive);
        if (saveBtn != null)
        {
            saveBtn.Click += (_, _) =>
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
                var res = _db.SaveReading(new ReadRequest
                {
                    Id = sub.Id,
                    CurrentReading = val,
                    Note = noteEt.Text?.Trim() ?? ""
                });
                if (res.Ok)
                {
                    dlg.Dismiss();
                    ReloadDataAndRefreshCurrent(res.Message);
                }
                else
                {
                    ShowToast(res.Message);
                }
            };
        }
    }

    // ==================== TAB 3: REPORTS ====================
    private View BuildReportsTab()
    {
        var root = UiKit.VBox(this, 8);

        var filterCard = UiKit.Card(this, _theme, 8, 6);

        var row1 = UiKit.HBox(this);
        _repTypeSpinner = UiKit.StyledSpinner(this, _theme, new List<string>
        {
            "شامل (الكل)",
            "المتحصل",
            "المؤجل (مسدد جزئياً)",
            "غير المسددين",
            "حسب المنطقة (ترويسة ثابتة)",
            "تقرير فردي (ترويسة + قراءات)",
            "المفصولين والتسوية"
        });
        _repTypeSpinner.LayoutParameters = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f);
        _repTypeSpinner.ItemSelected += (_, e) =>
        {
            if (_repPickSubBtn != null)
                _repPickSubBtn.Visibility = e.Position == 5 ? ViewStates.Visible : ViewStates.Gone;
        };
        row1.AddView(_repTypeSpinner);

        _repCycleSpinner = UiKit.StyledSpinner(this, _theme, new List<string> { "الدورة الحالية" });
        var clp = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f);
        clp.RightMargin = UiKit.Dp(this, 6);
        _repCycleSpinner.LayoutParameters = clp;
        row1.AddView(_repCycleSpinner);
        filterCard.AddView(row1);

        var row2 = UiKit.HBox(this);
        var r2lp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent);
        r2lp.TopMargin = UiKit.Dp(this, 6);
        row2.LayoutParameters = r2lp;

        _repVillageSpinner = UiKit.StyledSpinner(this, _theme, new List<string> { "الكل" });
        _repVillageSpinner.LayoutParameters = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f);
        row2.AddView(_repVillageSpinner);

        _repSortSpinner = UiKit.StyledSpinner(this, _theme, new List<string>
        {
            "فرز: يدوي", "فرز: الرقم", "فرز: الاسم", "فرز: الباقي", "فرز: المحصل", "فرز: الفاتورة", "فرز: الاستهلاك"
        });
        var rslp = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f);
        rslp.RightMargin = UiKit.Dp(this, 6);
        _repSortSpinner.LayoutParameters = rslp;
        row2.AddView(_repSortSpinner);
        filterCard.AddView(row2);

        _repPickSubBtn = UiKit.StyledBtn(this, "🔍 اختر مشتركاً للتقرير الفردي...", _theme.CardAlt, _theme.Text, 8, 12f);
        var pslp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent);
        pslp.TopMargin = UiKit.Dp(this, 6);
        _repPickSubBtn.LayoutParameters = pslp;
        _repPickSubBtn.Visibility = ViewStates.Gone;
        _repPickSubBtn.Click += (_, _) => OpenSearchableSubscriberPicker((sub) =>
        {
            _repSelectedSubId = sub.Id;
            _repSelectedSubLabel = Fmt($"{FmtN(sub.Id)} - {sub.Name}");
            _repPickSubBtn.Text = "👤 " + _repSelectedSubLabel;
        });
        filterCard.AddView(_repPickSubBtn);

        var actionRow = UiKit.HBox(this);
        var arlp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent);
        arlp.TopMargin = UiKit.Dp(this, 8);
        actionRow.LayoutParameters = arlp;

        var runBtn = UiKit.StyledBtn(this, "📊 عرض التقرير", _theme.Primary, Color.White, 10, 12.5f);
        runBtn.LayoutParameters = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f);
        runBtn.Click += (_, _) => RunAndDisplayReport();
        actionRow.AddView(runBtn);

        var pdfBtn = UiKit.StyledBtn(this, "📄 طباعة / مشاركة PDF", _theme.Success, Color.White, 10, 12.5f);
        var pdfLp = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f);
        pdfLp.RightMargin = UiKit.Dp(this, 8);
        pdfBtn.LayoutParameters = pdfLp;
        pdfBtn.Click += (_, _) => ExportCurrentReportPdf();
        actionRow.AddView(pdfBtn);

        filterCard.AddView(actionRow);
        root.AddView(filterCard);

        _repHeaderCardTv = UiKit.Label(this, "اختر معايير التقرير ثم اضغط «عرض التقرير»", _theme.Text, 12f, true);
        _repHeaderCardTv.Background = UiKit.RoundedBg(this, _theme.Card, 10, _theme.Border, 1);
        int hp = UiKit.Dp(this, 8);
        _repHeaderCardTv.SetPadding(hp, hp, hp, hp);
        var hclp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent);
        hclp.BottomMargin = UiKit.Dp(this, 6);
        _repHeaderCardTv.LayoutParameters = hclp;
        root.AddView(_repHeaderCardTv);

        _repTableHeadRow = UiKit.HBox(this);
        _repTableHeadRow.Background = UiKit.RoundedBg(this, _theme.TableHeader, 8);
        int thv = UiKit.Dp(this, 7), thh = UiKit.Dp(this, 5);
        _repTableHeadRow.SetPadding(thh, thv, thh, thv);
        RebuildReportTableHeader("all");
        root.AddView(_repTableHeadRow);

        _repListView = new ListView(this)
        {
            DividerHeight = UiKit.Dp(this, 1),
            LayoutParameters = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, 0, 1f)
        };
        _repAdapter = new ReportRowAdapter(this, _theme, ArabicDigits);
        _repListView.Adapter = _repAdapter;
        root.AddView(_repListView);

        _repFooterTotalTv = UiKit.Label(this, "", _theme.Success, 12f, true, GravityFlags.Center);
        _repFooterTotalTv.Background = UiKit.RoundedBg(this, _theme.Card, 8, _theme.Success, 1);
        int fpv = UiKit.Dp(this, 7), fph = UiKit.Dp(this, 8);
        _repFooterTotalTv.SetPadding(fph, fpv, fph, fpv);
        root.AddView(_repFooterTotalTv);

        return root;
    }

    private void RebuildReportTableHeader(string type)
    {
        _repTableHeadRow.RemoveAllViews();
        if (type == "single")
        {
            _repTableHeadRow.AddView(MakeHeadCell("الدورة", 1.0f));
            _repTableHeadRow.AddView(MakeHeadCell("القراءة/الاستهلاك", 2.5f));
            _repTableHeadRow.AddView(MakeHeadCell("المبلغ", 1.1f));
            _repTableHeadRow.AddView(MakeHeadCell("المحصل", 1.1f));
            _repTableHeadRow.AddView(MakeHeadCell("الباقي", 1.1f));
        }
        else if (type == "settlements")
        {
            _repTableHeadRow.AddView(MakeHeadCell("الرقم", 1.0f));
            _repTableHeadRow.AddView(MakeHeadCell("الاسم", 2.5f));
            _repTableHeadRow.AddView(MakeHeadCell("المنطقة", 1.1f));
            _repTableHeadRow.AddView(MakeHeadCell("النوع", 1.1f));
            _repTableHeadRow.AddView(MakeHeadCell("المبلغ", 1.1f));
        }
        else
        {
            _repTableHeadRow.AddView(MakeHeadCell("الرقم", 1.0f));
            _repTableHeadRow.AddView(MakeHeadCell("الاسم (استهلاك)", 2.5f));
            _repTableHeadRow.AddView(MakeHeadCell("المبلغ", 1.1f));
            _repTableHeadRow.AddView(MakeHeadCell("المحصل", 1.1f));
            _repTableHeadRow.AddView(MakeHeadCell("الباقي", 1.1f));
        }
    }

    private void PopulateReportSelectors()
    {
        var cycleLabels = new List<string> { Fmt($"الحالي ({_data.CycleMonth}/{_data.CycleYear})"), "جميع الشهور (بدون تكرار)" };
        _repCycleValues = new List<string> { "current", "all" };
        foreach (var a in _data.Archives)
        {
            string key = $"{a.Year}|{a.Month}";
            if (_repCycleValues.Contains(key)) continue;
            cycleLabels.Add(Fmt($"أرشيف: {a.Month}/{a.Year}"));
            _repCycleValues.Add(key);
        }
        UiKit.SetSpinnerItems(this, _theme, _repCycleSpinner, cycleLabels, 0);

        var villages = new List<string> { "الكل" };
        villages.AddRange(_data.Villages);
        UiKit.SetSpinnerItems(this, _theme, _repVillageSpinner, villages, 0);

        if (_repSelectedSubId == 0 && _data.Collecting.Count > 0)
        {
            var first = _data.Collecting[0];
            _repSelectedSubId = first.Id;
            _repSelectedSubLabel = Fmt($"{FmtN(first.Id)} - {first.Name}");
            _repPickSubBtn.Text = "👤 " + _repSelectedSubLabel;
        }
    }

    private ReportRequest BuildCurrentReportRequest()
    {
        string type = _repTypeSpinner.SelectedItemPosition switch
        {
            1 => "paid",
            2 => "deferred",
            3 => "unpaid",
            4 => "village",
            5 => "single",
            6 => "settlements",
            _ => "all"
        };
        int cycIdx = Math.Clamp(_repCycleSpinner.SelectedItemPosition, 0, Math.Max(0, _repCycleValues.Count - 1));
        string cycVal = _repCycleValues.Count > 0 ? _repCycleValues[cycIdx] : "current";

        string vill = "الكل";
        int vIdx = _repVillageSpinner.SelectedItemPosition;
        if (vIdx > 0 && vIdx - 1 < _data.Villages.Count) vill = _data.Villages[vIdx - 1];

        string sort = _repSortSpinner.SelectedItemPosition switch
        {
            1 => "id",
            2 => "name",
            3 => "remaining_desc",
            4 => "paid_desc",
            5 => "bill_desc",
            6 => "usage_desc",
            _ => "custom"
        };

        return new ReportRequest
        {
            ReportType = type,
            SubscriberId = _repSelectedSubId,
            Village = vill,
            SelectedCycle = cycVal,
            SortMode = sort
        };
    }

    private void RunAndDisplayReport()
    {
        var req = BuildCurrentReportRequest();
        if (req.ReportType == "single" && req.SubscriberId <= 0)
        {
            ShowToast("يرجى اختيار مشترك أولاً");
            return;
        }

        _lastReport = _db.BuildReport(req);
        RebuildReportTableHeader(_lastReport.ReportType);

        if (_lastReport.Subscriber != null)
        {
            var s = _lastReport.Subscriber;
            string curR = s.CurrentReading.HasValue ? FmtN(s.CurrentReading.Value) : "—";
            _repHeaderCardTv.Text = Fmt(
                $"{s.Name} (رقم: {FmtN(s.SubscriberId)}) | المنطقة: {s.Village}\n" +
                $"العداد: {s.MeterNo} | القراءة السابقة: {FmtN(s.PrevReading)} | الحالية: {curR}");
        }
        else if (_lastReport.ReportType == "settlements")
        {
            _repHeaderCardTv.Text = Fmt(
                $"{_lastReport.Title} | الصافي بعد الخصم: {FmtN(_lastReport.NetBillAfterDeduction, true)}\n" +
                $"نسبة التحصيل بعد الخصم: {ArabicUtils.FormatPercent(_lastReport.CollectionRateAfterDeduction, ArabicDigits)}");
        }
        else
        {
            _repHeaderCardTv.Text = Fmt(
                $"{_lastReport.Title} | {_lastReport.PeriodText}" +
                (string.IsNullOrEmpty(_lastReport.FixedHeaderSubtitle) ? "" : $"\n{_lastReport.FixedHeaderSubtitle}"));
        }

        _repAdapter.UpdateData(_lastReport.Rows, _lastReport.ReportType, _theme, ArabicDigits);
        _repFooterTotalTv.Text = Fmt(
            $"الإجمالي ({FmtN(_lastReport.RowCount)}): المبلغ {FmtN(_lastReport.TotalBill, true)} | المحصل {FmtN(_lastReport.TotalCollected, true)} | الباقي {FmtN(_lastReport.TotalRemaining, true)} | الاستهلاك {FmtN(_lastReport.TotalUsage, true)}");
    }

    private void ExportCurrentReportPdf()
    {
        if (_lastReport == null) RunAndDisplayReport();
        if (_lastReport == null) return;
        try
        {
            string path = PdfReportGenerator.GenerateReportPdf(_db.ShareDir, _data.Settings.ProjectName, _lastReport, ArabicDigits);
            ShareFile(path, "application/pdf", Fmt(_lastReport.Title), preferWhatsApp: false);
        }
        catch (Exception ex)
        {
            ShowToast("تعذر إنشاء PDF: " + ex.Message);
        }
    }

    // ==================== TAB 4: SETTLEMENTS & DISCONNECTED ====================
    private View BuildSettlementsTab()
    {
        var root = UiKit.VBox(this, 8);

        var kpiCard = UiKit.Card(this, _theme, 10, 8);
        kpiCard.AddView(UiKit.Label(this, "ملخص المفصولين والتسوية ونسبة التحصيل بعد الخصم", _theme.Text, 13.5f, true));

        var r1 = UiKit.HBox(this);
        var r1lp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent);
        r1lp.TopMargin = UiKit.Dp(this, 8);
        r1.LayoutParameters = r1lp;
        _setKpiActiveTv = MakeKpiBox(r1, _theme.Text);
        _setKpiDeductTv = MakeKpiBox(r1, _theme.Danger);
        kpiCard.AddView(r1);

        var r2 = UiKit.HBox(this);
        var r2lp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent);
        r2lp.TopMargin = UiKit.Dp(this, 6);
        r2.LayoutParameters = r2lp;
        _setKpiNetTv = MakeKpiBox(r2, _theme.Warning);
        _setKpiRateTv = MakeKpiBox(r2, _theme.Success);
        kpiCard.AddView(r2);

        var btnRow = UiKit.HBox(this);
        var blp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent);
        blp.TopMargin = UiKit.Dp(this, 10);
        btnRow.LayoutParameters = blp;

        var addBtn = UiKit.StyledBtn(this, "➕ إضافة مفصول / تسوية", _theme.Primary, Color.White, 10, 12f);
        addBtn.LayoutParameters = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f);
        addBtn.Click += (_, _) => OpenAddOrEditSettlementDialog(null);
        btnRow.AddView(addBtn);

        var printBtn = UiKit.StyledBtn(this, "🖨️ طباعة تقريرهم PDF", _theme.Success, Color.White, 10, 12f);
        var plp = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f);
        plp.RightMargin = UiKit.Dp(this, 8);
        printBtn.LayoutParameters = plp;
        printBtn.Click += (_, _) =>
        {
            var rep = _db.BuildReport(new ReportRequest { ReportType = "settlements", SortMode = "id" });
            string path = PdfReportGenerator.GenerateReportPdf(_db.ShareDir, _data.Settings.ProjectName, rep, ArabicDigits);
            ShareFile(path, "application/pdf", "تقرير المفصولين والتسوية", preferWhatsApp: false);
        };
        btnRow.AddView(printBtn);
        kpiCard.AddView(btnRow);
        root.AddView(kpiCard);

        var headRow = UiKit.HBox(this);
        headRow.Background = UiKit.RoundedBg(this, _theme.TableHeader, 8);
        int hpv = UiKit.Dp(this, 8), hph = UiKit.Dp(this, 6);
        headRow.SetPadding(hph, hpv, hph, hpv);
        headRow.AddView(MakeHeadCell("الرقم", 0.9f));
        headRow.AddView(MakeHeadCell("الاسم", 2.8f));
        headRow.AddView(MakeHeadCell("النوع", 1.2f));
        headRow.AddView(MakeHeadCell("المبلغ", 1.4f));
        root.AddView(headRow);

        _setListView = new ListView(this)
        {
            DividerHeight = UiKit.Dp(this, 1),
            LayoutParameters = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, 0, 1f)
        };
        _setAdapter = new SettlementAdapter(this, _theme, ArabicDigits);
        _setListView.Adapter = _setAdapter;
        _setListView.ItemClick += (_, e) =>
        {
            if (e.Position >= 0 && e.Position < _setAdapter.Count)
                OpenAddOrEditSettlementDialog(_setAdapter.GetRow(e.Position));
        };
        root.AddView(_setListView);

        return root;
    }

    private TextView MakeKpiBox(LinearLayout parent, Color valColor)
    {
        var tv = UiKit.Label(this, "", valColor, 12f, true, GravityFlags.Center);
        tv.Background = UiKit.RoundedBg(this, _theme.CardAlt, 8, _theme.Border, 1);
        int p = UiKit.Dp(this, 8);
        tv.SetPadding(p, p, p, p);
        var lp = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f);
        lp.LeftMargin = UiKit.Dp(this, 3);
        lp.RightMargin = UiKit.Dp(this, 3);
        tv.LayoutParameters = lp;
        parent.AddView(tv);
        return tv;
    }

    private void RenderSettlementsTab()
    {
        long activeBill = _data.ActiveBillSum;
        long totalCollected = _data.Collecting.Where(c => c.State == "0").Sum(c => (long)c.Paid);
        long setSum = _data.Settlements.Sum(s => (long)s.Amount);
        long netBill = Math.Max(0, activeBill - setSum);
        double rateBefore = activeBill > 0 ? (double)totalCollected * 100.0 / activeBill : 0.0;
        double rateAfter = netBill > 0 ? (double)totalCollected * 100.0 / netBill : 0.0;

        _setKpiActiveTv.Text = Fmt($"إجمالي النشطين\n{FmtN(activeBill, true)}");
        _setKpiDeductTv.Text = Fmt($"المفصولون والتسوية\n{FmtN(setSum, true)} ({FmtN(_data.Settlements.Count)})");
        _setKpiNetTv.Text = Fmt($"الصافي بعد الخصم\n{FmtN(netBill, true)}");
        _setKpiRateTv.Text = Fmt($"التحصيل بعد الخصم\n{ArabicUtils.FormatPercent(rateAfter, ArabicDigits)} (قبل: {ArabicUtils.FormatPercent(rateBefore, ArabicDigits)})");

        _setAdapter.UpdateData(_data.Settlements, _theme, ArabicDigits);
    }

    private void OpenAddOrEditSettlementDialog(SettlementEntry? existing)
    {
        if (existing == null)
        {
            OpenSearchableSubscriberPicker(sub => ShowSettlementEntryForm(new SettlementEntry
            {
                SubscriberId = sub.Id,
                Name = sub.Name,
                Village = sub.Village,
                Kind = "مفصول",
                Amount = sub.Remaining > 0 ? sub.Remaining : sub.Bill,
                Note = ""
            }, isEdit: false));
        }
        else
        {
            ShowSettlementEntryForm(existing, isEdit: true);
        }
    }

    private void ShowSettlementEntryForm(SettlementEntry entry, bool isEdit)
    {
        var box = UiKit.DialogBox(this, _theme);
        box.AddView(UiKit.Label(this, Fmt($"{entry.Name} (رقم: {FmtN(entry.SubscriberId)}) - {entry.Village}"), _theme.Text, 13.5f, true));

        var kindSp = UiKit.StyledSpinner(this, _theme, new List<string> { "مفصول", "تسوية" });
        kindSp.SetSelection(entry.Kind == "تسوية" ? 1 : 0);
        var klp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent);
        klp.TopMargin = UiKit.Dp(this, 8);
        klp.BottomMargin = UiKit.Dp(this, 8);
        kindSp.LayoutParameters = klp;
        box.AddView(kindSp);

        var amtEt = UiKit.Input(this, _theme, "المبلغ المستحق عليه...", InputTypes.ClassNumber);
        amtEt.Text = entry.Amount.ToString();
        box.AddView(amtEt);

        var noteEt = UiKit.Input(this, _theme, "ملاحظة (اختياري)...");
        var nlp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent);
        nlp.TopMargin = UiKit.Dp(this, 8);
        noteEt.LayoutParameters = nlp;
        noteEt.Text = entry.Note;
        box.AddView(noteEt);

        var builder = UiKit.DialogBuilder(this, _theme)
            .SetTitle(isEdit ? "تعديل مفصول / تسوية" : "إضافة مفصول / تسوية")
            .SetView(box)
            .SetPositiveButton("حفظ", (_, _) =>
            {
                string raw = ArabicUtils.ToAsciiDigits(amtEt.Text ?? "").Trim();
                if (!int.TryParse(raw, out int amt) || amt < 0)
                {
                    ShowToast("أدخل مبلغاً صحيحاً");
                    return;
                }
                entry.Kind = kindSp.SelectedItemPosition == 1 ? "تسوية" : "مفصول";
                entry.Amount = amt;
                entry.Note = noteEt.Text?.Trim() ?? "";
                var res = _db.UpsertSettlement(entry);
                ReloadDataAndRefreshCurrent(res.Message);
            })
            .SetNegativeButton("إلغاء", (_, _) => { });

        if (isEdit)
        {
            builder.SetNeutralButton("حذف من القائمة", (_, _) =>
            {
                var res = _db.DeleteSettlement(entry.SubscriberId);
                ReloadDataAndRefreshCurrent(res.Message);
            });
        }
        builder.Show();
    }

    // ==================== SEARCHABLE SUBSCRIBER PICKER ====================
    private void OpenSearchableSubscriberPicker(Action<CollectingRow> onPicked)
    {
        var box = UiKit.DialogBox(this, _theme, 10);
        var searchEt = UiKit.Input(this, _theme, "🔍 ابحث بالاسم أو رقم الاشتراك...");
        box.AddView(searchEt);

        var lv = new ListView(this)
        {
            DividerHeight = UiKit.Dp(this, 1),
            LayoutParameters = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, UiKit.Dp(this, 320))
        };
        box.AddView(lv);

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
        searchEt.TextChanged += (_, _) => Bind();

        var dlg = UiKit.DialogBuilder(this, _theme)
            .SetTitle("اختر مشتركاً")
            .SetView(box)
            .SetNegativeButton("إلغاء", (_, _) => { })
            .Create();

        lv.ItemClick += (_, e) =>
        {
            if (e.Position >= 0 && e.Position < filtered.Count)
            {
                var chosen = filtered[e.Position];
                dlg.Dismiss();
                onPicked(chosen);
            }
        };
        dlg.Show();
    }

    // ==================== EXTERNAL INTENTS & PERMISSIONS ====================
    private void LaunchDbPicker(bool forArchiveOnly = false)
    {
        try
        {
            var intent = new Intent(Intent.ActionOpenDocument);
            intent.AddCategory(Intent.CategoryOpenable);
            intent.SetType("*/*");
            StartActivityForResult(intent, forArchiveOnly ? ReqPickArchiveDb : ReqPickDb);
        }
        catch (Exception ex)
        {
            ShowToast("تعذر فتح منتقي الملفات: " + ex.Message);
        }
    }

    private void LaunchContactPicker(int subscriberId)
    {
        _pendingContactSubId = subscriberId;
        try
        {
            var intent = new Intent(Intent.ActionPick, ContactsContract.CommonDataKinds.Phone.ContentUri);
            StartActivityForResult(intent, ReqPickContact);
        }
        catch (Exception ex)
        {
            ShowToast("تعذر فتح جهات الاتصال: " + ex.Message);
        }
    }

    private async Task SyncContactsAsync()
    {
        if (CheckSelfPermission(Manifest.Permission.ReadContacts) != Permission.Granted)
        {
            _contactsPermTcs = new TaskCompletionSource<bool>();
            RequestPermissions(new[] { Manifest.Permission.ReadContacts }, ReqContactsPerm);
            bool granted = await _contactsPermTcs.Task;
            if (!granted)
            {
                ShowToast("يجب منح صلاحية قراءة جهات الاتصال");
                return;
            }
        }

        ShowToast("جاري مطابقة جهات الاتصال محلياً...");
        var stats = await Task.Run(() =>
        {
            var contacts = ContactsHelper.ReadAllContacts(this);
            return _db.ApplyContactLinks(contacts);
        });

        RunOnUiThread(() =>
        {
            ReloadDataAndRefreshCurrent($"تم فحص {FmtN(stats.TotalPhoneContacts)} جهة: مطابق {FmtN(stats.MatchedByPhone)} | اقتراح {FmtN(stats.SuggestedByName)} (محلي فقط)");
        });
    }

    public override void OnRequestPermissionsResult(int requestCode, string[] permissions, [GeneratedEnum] Permission[] grantResults)
    {
        base.OnRequestPermissionsResult(requestCode, permissions, grantResults);
        if (requestCode == ReqContactsPerm)
        {
            bool ok = grantResults.Length > 0 && grantResults[0] == Permission.Granted;
            _contactsPermTcs?.TrySetResult(ok);
        }
    }

    protected override void OnActivityResult(int requestCode, [GeneratedEnum] Result resultCode, Intent? data)
    {
        base.OnActivityResult(requestCode, resultCode, data);
        if (resultCode != Result.Ok || data?.Data == null) return;

        if (requestCode == ReqPickDb || requestCode == ReqPickArchiveDb)
        {
            bool archiveOnly = requestCode == ReqPickArchiveDb;
            var uri = data.Data;
            ShowToast("جاري استيراد قاعدة البيانات...");
            _ = Task.Run(() =>
            {
                string tmp = System.IO.Path.Combine(CacheDir!.AbsolutePath, "import_temp.db");
                try
                {
                    using (var input = ContentResolver!.OpenInputStream(uri))
                    using (var output = new FileStream(tmp, FileMode.Create, FileAccess.Write))
                    {
                        if (input == null)
                        {
                            ShowToast("تعذر قراءة الملف المختار");
                            return;
                        }
                        input.CopyTo(output);
                    }
                    var res = archiveOnly ? _db.ImportFileToArchive(tmp) : _db.RestoreMainDatabaseFromFile(tmp);
                    RunOnUiThread(() => ReloadDataAndRefreshCurrent(res.Message));
                }
                catch (Exception ex)
                {
                    ShowToast("فشل استيراد القاعدة: " + ex.Message);
                }
                finally
                {
                    if (File.Exists(tmp)) try { File.Delete(tmp); } catch { }
                }
            });
        }
        else if (requestCode == ReqPickContact && _pendingContactSubId > 0)
        {
            int subId = _pendingContactSubId;
            _pendingContactSubId = 0;
            var uri = data.Data;
            _ = Task.Run(() =>
            {
                try
                {
                    var picked = ContactsHelper.ReadContactFromUri(this, uri);
                    if (string.IsNullOrEmpty(picked.Phone))
                    {
                        ShowToast("جهة الاتصال لا تحتوي على رقم هاتف");
                        return;
                    }
                    string clean = ArabicUtils.NormalizePhoneLast9(picked.Phone);
                    _db.UpdateSubscriberPhone(new UpdatePhoneRequest
                    {
                        Id = subId,
                        Phone = string.IsNullOrEmpty(clean) ? picked.Phone : clean,
                        ContactName = picked.Name,
                        MatchType = "manual"
                    });
                    RunOnUiThread(() => ReloadDataAndRefreshCurrent($"تم ربط المشترك محلياً بـ {picked.Name}"));
                }
                catch (Exception ex)
                {
                    ShowToast("تعذر ربط جهة الاتصال: " + ex.Message);
                }
            });
        }
    }

    private void SendMessageExternal(string channel, string phone, string text)
    {
        try
        {
            string cleanPhone = ArabicUtils.NormalizePhoneLast9(phone);
            string waPhone = ArabicUtils.FormatYemenWhatsAppNumber(phone);

            if (channel == "call")
            {
                if (string.IsNullOrEmpty(cleanPhone)) { ShowToast("لا يوجد رقم للاتصال"); return; }
                StartActivity(new Intent(Intent.ActionDial, Android.Net.Uri.Parse("tel:" + cleanPhone)));
                return;
            }
            if (channel == "sms")
            {
                var smsUri = Android.Net.Uri.Parse("smsto:" + Android.Net.Uri.Encode(cleanPhone));
                var smsIntent = new Intent(Intent.ActionSendto, smsUri);
                smsIntent.PutExtra("sms_body", text);
                StartActivity(smsIntent);
                return;
            }

            string encoded = Android.Net.Uri.Encode(text) ?? "";
            string url = string.IsNullOrEmpty(waPhone)
                ? $"https://api.whatsapp.com/send?text={encoded}"
                : $"https://api.whatsapp.com/send?phone={waPhone}&text={encoded}";
            StartActivity(new Intent(Intent.ActionView, Android.Net.Uri.Parse(url)));
        }
        catch (Exception ex)
        {
            ShowToast("تعذر فتح التطبيق: " + ex.Message);
        }
    }

    private void ShareFile(string filePath, string mimeType, string text, bool preferWhatsApp)
    {
        try
        {
            var uri = FatoratyFileProvider.GetUriForSharedFile(System.IO.Path.GetFileName(filePath));
            var intent = new Intent(Intent.ActionSend);
            intent.SetType(mimeType);
            intent.PutExtra(Intent.ExtraStream, uri);
            if (!string.IsNullOrWhiteSpace(text))
                intent.PutExtra(Intent.ExtraText, text);
            intent.AddFlags(ActivityFlags.GrantReadUriPermission);

            if (preferWhatsApp)
            {
                string? waPkg = FindInstalledWhatsApp();
                if (waPkg != null)
                {
                    intent.SetPackage(waPkg);
                    StartActivity(intent);
                    return;
                }
            }
            StartActivity(Intent.CreateChooser(intent, "مشاركة الملف"));
        }
        catch (Exception ex)
        {
            ShowToast("تعذر مشاركة الملف: " + ex.Message);
        }
    }

    private string? FindInstalledWhatsApp()
    {
        foreach (string pkg in new[] { "com.whatsapp", "com.whatsapp.w4b" })
        {
            try
            {
                PackageManager!.GetPackageInfo(pkg, 0);
                return pkg;
            }
            catch { }
        }
        return null;
    }
}
