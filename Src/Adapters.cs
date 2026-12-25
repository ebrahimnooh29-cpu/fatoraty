#pragma warning disable CA1422

using Android.Content;
using Android.Graphics;
using Android.Util;
using Android.Views;
using Android.Widget;

namespace FatoratyApp;

public sealed class CollectingAdapter : BaseAdapter
{
    private readonly Context _ctx;
    private AppTheme _theme;
    private bool _arabicDigits;
    private List<CollectingRow> _items = new();

    public CollectingAdapter(Context ctx, AppTheme theme, bool arabicDigits)
    {
        _ctx = ctx;
        _theme = theme;
        _arabicDigits = arabicDigits;
    }

    public void UpdateData(List<CollectingRow> items, AppTheme theme, bool arabicDigits)
    {
        _items = items;
        _theme = theme;
        _arabicDigits = arabicDigits;
        NotifyDataSetChanged();
    }

    public List<CollectingRow> CurrentItems => _items;
    public CollectingRow GetRow(int position) => _items[position];
    public override int Count => _items.Count;
    public override Java.Lang.Object GetItem(int position) => position;
    public override long GetItemId(int position) => _items[position].Id;

    private sealed class Holder : Java.Lang.Object
    {
        public TextView IdTv = null!;
        public TextView NameTv = null!;
        public TextView BillTv = null!;
        public TextView PaidTv = null!;
        public TextView RemTv = null!;
    }

    public override View GetView(int position, View? convertView, ViewGroup? parent)
    {
        Holder h;
        LinearLayout row;
        if (convertView is LinearLayout existing && existing.Tag is Holder eh)
        {
            row = existing;
            h = eh;
        }
        else
        {
            row = UiKit.HBox(_ctx);
            int pv = UiKit.Dp(_ctx, 10);
            int ph = UiKit.Dp(_ctx, 6);
            row.SetPadding(ph, pv, ph, pv);
            row.SetGravity(GravityFlags.CenterVertical);

            h = new Holder
            {
                IdTv = MakeCell(0.9f, GravityFlags.Center, false),
                NameTv = MakeCell(2.9f, GravityFlags.Right | GravityFlags.CenterVertical, false),
                BillTv = MakeCell(1.25f, GravityFlags.Center, false),
                PaidTv = MakeCell(1.25f, GravityFlags.Center, true),
                RemTv = MakeCell(1.25f, GravityFlags.Center, false)
            };
            row.AddView(h.IdTv);
            row.AddView(h.NameTv);
            row.AddView(h.BillTv);
            row.AddView(h.PaidTv);
            row.AddView(h.RemTv);
            row.Tag = h;
        }

        var item = _items[position];
        Color bg = item.State == "1"
            ? _theme.RowStopped
            : (position % 2 == 0 ? _theme.RowEven : _theme.RowOdd);
        row.SetBackgroundColor(bg);

        h.IdTv.SetTextColor(_theme.Muted);
        h.IdTv.Text = ArabicUtils.FormatNum(item.Id, _arabicDigits);

        string nameDisplay = item.Name;
        if (!string.IsNullOrEmpty(item.Note)) nameDisplay += " 📝";
        if (item.State == "1") nameDisplay += " (موقوف)";
        h.NameTv.SetTextColor(_theme.Text);
        h.NameTv.Text = nameDisplay;

        h.BillTv.SetTextColor(_theme.Text);
        h.BillTv.Text = ArabicUtils.FormatNum(item.Bill, _arabicDigits);

        if (item.Paid > 0)
        {
            h.PaidTv.SetTextColor(_theme.Success);
            h.PaidTv.Text = ArabicUtils.FormatNum(item.Paid, _arabicDigits);
        }
        else
        {
            h.PaidTv.SetTextColor(_theme.Muted);
            h.PaidTv.Text = "";
        }

        h.RemTv.SetTextColor(item.Remaining > 0 ? _theme.Text : _theme.Success);
        h.RemTv.Text = ArabicUtils.FormatNum(item.Remaining, _arabicDigits);

        return row;
    }

    private TextView MakeCell(float weight, GravityFlags gravity, bool bold)
    {
        var tv = new TextView(_ctx)
        {
            Gravity = gravity,
            LayoutParameters = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, weight)
        };
        tv.SetTextSize(ComplexUnitType.Sp, 12.5f);
        if (bold) tv.SetTypeface(Typeface.Default, TypefaceStyle.Bold);
        int pad = UiKit.Dp(_ctx, 2);
        tv.SetPadding(pad, 0, pad, 0);
        return tv;
    }
}

public sealed class ReadingAdapter : BaseAdapter
{
    private readonly Context _ctx;
    private AppTheme _theme;
    private bool _arabicDigits;
    private int _fallbackLimit;
    private List<ReadingRow> _items = new();

    public ReadingAdapter(Context ctx, AppTheme theme, bool arabicDigits, int fallbackLimit)
    {
        _ctx = ctx;
        _theme = theme;
        _arabicDigits = arabicDigits;
        _fallbackLimit = fallbackLimit;
    }

    public void UpdateData(List<ReadingRow> items, AppTheme theme, bool arabicDigits, int fallbackLimit)
    {
        _items = items;
        _theme = theme;
        _arabicDigits = arabicDigits;
        _fallbackLimit = fallbackLimit;
        NotifyDataSetChanged();
    }

    public List<ReadingRow> CurrentItems => _items;
    public ReadingRow GetRow(int position) => _items[position];
    public override int Count => _items.Count;
    public override Java.Lang.Object GetItem(int position) => position;
    public override long GetItemId(int position) => _items[position].Id;

    private sealed class Holder : Java.Lang.Object
    {
        public TextView IdTv = null!;
        public TextView NameTv = null!;
        public TextView PrevTv = null!;
        public TextView CurrTv = null!;
        public TextView UsageTv = null!;
    }

    public override View GetView(int position, View? convertView, ViewGroup? parent)
    {
        Holder h;
        LinearLayout row;
        if (convertView is LinearLayout existing && existing.Tag is Holder eh)
        {
            row = existing;
            h = eh;
        }
        else
        {
            row = UiKit.HBox(_ctx);
            int pv = UiKit.Dp(_ctx, 10);
            int ph = UiKit.Dp(_ctx, 6);
            row.SetPadding(ph, pv, ph, pv);
            row.SetGravity(GravityFlags.CenterVertical);

            h = new Holder
            {
                IdTv = MakeCell(0.9f, GravityFlags.Center, false),
                NameTv = MakeCell(3.0f, GravityFlags.Right | GravityFlags.CenterVertical, false),
                PrevTv = MakeCell(1.1f, GravityFlags.Center, false),
                CurrTv = MakeCell(1.1f, GravityFlags.Center, true),
                UsageTv = MakeCell(0.95f, GravityFlags.Center, true)
            };
            row.AddView(h.IdTv);
            row.AddView(h.NameTv);
            row.AddView(h.PrevTv);
            row.AddView(h.CurrTv);
            row.AddView(h.UsageTv);
            row.Tag = h;
        }

        var item = _items[position];
        bool isUnusual = item.CurrentReading.HasValue &&
            ArabicUtils.AnalyzeConsumption(item.HistoricalUsages, item.Usage, _fallbackLimit).IsUnusual;

        Color bg = item.State == "1"
            ? _theme.RowStopped
            : (isUnusual ? _theme.RowAnomaly : (position % 2 == 0 ? _theme.RowEven : _theme.RowOdd));
        row.SetBackgroundColor(bg);

        h.IdTv.SetTextColor(_theme.Muted);
        h.IdTv.Text = ArabicUtils.FormatNum(item.Id, _arabicDigits);

        string nm = item.Name;
        if (isUnusual) nm += " ⚠️";
        if (!string.IsNullOrEmpty(item.Note)) nm += " 📝";
        if (item.State == "1") nm += " (موقوف)";
        h.NameTv.SetTextColor(_theme.Text);
        h.NameTv.Text = nm;

        h.PrevTv.SetTextColor(_theme.Text);
        h.PrevTv.Text = ArabicUtils.FormatNum(item.PrevReading, _arabicDigits);

        if (item.CurrentReading.HasValue)
        {
            h.CurrTv.SetTextColor(_theme.Success);
            h.CurrTv.Text = ArabicUtils.FormatNum(item.CurrentReading.Value, _arabicDigits);
            h.UsageTv.SetTextColor(isUnusual ? _theme.Warning : _theme.Success);
            h.UsageTv.Text = ArabicUtils.FormatNum(item.Usage, _arabicDigits);
        }
        else
        {
            h.CurrTv.SetTextColor(_theme.Muted);
            h.CurrTv.Text = "—";
            h.UsageTv.SetTextColor(_theme.Muted);
            h.UsageTv.Text = "—";
        }

        return row;
    }

    private TextView MakeCell(float weight, GravityFlags gravity, bool bold)
    {
        var tv = new TextView(_ctx)
        {
            Gravity = gravity,
            LayoutParameters = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, weight)
        };
        tv.SetTextSize(ComplexUnitType.Sp, 12.5f);
        if (bold) tv.SetTypeface(Typeface.Default, TypefaceStyle.Bold);
        int pad = UiKit.Dp(_ctx, 2);
        tv.SetPadding(pad, 0, pad, 0);
        return tv;
    }
}

public sealed class ReportRowAdapter : BaseAdapter
{
    private readonly Context _ctx;
    private AppTheme _theme;
    private bool _arabicDigits;
    private string _reportType = "all";
    private List<ReportRowItem> _items = new();

    public ReportRowAdapter(Context ctx, AppTheme theme, bool arabicDigits)
    {
        _ctx = ctx;
        _theme = theme;
        _arabicDigits = arabicDigits;
    }

    public void UpdateData(List<ReportRowItem> items, string reportType, AppTheme theme, bool arabicDigits)
    {
        _items = items;
        _reportType = reportType;
        _theme = theme;
        _arabicDigits = arabicDigits;
        NotifyDataSetChanged();
    }

    public override int Count => _items.Count;
    public override Java.Lang.Object GetItem(int position) => position;
    public override long GetItemId(int position) => position;

    private sealed class Holder : Java.Lang.Object
    {
        public TextView C1 = null!;
        public TextView C2 = null!;
        public TextView C3 = null!;
        public TextView C4 = null!;
        public TextView C5 = null!;
    }

    public override View GetView(int position, View? convertView, ViewGroup? parent)
    {
        Holder h;
        LinearLayout row;
        if (convertView is LinearLayout existing && existing.Tag is Holder eh)
        {
            row = existing;
            h = eh;
        }
        else
        {
            row = UiKit.HBox(_ctx);
            int pv = UiKit.Dp(_ctx, 8);
            int ph = UiKit.Dp(_ctx, 5);
            row.SetPadding(ph, pv, ph, pv);
            row.SetGravity(GravityFlags.CenterVertical);

            h = new Holder
            {
                C1 = MakeCell(1.05f, GravityFlags.Center, false),
                C2 = MakeCell(2.45f, GravityFlags.Right | GravityFlags.CenterVertical, false),
                C3 = MakeCell(1.1f, GravityFlags.Center, false),
                C4 = MakeCell(1.1f, GravityFlags.Center, true),
                C5 = MakeCell(1.1f, GravityFlags.Center, false)
            };
            row.AddView(h.C1);
            row.AddView(h.C2);
            row.AddView(h.C3);
            row.AddView(h.C4);
            row.AddView(h.C5);
            row.Tag = h;
        }

        var item = _items[position];
        row.SetBackgroundColor(position % 2 == 0 ? _theme.RowEven : _theme.RowOdd);

        if (_reportType == "single")
        {
            string cycText = $"{item.Month}/{item.Year}";
            if (!string.IsNullOrEmpty(item.KindLabel)) cycText += $"\n({item.KindLabel})";
            h.C1.SetTextColor(!string.IsNullOrEmpty(item.KindLabel) ? _theme.Danger : _theme.Text);
            h.C1.Text = ArabicUtils.FormatDisplay(cycText, _arabicDigits);

            // Clean RTL arrow from Previous (right) <- Current (left) without "ق:" prefix
            string prevR = ArabicUtils.FormatNum(item.PrevReading, _arabicDigits);
            string curR = item.CurrentReading.HasValue ? ArabicUtils.FormatNum(item.CurrentReading.Value, _arabicDigits) : "—";
            string usgR = ArabicUtils.FormatNum(item.Usage, _arabicDigits);
            h.C2.SetTextColor(_theme.Text);
            h.C2.Text = $"\u200F{prevR} \u200F← \u200F{curR}  (\u200E+{usgR})";

            h.C3.SetTextColor(_theme.Text);
            h.C3.Text = ArabicUtils.FormatNum(item.Bill, _arabicDigits);
            h.C4.SetTextColor(_theme.Success);
            h.C4.Text = ArabicUtils.FormatNum(item.Paid, _arabicDigits);
            h.C5.SetTextColor(item.Remaining > 0 ? _theme.Danger : _theme.Success);
            h.C5.Text = ArabicUtils.FormatNum(item.Remaining, _arabicDigits);
        }
        else if (_reportType == "settlements")
        {
            h.C1.SetTextColor(_theme.Muted);
            h.C1.Text = ArabicUtils.FormatNum(item.SubscriberId, _arabicDigits);
            h.C2.SetTextColor(_theme.Text);
            string nm = item.Name + (item.Year > 0 && !string.IsNullOrEmpty(item.Month) ? $" ({ArabicUtils.FormatDisplay($"{item.Month}/{item.Year}", _arabicDigits)})" : "");
            h.C2.Text = nm;
            h.C3.SetTextColor(_theme.Muted);
            h.C3.Text = item.Village;
            h.C4.SetTextColor(item.KindLabel == "مفصول" ? _theme.Danger : _theme.Warning);
            h.C4.Text = item.KindLabel;
            h.C5.SetTextColor(_theme.Text);
            h.C5.Text = ArabicUtils.FormatNum(item.Bill, _arabicDigits, true);
        }
        else
        {
            h.C1.SetTextColor(_theme.Muted);
            h.C1.Text = ArabicUtils.FormatNum(item.SubscriberId, _arabicDigits);
            h.C2.SetTextColor(_theme.Text);
            h.C2.Text = item.Name + (item.Usage > 0 ? $" ({ArabicUtils.FormatNum(item.Usage, _arabicDigits)})" : "");
            h.C3.SetTextColor(_theme.Text);
            h.C3.Text = ArabicUtils.FormatNum(item.Bill, _arabicDigits);
            h.C4.SetTextColor(_theme.Success);
            h.C4.Text = ArabicUtils.FormatNum(item.Paid, _arabicDigits);
            h.C5.SetTextColor(item.Remaining > 0 ? _theme.Danger : _theme.Success);
            h.C5.Text = ArabicUtils.FormatNum(item.Remaining, _arabicDigits);
        }

        return row;
    }

    private TextView MakeCell(float weight, GravityFlags gravity, bool bold)
    {
        var tv = new TextView(_ctx)
        {
            Gravity = gravity,
            LayoutParameters = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, weight)
        };
        tv.SetTextSize(ComplexUnitType.Sp, 11.8f);
        if (bold) tv.SetTypeface(Typeface.Default, TypefaceStyle.Bold);
        int pad = UiKit.Dp(_ctx, 2);
        tv.SetPadding(pad, 0, pad, 0);
        return tv;
    }
}

public sealed class SettlementAdapter : BaseAdapter
{
    private readonly Context _ctx;
    private AppTheme _theme;
    private bool _arabicDigits;
    private List<SettlementEntry> _items = new();

    public SettlementAdapter(Context ctx, AppTheme theme, bool arabicDigits)
    {
        _ctx = ctx;
        _theme = theme;
        _arabicDigits = arabicDigits;
    }

    public void UpdateData(List<SettlementEntry> items, AppTheme theme, bool arabicDigits)
    {
        _items = items;
        _theme = theme;
        _arabicDigits = arabicDigits;
        NotifyDataSetChanged();
    }

    public SettlementEntry GetRow(int position) => _items[position];
    public override int Count => _items.Count;
    public override Java.Lang.Object GetItem(int position) => position;
    public override long GetItemId(int position) => _items[position].SubscriberId;

    private sealed class Holder : Java.Lang.Object
    {
        public TextView IdTv = null!;
        public TextView NameTv = null!;
        public TextView KindTv = null!;
        public TextView AmtTv = null!;
    }

    public override View GetView(int position, View? convertView, ViewGroup? parent)
    {
        Holder h;
        LinearLayout row;
        if (convertView is LinearLayout existing && existing.Tag is Holder eh)
        {
            row = existing;
            h = eh;
        }
        else
        {
            row = UiKit.HBox(_ctx);
            int pv = UiKit.Dp(_ctx, 10);
            int ph = UiKit.Dp(_ctx, 6);
            row.SetPadding(ph, pv, ph, pv);
            row.SetGravity(GravityFlags.CenterVertical);

            h = new Holder
            {
                IdTv = MakeCell(0.9f, GravityFlags.Center, false),
                NameTv = MakeCell(2.8f, GravityFlags.Right | GravityFlags.CenterVertical, false),
                KindTv = MakeCell(1.2f, GravityFlags.Center, true),
                AmtTv = MakeCell(1.4f, GravityFlags.Center, true)
            };
            row.AddView(h.IdTv);
            row.AddView(h.NameTv);
            row.AddView(h.KindTv);
            row.AddView(h.AmtTv);
            row.Tag = h;
        }

        var item = _items[position];
        row.SetBackgroundColor(position % 2 == 0 ? _theme.RowEven : _theme.RowOdd);

        h.IdTv.SetTextColor(_theme.Muted);
        h.IdTv.Text = ArabicUtils.FormatNum(item.SubscriberId, _arabicDigits);

        string nm = item.Name + (string.IsNullOrEmpty(item.Village) ? "" : $"\n{item.Village}");
        h.NameTv.SetTextColor(_theme.Text);
        h.NameTv.Text = nm;

        h.KindTv.SetTextColor(item.Kind == "مفصول" ? _theme.Danger : _theme.Warning);
        h.KindTv.Text = item.Kind;

        h.AmtTv.SetTextColor(_theme.Text);
        h.AmtTv.Text = ArabicUtils.FormatNum(item.Amount, _arabicDigits, true);

        return row;
    }

    private TextView MakeCell(float weight, GravityFlags gravity, bool bold)
    {
        var tv = new TextView(_ctx)
        {
            Gravity = gravity,
            LayoutParameters = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, weight)
        };
        tv.SetTextSize(ComplexUnitType.Sp, 12.5f);
        if (bold) tv.SetTypeface(Typeface.Default, TypefaceStyle.Bold);
        int pad = UiKit.Dp(_ctx, 2);
        tv.SetPadding(pad, 0, pad, 0);
        return tv;
    }
}

public sealed class CustomSortAdapter : BaseAdapter
{
    private readonly Context _ctx;
    private readonly AppTheme _theme;
    private readonly bool _arabicDigits;
    private List<(CollectingRow Row, int GlobalPos)> _items = new();
    private int _selectedSubId;

    public CustomSortAdapter(Context ctx, AppTheme theme, bool arabicDigits)
    {
        _ctx = ctx;
        _theme = theme;
        _arabicDigits = arabicDigits;
    }

    public void UpdateData(List<(CollectingRow Row, int GlobalPos)> items, int selectedSubId)
    {
        _items = items;
        _selectedSubId = selectedSubId;
        NotifyDataSetChanged();
    }

    public override int Count => _items.Count;
    public override Java.Lang.Object GetItem(int position) => position;
    public override long GetItemId(int position) => _items[position].Row.Id;

    private sealed class Holder : Java.Lang.Object
    {
        public LinearLayout Box = null!;
        public TextView PosTv = null!;
        public TextView NameTv = null!;
        public TextView BadgeTv = null!;
    }

    public override View GetView(int position, View? convertView, ViewGroup? parent)
    {
        Holder h;
        LinearLayout outer;
        if (convertView is LinearLayout existing && existing.Tag is Holder eh)
        {
            outer = existing;
            h = eh;
        }
        else
        {
            outer = UiKit.VBox(_ctx);
            int op = UiKit.Dp(_ctx, 3);
            outer.SetPadding(op, op, op, op);

            var box = UiKit.HBox(_ctx);
            int ph = UiKit.Dp(_ctx, 10), pv = UiKit.Dp(_ctx, 10);
            box.SetPadding(ph, pv, ph, pv);
            box.SetGravity(GravityFlags.CenterVertical);

            var posTv = UiKit.Label(_ctx, "", _theme.Muted, 12.5f, true, GravityFlags.Center);
            var plp = new LinearLayout.LayoutParams(UiKit.Dp(_ctx, 38), ViewGroup.LayoutParams.WrapContent);
            plp.LeftMargin = UiKit.Dp(_ctx, 6);
            posTv.LayoutParameters = plp;

            var nameTv = UiKit.Label(_ctx, "", _theme.Text, 13f, false);
            nameTv.LayoutParameters = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f);

            var badgeTv = UiKit.Badge(_ctx, "محدد ✓", _theme.Primary, Color.White);
            var blp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.WrapContent, ViewGroup.LayoutParams.WrapContent);
            blp.RightMargin = UiKit.Dp(_ctx, 6);
            badgeTv.LayoutParameters = blp;

            box.AddView(posTv);
            box.AddView(nameTv);
            box.AddView(badgeTv);
            outer.AddView(box, new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent));

            h = new Holder { Box = box, PosTv = posTv, NameTv = nameTv, BadgeTv = badgeTv };
            outer.Tag = h;
        }

        var entry = _items[position];
        bool isSel = entry.Row.Id == _selectedSubId;

        h.PosTv.Text = ArabicUtils.FormatNum(entry.GlobalPos, _arabicDigits);
        h.NameTv.Text = ArabicUtils.FormatDisplay(
            $"{entry.Row.Name} ({ArabicUtils.FormatNum(entry.Row.Id, _arabicDigits)}) — {entry.Row.Village}",
            _arabicDigits);

        if (isSel)
        {
            h.Box.Background = UiKit.RoundedBg(_ctx, _theme.RowSelectedBg, 10, _theme.Primary, 2);
            h.PosTv.SetTextColor(_theme.Primary);
            h.NameTv.SetTextColor(_theme.IsDark ? Color.White : _theme.PrimaryDark);
            h.NameTv.SetTypeface(Typeface.Default, TypefaceStyle.Bold);
            h.BadgeTv.Visibility = ViewStates.Visible;
        }
        else
        {
            h.Box.Background = UiKit.RoundedBg(_ctx, position % 2 == 0 ? _theme.RowEven : _theme.RowOdd, 8, _theme.Border, 1);
            h.PosTv.SetTextColor(_theme.Muted);
            h.NameTv.SetTextColor(_theme.Text);
            h.NameTv.SetTypeface(Typeface.Default, TypefaceStyle.Normal);
            h.BadgeTv.Visibility = ViewStates.Gone;
        }

        return outer;
    }
}
