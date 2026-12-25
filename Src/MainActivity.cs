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

    private static bool _crashHandlersInstalled = false;

    private DatabaseManager _db = null!;
    private BootstrapPayload _data = new();
    private AppTheme _theme = new(true);
    private Handler _uiHandler = null!;
    private Java.Lang.Runnable? _colSearchDebounce;
    private Java.Lang.Runnable? _readSearchDebounce;

    private int _currentTab = 0;
    private readonly bool[] _dirtyTabs = { true, true, true, true, true };
    private readonly View[] _tabViews = new View[5];
    private readonly LinearLayout[] _navBtns = new LinearLayout[5];
    private readonly TextView[] _navLabels = new TextView[5];

    private LinearLayout _mainShell = null!;
    private FrameLayout _subPageHost = null!;
    private readonly Stack<View> _subPageStack = new();
    private LinearLayout _busyOverlay = null!;
    private TextView _busyLabel = null!;

    private TextView _hdrTitle = null!;
    private TextView _hdrSubtitle = null!;
    private TextView _editStatusBadge = null!;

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
    private TextView _colTodayTv = null!;
    private TextView _colSummaryTv = null!;
    private ListView _colListView = null!;
    private CollectingAdapter? _colAdapter;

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

    private TextView _setKpiActiveTv = null!;
    private TextView _setKpiDeductTv = null!;
    private TextView _setKpiNetTv = null!;
    private TextView _setKpiRateTv = null!;
    private ListView _setListView = null!;
    private SettlementAdapter _setAdapter = null!;

    private ScrollView _settingsScroll = null!;

    private int _pendingContactSubId = 0;
    private bool _pendingContactSaveToMainDb = false;
    private Action? _pendingContactCallback;
    private TaskCompletionSource<bool>? _contactsPermTcs;
    private long _lastBackMs = 0;

    private bool ArabicDigits => _data.Settings.ArabicDigits;
    private string Fmt(string s) => ArabicUtils.FormatDisplay(s, ArabicDigits);
    private string FmtN(long n, bool sep = false) => ArabicUtils.FormatNum(n, ArabicDigits, sep);

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        InstallCrashHandlers();

        _uiHandler = new Handler(Looper.MainLooper!);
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

    private void InstallCrashHandlers()
    {
        if (_crashHandlersInstalled) return;
        _crashHandlersInstalled = true;
        var appCtx = ApplicationContext ?? this;

        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
        {
            BackupStorageHelper.AppendCrashLog(appCtx, "AppDomain", e.ExceptionObject as Exception);
        };
        AndroidEnvironment.UnhandledExceptionRaiser += (_, e) =>
        {
            BackupStorageHelper.AppendCrashLog(appCtx, "AndroidEnv", e.Exception);
        };
    }

    private void RebuildEntireUiForThemeChange()
    {
        int prevTab = _currentTab;
        _subPageStack.Clear();
        _theme = new AppTheme(_data.Settings.DarkMode);
        BuildRootUi();
        RefreshHeader();
        MarkAllDirty();
        SwitchTab(prevTab);
    }

    private void ApplyFastScrollPreference()
    {
        bool enabled = _data.Settings.EnableFastScroll;
        if (_colListView != null) _colListView.FastScrollEnabled = enabled;
        if (_readListView != null) _readListView.FastScrollEnabled = enabled;
        if (_repListView != null) _repListView.FastScrollEnabled = enabled;
        if (_setListView != null) _setListView.FastScrollEnabled = enabled;
    }

    private static (int Index, int Top) CaptureScrollPos(ListView? lv)
    {
        if (lv == null) return (0, 0);
        int idx = lv.FirstVisiblePosition;
        var firstChild = lv.GetChildAt(0);
        int top = firstChild != null ? firstChild.Top - lv.PaddingTop : 0;
        return (idx, top);
    }

    private static void RestoreScrollPos(ListView? lv, (int Index, int Top) pos)
    {
        if (lv == null || pos.Index < 0) return;
        lv.SetSelectionFromTop(pos.Index, pos.Top);
    }

    private void ApplyPaymentInMemory(int subId, int addedAmount, int newTotalPaid, int newRemaining, string timestamp, string? note, string toastMsg)
    {
        var colPos = CaptureScrollPos(_colListView);
        var sub = _data.Collecting.FirstOrDefault(x => x.Id == subId);
        if (sub != null)
        {
            int deltaPaid = newTotalPaid - sub.Paid;
            sub.Paid = newTotalPaid;
            sub.HasPayment = newTotalPaid > 0;
            sub.Remaining = newRemaining;
            sub.Date = timestamp;
            if (note != null) sub.Note = note;
            _data.CollectedSum += deltaPaid;
            _data.TodayCollectedSum += addedAmount;
            _data.TodayReceiptCount++;
            _data.TodayReceipts.Insert(0, new TodayReceiptItem
            {
                SubscriberId = sub.Id,
                Name = sub.Name,
                Amount = addedAmount,
                TimeText = ArabicUtils.ExtractTimePart(timestamp)
            });

            var rSub = _data.Readings.FirstOrDefault(x => x.Id == subId);
            if (rSub != null && note != null) rSub.Note = note;
            var setEntry = _data.Settlements.FirstOrDefault(x => x.SubscriberId == subId);
            if (setEntry != null) setEntry.Amount = Math.Max(0, newRemaining);
        }

        for (int i = 1; i < _dirtyTabs.Length; i++) _dirtyTabs[i] = true;
        RenderCollectingList(preserveScroll: true);
        RestoreScrollPos(_colListView, colPos);
        ShowToast(toastMsg);
    }

    private void ApplyReadingInMemory(int subId, int newCurrentReading, string? note, string toastMsg)
    {
        var readPos = CaptureScrollPos(_readListView);
        var sub = _data.Readings.FirstOrDefault(x => x.Id == subId);
        if (sub != null)
        {
            sub.CurrentReading = newCurrentReading;
            if (note != null) sub.Note = note;
        }
        var col = _data.Collecting.FirstOrDefault(x => x.Id == subId);
        if (col != null)
        {
            col.CurrentReading = newCurrentReading;
            if (note != null) col.Note = note;
        }

        _dirtyTabs[0] = true;
        _dirtyTabs[2] = true;
        RebuildReadingChips();
        RenderReadingList(preserveScroll: true);
        RestoreScrollPos(_readListView, readPos);
        ShowToast(toastMsg);
    }

    private void RunBackgroundTask(string busyMsg, Func<(bool Ok, string Message)> work, Action? onSuccessUi = null)
    {
        ShowBusy(busyMsg);
        _ = Task.Run(() =>
        {
            (bool Ok, string Message) res;
            try
            {
                res = work();
            }
            catch (Exception ex)
            {
                BackupStorageHelper.AppendCrashLog(this, "BackgroundTask", ex);
                res = (false, "حدث خطأ غير متوقع: " + ex.Message);
            }

            BootstrapPayload? fresh = null;
            if (res.Ok)
            {
                try { fresh = _db.GetBootstrapData(); } catch { }
            }

            RunOnUiThread(() =>
            {
                HideBusy();
                if (fresh != null)
                {
                    var colPos = CaptureScrollPos(_colListView);
                    var readPos = CaptureScrollPos(_readListView);
                    _data = fresh;
                    RefreshHeader();
                    MarkAllDirty();
                    RefreshTabIfDirty(_currentTab);
                    if (_currentTab == 0) RestoreScrollPos(_colListView, colPos);
                    else if (_currentTab == 1) RestoreScrollPos(_readListView, readPos);
                }
                if (!string.IsNullOrEmpty(res.Message))
                    ShowToast(res.Message);
                if (res.Ok)
                    onSuccessUi?.Invoke();
            });
        });
    }

    private void RunRestoreMainDbTask(string busyMsg, Func<RestoreDbResult> work, Action? onSuccessUi = null)
    {
        ShowBusy(busyMsg);
        _ = Task.Run(() =>
        {
            RestoreDbResult res;
            try
            {
                res = work();
            }
            catch (Exception ex)
            {
                BackupStorageHelper.AppendCrashLog(this, "RestoreMainDbTask", ex);
                res = new RestoreDbResult { Ok = false, Message = "حدث خطأ غير متوقع: " + ex.Message };
            }

            BootstrapPayload? fresh = null;
            if (res.Ok)
            {
                try { fresh = _db.GetBootstrapData(); } catch { }
            }

            RunOnUiThread(() =>
            {
                HideBusy();
                if (fresh != null)
                {
                    _data = fresh;
                    RefreshHeader();
                    MarkAllDirty();
                    RefreshTabIfDirty(_currentTab);
                }
                if (!string.IsNullOrEmpty(res.Message))
                    ShowToast(res.Message);
                if (res.Ok)
                {
                    onSuccessUi?.Invoke();
                    if (res.ReadingConflicts.Count > 0)
                        ShowReadingConflictsDialog(res.ReadingConflicts);
                }
            });
        });
    }

    private void ShowReadingConflictsDialog(List<ReadingConflictItem> conflicts)
    {
        var sb = new System.Text.StringBuilder();
        sb.AppendLine(Fmt($"تم رصد اختلاف بين القراءة السابقة الواردة في القاعدة الجديدة وآخر قراءة محفوظة محلياً لدى {FmtN(conflicts.Count)} مشترك (تم أخذ نسخة احتياطية تلقائية قبل الاستيراد):"));
        sb.AppendLine();
        foreach (var c in conflicts.Take(25))
        {
            sb.AppendLine(Fmt($"• {c.Name} ({FmtN(c.SubscriberId)}): محلي {FmtN(c.LocalEnteredReading)} ≠ وارد {FmtN(c.IncomingPrevReading)}"));
        }
        if (conflicts.Count > 25)
            sb.AppendLine(Fmt($"... و {FmtN(conflicts.Count - 25)} مشتركين آخرين."));

        UiKit.DialogBuilder(this, _theme)
            .SetTitle("⚠️ تنبيه تعارض قراءات عند الاستيراد")
            .SetMessage(sb.ToString())
            .SetPositiveButton("حسناً", (_, _) => { })
            .Show();
    }

    private void ShowBusy(string message)
    {
        RunOnUiThread(() =>
        {
            if (_busyLabel != null) _busyLabel.Text = Fmt(message);
            if (_busyOverlay != null) _busyOverlay.Visibility = ViewStates.Visible;
        });
    }

    private void HideBusy()
    {
        RunOnUiThread(() =>
        {
            if (_busyOverlay != null) _busyOverlay.Visibility = ViewStates.Gone;
        });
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

    private void OpenSubPage(View pageView, bool replaceTop = false)
    {
        UiKit.HideKeyboard(this);
        if (replaceTop && _subPageStack.Count > 0)
        {
            var oldTop = _subPageStack.Pop();
            _subPageHost.RemoveView(oldTop);
        }
        else if (_subPageStack.Count > 0)
        {
            _subPageStack.Peek().Visibility = ViewStates.Gone;
        }

        pageView.LayoutParameters = new FrameLayout.LayoutParams(
            ViewGroup.LayoutParams.MatchParent,
            ViewGroup.LayoutParams.MatchParent);
        _subPageStack.Push(pageView);
        _subPageHost.AddView(pageView);
        _subPageHost.Visibility = ViewStates.Visible;
        _mainShell.Visibility = ViewStates.Gone;
    }

    private void CloseSubPage()
    {
        UiKit.HideKeyboard(this);
        if (_subPageStack.Count == 0) return;

        var top = _subPageStack.Pop();
        _subPageHost.RemoveView(top);

        if (_subPageStack.Count > 0)
        {
            _subPageStack.Peek().Visibility = ViewStates.Visible;
        }
        else
        {
            _subPageHost.Visibility = ViewStates.Gone;
            _mainShell.Visibility = ViewStates.Visible;
            var colPos = CaptureScrollPos(_colListView);
            var readPos = CaptureScrollPos(_readListView);
            RefreshTabIfDirty(_currentTab);
            if (_currentTab == 0) RestoreScrollPos(_colListView, colPos);
            else if (_currentTab == 1) RestoreScrollPos(_readListView, readPos);
        }
    }

    private LinearLayout CreateSubPageScaffold(string title, string? subtitle, out LinearLayout bodyContainer, out LinearLayout footerBar, Action? onBack = null)
    {
        var page = UiKit.VBox(this);
        page.SetBackgroundColor(_theme.Bg);

        var topBar = UiKit.HBox(this);
        topBar.Background = UiKit.GradientBg(this, _theme.Primary, _theme.PrimaryDark);
        int hp = UiKit.Dp(this, 10), vp = UiKit.Dp(this, 10);
        topBar.SetPadding(hp, vp, hp, vp);
        topBar.SetGravity(GravityFlags.CenterVertical);

        var backBtn = UiKit.StyledBtn(this, "→ رجوع", Color.Argb(90, 15, 23, 42), Color.White, 10, 12.5f);
        backBtn.Background = UiKit.RoundedBg(this, Color.Argb(90, 15, 23, 42), 10, Color.Argb(140, 255, 255, 255), 1);
        var blp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.WrapContent, ViewGroup.LayoutParams.WrapContent);
        blp.LeftMargin = UiKit.Dp(this, 10);
        backBtn.LayoutParameters = blp;
        backBtn.Click += (_, _) =>
        {
            if (onBack != null) onBack();
            else CloseSubPage();
        };
        topBar.AddView(backBtn);

        var titleCol = UiKit.VBox(this);
        titleCol.LayoutParameters = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f);
        titleCol.AddView(UiKit.Label(this, Fmt(title), Color.White, 15.5f, true));
        if (!string.IsNullOrEmpty(subtitle))
            titleCol.AddView(UiKit.Label(this, Fmt(subtitle), Color.ParseColor("#DBEAFE"), 11.5f, false));
        topBar.AddView(titleCol);
        page.AddView(topBar, new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent));

        bodyContainer = UiKit.VBox(this, 10);
        bodyContainer.LayoutParameters = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, 0, 1f);
        page.AddView(bodyContainer);

        var div = new View(this) { LayoutParameters = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, UiKit.Dp(this, 1)) };
        div.SetBackgroundColor(_theme.Border);
        page.AddView(div);

        footerBar = UiKit.HBox(this, 8);
        footerBar.SetBackgroundColor(_theme.Card);
        footerBar.SetGravity(GravityFlags.CenterVertical);
        footerBar.LayoutParameters = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent);
        page.AddView(footerBar);

        return page;
    }

    public override void OnBackPressed()
    {
        if (_busyOverlay != null && _busyOverlay.Visibility == ViewStates.Visible)
            return;

        if (_subPageStack.Count > 0)
        {
            CloseSubPage();
            return;
        }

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
        var outerFrame = new FrameLayout(this)
        {
            LayoutDirection = Android.Views.LayoutDirection.Rtl,
            LayoutParameters = new ViewGroup.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.MatchParent)
        };
        outerFrame.SetBackgroundColor(_theme.Bg);

        _mainShell = UiKit.VBox(this);
        _mainShell.SetBackgroundColor(_theme.Bg);
        _mainShell.LayoutParameters = new FrameLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.MatchParent);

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

        _editStatusBadge = UiKit.Label(this, "", Color.White, 11.5f, true, GravityFlags.Center);
        int bph = UiKit.Dp(this, 10), bpv = UiKit.Dp(this, 6);
        _editStatusBadge.SetPadding(bph, bpv, bph, bpv);
        _editStatusBadge.Click += (_, _) =>
        {
            string st = _data.Settings.AllowEditData ? "مفعل" : "مغلق";
            ShowToast($"حالة وضع التعديل: {st} (التفعيل والإغلاق من الإعدادات فقط)");
        };
        header.AddView(_editStatusBadge);

        _mainShell.AddView(header, new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent));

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

        _mainShell.AddView(contentFrame);

        var divider = new View(this) { LayoutParameters = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, UiKit.Dp(this, 1)) };
        divider.SetBackgroundColor(_theme.Border);
        _mainShell.AddView(divider);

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

        _mainShell.AddView(navBar);
        outerFrame.AddView(_mainShell);

        _subPageHost = new FrameLayout(this)
        {
            LayoutDirection = Android.Views.LayoutDirection.Rtl,
            Visibility = ViewStates.Gone,
            LayoutParameters = new FrameLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.MatchParent)
        };
        outerFrame.AddView(_subPageHost);

        _busyOverlay = UiKit.VBox(this);
        _busyOverlay.SetGravity(GravityFlags.Center);
        _busyOverlay.SetBackgroundColor(Color.Argb(180, 2, 6, 23));
        _busyOverlay.Clickable = true;
        _busyOverlay.Visibility = ViewStates.Gone;
        _busyOverlay.LayoutParameters = new FrameLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.MatchParent);

        var busyBox = UiKit.VBox(this, 18);
        busyBox.SetGravity(GravityFlags.Center);
        busyBox.Background = UiKit.RoundedBg(this, _theme.Card, 14, _theme.Primary, 1);
        var pb = new ProgressBar(this);
        busyBox.AddView(pb);
        _busyLabel = UiKit.Label(this, "جاري المعالجة...", _theme.Text, 13.5f, true, GravityFlags.Center);
        var blblLp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.WrapContent, ViewGroup.LayoutParams.WrapContent);
        blblLp.TopMargin = UiKit.Dp(this, 10);
        _busyLabel.LayoutParameters = blblLp;
        busyBox.AddView(_busyLabel);
        _busyOverlay.AddView(busyBox);
        outerFrame.AddView(_busyOverlay);

        SetContentView(outerFrame);
        ApplyFastScrollPreference();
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
        UiKit.HideKeyboard(this);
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

    private void ScheduleDebounced(ref Java.Lang.Runnable? slot, Action action, int delayMs = 150)
    {
        if (slot != null) _uiHandler.RemoveCallbacks(slot);
        slot = new Java.Lang.Runnable(action);
        _uiHandler.PostDelayed(slot, delayMs);
    }

    // ==================== TAB 1: COLLECTING ====================
    private View BuildCollectingTab()
    {
        var root = UiKit.VBox(this, 8);

        var topRow = UiKit.HBox(this);
        topRow.SetGravity(GravityFlags.CenterVertical);

        _colSearch = UiKit.Input(this, _theme, "🔍 بحث بالاسم أو رقم الاشتراك...");
        _colSearch.LayoutParameters = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f);
        _colSearch.TextChanged += (_, _) => ScheduleDebounced(ref _colSearchDebounce, () => RenderCollectingList());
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

        int spH = UiKit.Dp(this, 44);
        var sortRow = UiKit.HBox(this);
        sortRow.SetGravity(GravityFlags.CenterVertical);
        sortRow.AddView(UiKit.Label(this, "الفرز: ", _theme.Muted, 12f, true));
        _colSortSpinner = UiKit.StyledSpinner(this, _theme, new List<string>
        {
            "الترتيب اليدوي", "رقم الاشتراك", "الاسم (أبجدي)", "المتبقي (الأعلى)", "المحصل (الأعلى)", "الفاتورة (الأعلى)"
        });
        _colSortSpinner.LayoutParameters = new LinearLayout.LayoutParams(0, spH, 1f);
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
        _colAmtFieldSpinner.LayoutParameters = new LinearLayout.LayoutParams(0, spH, 1.1f);
        _colAmtFieldSpinner.ItemSelected += (_, _) => RenderCollectingList();

        _colAmtOpSpinner = UiKit.StyledSpinner(this, _theme, new List<string> { "≥", "≤" });
        var olp = new LinearLayout.LayoutParams(0, spH, 0.7f);
        olp.RightMargin = UiKit.Dp(this, 4);
        olp.LeftMargin = UiKit.Dp(this, 4);
        _colAmtOpSpinner.LayoutParameters = olp;
        _colAmtOpSpinner.ItemSelected += (_, _) => RenderCollectingList();

        _colAmtVal = UiKit.Input(this, _theme, "المبلغ...", InputTypes.ClassNumber);
        _colAmtVal.LayoutParameters = new LinearLayout.LayoutParams(0, spH, 1.2f);
        _colAmtVal.TextChanged += (_, _) => ScheduleDebounced(ref _colSearchDebounce, () => RenderCollectingList());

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

        _colTodayTv = UiKit.Label(this, "", _theme.Success, 12f, true, GravityFlags.Center);
        _colTodayTv.Background = UiKit.RoundedBg(this, Color.Argb(30, 16, 185, 129), 9, _theme.Success, 1);
        int tpv = UiKit.Dp(this, 6), tph = UiKit.Dp(this, 8);
        _colTodayTv.SetPadding(tph, tpv, tph, tpv);
        var todayLp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent);
        todayLp.BottomMargin = UiKit.Dp(this, 5);
        _colTodayTv.LayoutParameters = todayLp;
        _colTodayTv.Click += (_, _) => OpenTodayReceiptsPage();
        root.AddView(_colTodayTv);

        _colSummaryTv = UiKit.Label(this, "", _theme.Success, 12f, true, GravityFlags.Center);
        _colSummaryTv.Background = UiKit.RoundedBg(this, _theme.Card, 10, _theme.Primary, 1);
        int spv = UiKit.Dp(this, 6), sph = UiKit.Dp(this, 8);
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
            FastScrollEnabled = _data.Settings.EnableFastScroll,
            LayoutParameters = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, 0, 1f)
        };
        _colAdapter = new CollectingAdapter(this, _theme, ArabicDigits);
        _colListView.Adapter = _colAdapter;

        _colListView.ItemClick += (_, e) =>
        {
            if (_colAdapter != null && e.Position >= 0 && e.Position < _colAdapter.Count)
                OpenPaymentPage(e.Position);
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

    private List<CollectingRow> ComputeFilteredCollectingList()
    {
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

        if (!string.IsNullOrEmpty(q))
            return scored.OrderByDescending(x => x.Score).ThenBy(x => x.Row.CustomOrder).Select(x => x.Row).ToList();

        IEnumerable<CollectingRow> src = scored.Select(x => x.Row);
        return _colSort switch
        {
            "id" => src.OrderBy(r => r.Id).ToList(),
            "name" => src.OrderBy(r => r.Name, StringComparer.CurrentCulture).ToList(),
            "remaining_desc" => src.OrderByDescending(r => r.Remaining).ThenBy(r => r.Id).ToList(),
            "paid_desc" => src.OrderByDescending(r => r.Paid).ThenBy(r => r.Id).ToList(),
            "bill_desc" => src.OrderByDescending(r => r.Bill).ThenBy(r => r.Id).ToList(),
            _ => src.OrderBy(r => r.CustomOrder).ThenBy(r => r.Id).ToList()
        };
    }

    private void RenderCollectingList(bool preserveScroll = false)
    {
        if (_colAdapter == null) return;
        var pos = preserveScroll ? CaptureScrollPos(_colListView) : (0, 0);

        _colTodayTv.Text = Fmt($"📅 تحصيل اليوم: {FmtN(_data.TodayCollectedSum, true)} ريال ({FmtN(_data.TodayReceiptCount)} سند)  •  اضغط لعرض السجل ◀");

        var list = ComputeFilteredCollectingList();
        long billSum = 0, paidSum = 0;
        foreach (var r in list)
        {
            billSum += r.Bill;
            paidSum += r.Paid;
        }
        string q = (_colSearch?.Text ?? "").Trim();
        bool hasAmt = int.TryParse(ArabicUtils.ToAsciiDigits(_colAmtVal?.Text ?? "").Trim(), out _);
        bool isFiltered = _colVillage != "الكل" || _colStatus != "active" || !string.IsNullOrEmpty(q) || hasAmt;
        string suffix = isFiltered ? $" (مصفّى - {FmtN(list.Count)} مشترك)" : $" ({FmtN(list.Count)} مشترك)";
        _colSummaryTv.Text = Fmt($"مجموع ما تم تحصيله {FmtN(paidSum, true)} من أصل {FmtN(billSum, true)}{suffix}");

        _colAdapter.UpdateData(list, _theme, ArabicDigits);
        if (preserveScroll) RestoreScrollPos(_colListView, pos);
    }

    // ==================== TAB 2: READINGS ====================
    private View BuildReadingsTab()
    {
        var root = UiKit.VBox(this, 8);

        var topRow = UiKit.HBox(this);
        topRow.SetGravity(GravityFlags.CenterVertical);
        _readSearch = UiKit.Input(this, _theme, "🔍 بحث بالاسم أو رقم الاشتراك...");
        _readSearch.LayoutParameters = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f);
        _readSearch.TextChanged += (_, _) => ScheduleDebounced(ref _readSearchDebounce, () => RenderReadingList());
        topRow.AddView(_readSearch);

        _readSortSpinner = UiKit.StyledSpinner(this, _theme, new List<string> { "يدوي", "الرقم", "الاسم", "الاستهلاك" });
        var slp = new LinearLayout.LayoutParams(UiKit.Dp(this, 108), UiKit.Dp(this, 44));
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
            FastScrollEnabled = _data.Settings.EnableFastScroll,
            LayoutParameters = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, 0, 1f)
        };
        _readAdapter = new ReadingAdapter(this, _theme, ArabicDigits, _data.Settings.HighConsumptionLimit);
        _readListView.Adapter = _readAdapter;
        _readListView.ItemClick += (_, e) =>
        {
            if (_readAdapter != null && e.Position >= 0 && e.Position < _readAdapter.Count)
                OpenReadingPage(e.Position);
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

        int fallbackLim = _data.Settings.HighConsumptionLimit;
        int unusualCount = _data.Readings.Count(s =>
            (_readVillage == "الكل" || s.Village == _readVillage) &&
            s.CurrentReading.HasValue &&
            ArabicUtils.AnalyzeConsumption(s.HistoricalUsages, s.Usage, fallbackLim).IsUnusual);

        _readStatusRow.RemoveAllViews();
        var statuses = new (string Key, string Label, bool IsWarn)[]
        {
            ("active", "النشطين", false),
            ("unread", "لم تُقرأ بعد", false),
            ("read", "تمت قراءتها", false),
            ("unusual", Fmt($"استهلاك غير معتاد ⚠️ ({FmtN(unusualCount)})"), true),
            ("zero", "استهلاك صفري", false),
            ("stopped", "موقوفين", false),
            ("all", "الكل", false)
        };
        foreach (var st in statuses)
        {
            var cap = st;
            var chip = UiKit.Chip(this, _theme, cap.Label, _readStatus == cap.Key, cap.IsWarn ? _theme.Warning : null);
            chip.Click += (_, _) =>
            {
                _readStatus = cap.Key;
                RebuildReadingChips();
                RenderReadingList();
            };
            _readStatusRow.AddView(chip);
        }
    }

    private List<ReadingRow> ComputeFilteredReadingList()
    {
        string q = (_readSearch?.Text ?? "").Trim();
        int fallbackLim = _data.Settings.HighConsumptionLimit;

        var scored = new List<(ReadingRow Row, int Score)>();
        foreach (var s in _data.Readings)
        {
            if (_readVillage != "الكل" && s.Village != _readVillage) continue;
            if (_readStatus == "active" && s.State != "0") continue;
            if (_readStatus == "stopped" && s.State != "1") continue;
            if (_readStatus == "unread" && !(s.State == "0" && !s.CurrentReading.HasValue)) continue;
            if (_readStatus == "read" && !s.CurrentReading.HasValue) continue;
            if (_readStatus == "zero" && !(s.CurrentReading.HasValue && s.Usage == 0)) continue;
            if (_readStatus == "unusual")
            {
                if (!s.CurrentReading.HasValue) continue;
                if (!ArabicUtils.AnalyzeConsumption(s.HistoricalUsages, s.Usage, fallbackLim).IsUnusual) continue;
            }

            int score = 0;
            if (!string.IsNullOrEmpty(q))
            {
                score = ArabicUtils.SearchMatchScore(s.IdStr, s.NormName, q);
                if (score < 0) continue;
            }
            scored.Add((s, score));
        }

        if (!string.IsNullOrEmpty(q))
            return scored.OrderByDescending(x => x.Score).ThenBy(x => x.Row.CustomOrder).Select(x => x.Row).ToList();

        IEnumerable<ReadingRow> src = scored.Select(x => x.Row);
        return _readSort switch
        {
            "id" => src.OrderBy(r => r.Id).ToList(),
            "name" => src.OrderBy(r => r.Name, StringComparer.CurrentCulture).ToList(),
            "usage_desc" => src.OrderByDescending(r => r.Usage).ThenBy(r => r.Id).ToList(),
            _ => src.OrderBy(r => r.CustomOrder).ThenBy(r => r.Id).ToList()
        };
    }

    private void RenderReadingList(bool preserveScroll = false)
    {
        if (_readAdapter == null) return;
        var pos = preserveScroll ? CaptureScrollPos(_readListView) : (0, 0);
        var list = ComputeFilteredReadingList();
        int readDone = list.Count(r => r.CurrentReading.HasValue);
        long usageSum = list.Sum(r => (long)r.Usage);
        _readSummaryTv.Text = Fmt($"تمت قراءة {FmtN(readDone)} من أصل {FmtN(list.Count)} | إجمالي الاستهلاك: {FmtN(usageSum, true)}");
        _readAdapter.UpdateData(list, _theme, ArabicDigits, _data.Settings.HighConsumptionLimit);
        if (preserveScroll) RestoreScrollPos(_readListView, pos);
    }

    // ==================== TAB 3: REPORTS ====================
    private View BuildReportsTab()
    {
        var root = UiKit.VBox(this, 8);

        var filterCard = UiKit.Card(this, _theme, 8, 6);
        int spH = UiKit.Dp(this, 44);

        var row1 = UiKit.HBox(this);
        row1.SetGravity(GravityFlags.CenterVertical);
        row1.LayoutParameters = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, spH);

        _repTypeSpinner = UiKit.StyledSpinner(this, _theme, new List<string>
        {
            "شامل (الكل)",
            "المتحصل",
            "المؤجل (جزئي)",
            "غير المسددين",
            "حسب المنطقة",
            "تقرير فردي",
            "المفصولين والتسوية"
        });
        _repTypeSpinner.LayoutParameters = new LinearLayout.LayoutParams(0, spH, 1f);
        _repTypeSpinner.ItemSelected += (_, e) =>
        {
            if (_repPickSubBtn != null)
                _repPickSubBtn.Visibility = e.Position == 5 ? ViewStates.Visible : ViewStates.Gone;
        };
        row1.AddView(_repTypeSpinner);

        _repCycleSpinner = UiKit.StyledSpinner(this, _theme, new List<string> { "الدورة الحالية" });
        var clp = new LinearLayout.LayoutParams(0, spH, 1f);
        clp.RightMargin = UiKit.Dp(this, 8);
        _repCycleSpinner.LayoutParameters = clp;
        row1.AddView(_repCycleSpinner);
        filterCard.AddView(row1);

        var row2 = UiKit.HBox(this);
        row2.SetGravity(GravityFlags.CenterVertical);
        var r2lp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, spH);
        r2lp.TopMargin = UiKit.Dp(this, 8);
        row2.LayoutParameters = r2lp;

        _repVillageSpinner = UiKit.StyledSpinner(this, _theme, new List<string> { "الكل" });
        _repVillageSpinner.LayoutParameters = new LinearLayout.LayoutParams(0, spH, 1f);
        row2.AddView(_repVillageSpinner);

        _repSortSpinner = UiKit.StyledSpinner(this, _theme, new List<string>
        {
            "فرز: يدوي", "فرز: الرقم", "فرز: الاسم", "فرز: الباقي", "فرز: المحصل", "فرز: الفاتورة", "فرز: الاستهلاك"
        });
        var rslp = new LinearLayout.LayoutParams(0, spH, 1f);
        rslp.RightMargin = UiKit.Dp(this, 8);
        _repSortSpinner.LayoutParameters = rslp;
        row2.AddView(_repSortSpinner);
        filterCard.AddView(row2);

        _repPickSubBtn = UiKit.StyledBtn(this, "🔍 اختر مشتركاً للتقرير الفردي...", _theme.CardAlt, _theme.Text, 8, 12f);
        var pslp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent);
        pslp.TopMargin = UiKit.Dp(this, 8);
        _repPickSubBtn.LayoutParameters = pslp;
        _repPickSubBtn.Visibility = ViewStates.Gone;
        _repPickSubBtn.Click += (_, _) => OpenSearchableSubscriberPage("اختر مشتركاً للتقرير الفردي", (sub) =>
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

        var runBtn = UiKit.StyledBtn(this, "📊 عرض", _theme.Primary, Color.White, 10, 12f);
        runBtn.LayoutParameters = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f);
        runBtn.Click += (_, _) => RunAndDisplayReportAsync();
        actionRow.AddView(runBtn);

        var viewPdfBtn = UiKit.StyledBtn(this, "👁️ معاينة PDF", _theme.Success, Color.White, 10, 12f);
        var vpLp = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1.15f);
        vpLp.RightMargin = UiKit.Dp(this, 6);
        viewPdfBtn.LayoutParameters = vpLp;
        viewPdfBtn.Click += (_, _) => ExportCurrentReportPdfAsync(viewDirectly: true);
        actionRow.AddView(viewPdfBtn);

        var shareBtn = UiKit.StyledBtn(this, "📤 مشاركة", _theme.CardAlt, _theme.Text, 10, 12f);
        var shLp = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 0.9f);
        shLp.RightMargin = UiKit.Dp(this, 6);
        shareBtn.LayoutParameters = shLp;
        shareBtn.Click += (_, _) => ShowReportShareMenu();
        actionRow.AddView(shareBtn);

        filterCard.AddView(actionRow);
        root.AddView(filterCard);

        _repHeaderCardTv = UiKit.Label(this, "اختر معايير التقرير ثم اضغط «عرض»", _theme.Text, 12f, true);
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
            FastScrollEnabled = _data.Settings.EnableFastScroll,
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
            _repTableHeadRow.AddView(MakeHeadCell("الدورة", 1.05f));
            _repTableHeadRow.AddView(MakeHeadCell("القراءة / الاستهلاك", 2.45f));
            _repTableHeadRow.AddView(MakeHeadCell("المبلغ", 1.1f));
            _repTableHeadRow.AddView(MakeHeadCell("المحصل", 1.1f));
            _repTableHeadRow.AddView(MakeHeadCell("الباقي", 1.1f));
        }
        else if (type == "settlements")
        {
            _repTableHeadRow.AddView(MakeHeadCell("الرقم", 1.05f));
            _repTableHeadRow.AddView(MakeHeadCell("الاسم", 2.45f));
            _repTableHeadRow.AddView(MakeHeadCell("المنطقة", 1.1f));
            _repTableHeadRow.AddView(MakeHeadCell("النوع", 1.1f));
            _repTableHeadRow.AddView(MakeHeadCell("المبلغ", 1.1f));
        }
        else
        {
            _repTableHeadRow.AddView(MakeHeadCell("الرقم", 1.05f));
            _repTableHeadRow.AddView(MakeHeadCell("الاسم (استهلاك)", 2.45f));
            _repTableHeadRow.AddView(MakeHeadCell("المبلغ", 1.1f));
            _repTableHeadRow.AddView(MakeHeadCell("المحصل", 1.1f));
            _repTableHeadRow.AddView(MakeHeadCell("الباقي", 1.1f));
        }
    }

    private void PopulateReportSelectors()
    {
        var cycleLabels = new List<string> { Fmt($"الحالي ({_data.CycleMonth}/{_data.CycleYear})"), "جميع الشهور" };
        _repCycleValues = new List<string> { "current", "all" };

        var sortedArchives = _data.Archives
            .OrderByDescending(a => ArabicUtils.CycleSortKey(a.Year, a.Month))
            .ToList();

        foreach (var a in sortedArchives)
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

    private void RunAndDisplayReportAsync(Action? afterBuilt = null)
    {
        var req = BuildCurrentReportRequest();
        if (req.ReportType == "single" && req.SubscriberId <= 0)
        {
            ShowToast("يرجى اختيار مشترك أولاً");
            return;
        }

        ShowBusy("جاري تجهيز التقرير...");
        _ = Task.Run(() =>
        {
            var rep = _db.BuildReport(req);
            RunOnUiThread(() =>
            {
                HideBusy();
                _lastReport = rep;
                BindReportToUi(rep);
                afterBuilt?.Invoke();
            });
        });
    }

    private void BindReportToUi(ReportResult rep)
    {
        RebuildReportTableHeader(rep.ReportType);

        if (rep.Subscriber != null)
        {
            var s = rep.Subscriber;
            string curR = s.CurrentReading.HasValue ? FmtN(s.CurrentReading.Value) : "—";
            _repHeaderCardTv.Text = Fmt(
                $"{s.Name} (رقم: {FmtN(s.SubscriberId)}) | المنطقة: {s.Village}\n" +
                $"العداد: {s.MeterNo} | القراءة السابقة: {FmtN(s.PrevReading)} | الحالية: {curR}");
        }
        else if (rep.ReportType == "settlements")
        {
            _repHeaderCardTv.Text = Fmt(
                $"{rep.Title} | {rep.PeriodText}\n" +
                $"الصافي بعد الخصم: {FmtN(rep.NetBillAfterDeduction, true)} | نسبة التحصيل: {ArabicUtils.FormatPercent(rep.CollectionRateAfterDeduction, ArabicDigits)}");
        }
        else
        {
            _repHeaderCardTv.Text = Fmt(
                $"{rep.Title} | {rep.PeriodText}" +
                (string.IsNullOrEmpty(rep.FixedHeaderSubtitle) ? "" : $"\n{rep.FixedHeaderSubtitle}"));
        }

        _repAdapter.UpdateData(rep.Rows, rep.ReportType, _theme, ArabicDigits);
        _repFooterTotalTv.Text = Fmt(
            $"الإجمالي ({FmtN(rep.RowCount)}): المبلغ {FmtN(rep.TotalBill, true)} | المحصل {FmtN(rep.TotalCollected, true)} | الباقي {FmtN(rep.TotalRemaining, true)} | الاستهلاك {FmtN(rep.TotalUsage, true)}");
    }

    private void ShowReportShareMenu()
    {
        var options = new[] { "📄 مشاركة ملف PDF", "💬 مشاركة ملخص نصي عبر واتساب", "👁️ فتح معاينة PDF على الهاتف" };
        UiKit.DialogBuilder(this, _theme)
            .SetTitle("خيارات التقرير")
            .SetItems(options, (_, e) =>
            {
                if (e.Which == 0) ExportCurrentReportPdfAsync(viewDirectly: false);
                else if (e.Which == 1) ShareReportTextSummary();
                else if (e.Which == 2) ExportCurrentReportPdfAsync(viewDirectly: true);
            })
            .SetNegativeButton("إلغاء", (_, _) => { })
            .Show();
    }

    private void ShareReportTextSummary()
    {
        if (_lastReport == null)
        {
            RunAndDisplayReportAsync(() => ShareReportTextSummary());
            return;
        }
        var r = _lastReport;
        string summary = Fmt(
            $"*{_data.Settings.ProjectName}*\n" +
            $"📊 {r.Title} — {r.PeriodText}\n" +
            $"• العدد: {FmtN(r.RowCount)}\n" +
            $"• إجمالي المبلغ: {FmtN(r.TotalBill, true)} ريال\n" +
            $"• المحصل: {FmtN(r.TotalCollected, true)} ريال\n" +
            $"• الباقي: {FmtN(r.TotalRemaining, true)} ريال\n" +
            $"• إجمالي الاستهلاك: {FmtN(r.TotalUsage, true)} وحدة");
        SendMessageExternal("whatsapp", "", summary);
    }

    private void ExportCurrentReportPdfAsync(bool viewDirectly)
    {
        if (_lastReport == null)
        {
            RunAndDisplayReportAsync(() => ExportCurrentReportPdfAsync(viewDirectly));
            return;
        }
        var rep = _lastReport;
        ShowBusy("جاري إنشاء ملف PDF...");
        _ = Task.Run(() =>
        {
            try
            {
                string path = PdfReportGenerator.GenerateReportPdf(_db.ShareDir, _data.Settings.ProjectName, rep, ArabicDigits);
                RunOnUiThread(() =>
                {
                    HideBusy();
                    if (viewDirectly) ViewPdfFile(path);
                    else ShareFile(path, "application/pdf", Fmt(rep.Title), preferWhatsApp: false);
                });
            }
            catch (Exception ex)
            {
                RunOnUiThread(() =>
                {
                    HideBusy();
                    ShowToast("تعذر إنشاء PDF: " + ex.Message);
                });
            }
        });
    }

    // ==================== TAB 4: SETTLEMENTS & DISCONNECTED ====================
    private View BuildSettlementsTab()
    {
        var root = UiKit.VBox(this, 8);

        var kpiCard = UiKit.Card(this, _theme, 10, 8);
        kpiCard.AddView(UiKit.Label(this, "ملخص المفصولين والتسوية (تتجدد مبالغهم تلقائياً مع فاتورة كل شهر)", _theme.Text, 12.8f, true));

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

        var printBtn = UiKit.StyledBtn(this, "🖨️ تقريرهم PDF", _theme.Success, Color.White, 10, 12f);
        var plp = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f);
        plp.RightMargin = UiKit.Dp(this, 8);
        printBtn.LayoutParameters = plp;
        printBtn.Click += (_, _) =>
        {
            ShowBusy("جاري إنشاء تقرير PDF...");
            _ = Task.Run(() =>
            {
                try
                {
                    var rep = _db.BuildReport(new ReportRequest { ReportType = "settlements", SelectedCycle = "current", SortMode = "id" });
                    string path = PdfReportGenerator.GenerateReportPdf(_db.ShareDir, _data.Settings.ProjectName, rep, ArabicDigits);
                    RunOnUiThread(() =>
                    {
                        HideBusy();
                        ViewPdfFile(path);
                    });
                }
                catch (Exception ex)
                {
                    RunOnUiThread(() => { HideBusy(); ShowToast("خطأ: " + ex.Message); });
                }
            });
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
            FastScrollEnabled = _data.Settings.EnableFastScroll,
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
            OpenSearchableSubscriberPage("اختر مشتركاً (مفصول / تسوية)", sub => ShowSettlementEntryForm(new SettlementEntry
            {
                SubscriberId = sub.Id,
                Name = sub.Name,
                Village = sub.Village,
                Kind = "مفصول",
                Amount = sub.Paid > 0 ? Math.Max(0, sub.Remaining) : Math.Max(0, sub.Remaining > 0 ? sub.Remaining : sub.Bill),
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

        var amtInfo = UiKit.Label(this,
            Fmt($"المبلغ الحالي في الفاتورة: {FmtN(entry.Amount, true)} ريال (يتحدث تلقائياً مع كل شهر من نسخة المسؤول)"),
            _theme.Success, 12f, true);
        var ailp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent);
        ailp.TopMargin = UiKit.Dp(this, 6);
        amtInfo.LayoutParameters = ailp;
        box.AddView(amtInfo);

        var kindSp = UiKit.StyledSpinner(this, _theme, new List<string> { "مفصول", "تسوية" });
        kindSp.SetSelection(entry.Kind == "تسوية" ? 1 : 0);
        var klp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, UiKit.Dp(this, 44));
        klp.TopMargin = UiKit.Dp(this, 10);
        klp.BottomMargin = UiKit.Dp(this, 8);
        kindSp.LayoutParameters = klp;
        box.AddView(kindSp);

        var noteEt = UiKit.Input(this, _theme, "ملاحظة (اختياري)...");
        noteEt.Text = entry.Note;
        box.AddView(noteEt);

        var builder = UiKit.DialogBuilder(this, _theme)
            .SetTitle(isEdit ? "تعديل مفصول / تسوية" : "إضافة مفصول / تسوية")
            .SetView(box)
            .SetPositiveButton("حفظ", (_, _) =>
            {
                entry.Kind = kindSp.SelectedItemPosition == 1 ? "تسوية" : "مفصول";
                entry.Note = noteEt.Text?.Trim() ?? "";
                RunBackgroundTask("جاري الحفظ...", () => _db.UpsertSettlement(entry, _data.CycleYear, _data.CycleMonth));
            })
            .SetNegativeButton("إلغاء", (_, _) => { });

        if (isEdit)
        {
            builder.SetNeutralButton("إزالة (تفعيل المشترك)", (_, _) =>
            {
                RunBackgroundTask("جاري الإزالة...", () => _db.DeleteSettlement(entry.SubscriberId, _data.CycleYear, _data.CycleMonth));
            });
        }
        builder.Show();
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

    private void LaunchContactPicker(int subscriberId, bool saveToMainDb, Action? afterLinked = null)
    {
        _pendingContactSubId = subscriberId;
        _pendingContactSaveToMainDb = saveToMainDb;
        _pendingContactCallback = afterLinked;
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

    private async Task SyncContactsAsync(Action? onFinishedUi = null)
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

        ShowBusy("جاري فحص ومطابقة جهات الاتصال...");
        try
        {
            var stats = await Task.Run(() =>
            {
                var contacts = ContactsHelper.ReadAllContacts(this);
                return _db.ApplyContactLinks(contacts);
            });
            var fresh = await Task.Run(() => _db.GetBootstrapData());

            RunOnUiThread(() =>
            {
                HideBusy();
                _data = fresh;
                RefreshHeader();
                MarkAllDirty();
                RefreshTabIfDirty(_currentTab);
                ShowToast($"تم فحص {FmtN(stats.TotalPhoneContacts)} جهة: مطابق {FmtN(stats.MatchedByPhone)} | اقتراحات {FmtN(stats.SuggestedByName)}");
                onFinishedUi?.Invoke();
            });
        }
        catch (Exception ex)
        {
            BackupStorageHelper.AppendCrashLog(this, "SyncContactsAsync", ex);
            RunOnUiThread(() =>
            {
                HideBusy();
                ShowToast("تعذر فحص جهات الاتصال: " + ex.Message);
            });
        }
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

        if (requestCode == ReqPickArchiveDb)
        {
            var uri = data.Data;
            RunBackgroundTask("جاري استيراد الشهر للأرشيف...", () =>
            {
                string tmp = System.IO.Path.Combine(CacheDir!.AbsolutePath, "import_arch_temp.db");
                try
                {
                    using (var input = ContentResolver!.OpenInputStream(uri))
                    using (var output = new FileStream(tmp, FileMode.Create, FileAccess.Write))
                    {
                        if (input == null) return (false, "تعذر قراءة الملف المختار");
                        input.CopyTo(output);
                    }
                    return _db.ImportFileToArchive(tmp);
                }
                finally
                {
                    if (File.Exists(tmp)) try { File.Delete(tmp); } catch { }
                }
            });
        }
        else if (requestCode == ReqPickDb)
        {
            var uri = data.Data;
            RunRestoreMainDbTask("جاري استيراد قاعدة البيانات وفحص القراءات...", () =>
            {
                string tmp = System.IO.Path.Combine(CacheDir!.AbsolutePath, "import_temp.db");
                try
                {
                    using (var input = ContentResolver!.OpenInputStream(uri))
                    using (var output = new FileStream(tmp, FileMode.Create, FileAccess.Write))
                    {
                        if (input == null) return new RestoreDbResult { Ok = false, Message = "تعذر قراءة الملف المختار" };
                        input.CopyTo(output);
                    }
                    return _db.RestoreMainDatabaseFromFile(tmp);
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
            bool saveMain = _pendingContactSaveToMainDb;
            var cb = _pendingContactCallback;
            _pendingContactSubId = 0;
            _pendingContactCallback = null;
            var uri = data.Data;

            RunBackgroundTask("جاري ربط جهة الاتصال...", () =>
            {
                var picked = ContactsHelper.ReadContactFromUri(this, uri);
                if (string.IsNullOrEmpty(picked.Phone))
                    return (false, "جهة الاتصال لا تحتوي على رقم هاتف");
                string clean = ArabicUtils.NormalizePhoneLast9(picked.Phone);
                return _db.UpdateSubscriberPhone(new UpdatePhoneRequest
                {
                    Id = subId,
                    Phone = string.IsNullOrEmpty(clean) ? picked.Phone : clean,
                    ContactName = picked.Name,
                    MatchType = "manual",
                    SaveToMainDb = saveMain
                });
            }, () => cb?.Invoke());
        }
    }

    private string GetPrimarySupervisorPhone()
    {
        string rawPhones = (_data.Settings.SupervisorPhones ?? "").Trim();
        return rawPhones.Split(new[] { ',', '،', ';', ' ', '\n' }, StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? "";
    }

    private void SendTodaySummaryToSupervisors()
    {
        string firstPhone = GetPrimarySupervisorPhone();
        string summary = Fmt(
            $"*{_data.Settings.ProjectName}*\n" +
            $"📅 ملخص تحصيل اليوم ({DateTime.Now:yyyy-MM-dd})\n" +
            $"• المحصل اليوم: {FmtN(_data.TodayCollectedSum, true)} ريال ({FmtN(_data.TodayReceiptCount)} سند)\n" +
            $"• إجمالي تحصيل الدورة ({_data.CycleMonth}/{_data.CycleYear}): {FmtN(_data.CollectedSum, true)} من أصل {FmtN(_data.ActiveBillSum, true)} ريال");
        SendMessageExternal("whatsapp", firstPhone, summary);
    }

    private void SendDbToSupervisorWhatsApp()
    {
        string supPhone = GetPrimarySupervisorPhone();
        if (!ArabicUtils.IsValidPhone(supPhone))
        {
            ShowToast("يرجى حفظ رقم المشرف أولاً في حقل رقم المشرف أعلاه");
            return;
        }
        var res = _db.PrepareAdminExport(ArabicDigits);
        if (!res.Ok) { ShowToast(res.PathOrError); return; }
        ShareFileToWhatsAppPhone(res.PathOrError, "application/octet-stream", res.SummaryText, supPhone);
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

    private void ViewPdfFile(string filePath)
    {
        try
        {
            var uri = FatoratyFileProvider.GetUriForSharedFile(System.IO.Path.GetFileName(filePath));
            var intent = new Intent(Intent.ActionView);
            intent.SetDataAndType(uri, "application/pdf");
            intent.AddFlags(ActivityFlags.GrantReadUriPermission | ActivityFlags.NoHistory);
            StartActivity(Intent.CreateChooser(intent, "معاينة / طباعة ملف PDF"));
        }
        catch
        {
            ShareFile(filePath, "application/pdf", "تقرير فاتورتي PDF", preferWhatsApp: false);
        }
    }

    private void ShareFileToWhatsAppPhone(string filePath, string mimeType, string text, string targetPhone)
    {
        string waPhone = ArabicUtils.FormatYemenWhatsAppNumber(targetPhone);
        string? waPkg = FindInstalledWhatsApp();
        if (!string.IsNullOrEmpty(waPhone) && waPkg != null)
        {
            try
            {
                var uri = FatoratyFileProvider.GetUriForSharedFile(System.IO.Path.GetFileName(filePath));
                var intent = new Intent(Intent.ActionSend);
                intent.SetType(mimeType);
                intent.SetPackage(waPkg);
                intent.PutExtra("jid", waPhone + "@s.whatsapp.net");
                intent.PutExtra(Intent.ExtraStream, uri);
                if (!string.IsNullOrWhiteSpace(text))
                    intent.PutExtra(Intent.ExtraText, text);
                intent.AddFlags(ActivityFlags.GrantReadUriPermission);
                StartActivity(intent);
                return;
            }
            catch { }
        }
        ShareFile(filePath, mimeType, text, preferWhatsApp: true);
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
