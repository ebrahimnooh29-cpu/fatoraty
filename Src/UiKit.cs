#pragma warning disable CA1422

using Android.App;
using Android.Content;
using Android.Graphics;
using Android.Graphics.Drawables;
using Android.Util;
using Android.Views;
using Android.Widget;

namespace FatoratyApp;

public sealed class AppTheme
{
    public bool IsDark { get; }
    public Color Bg { get; }
    public Color Card { get; }
    public Color CardAlt { get; }
    public Color Border { get; }
    public Color Text { get; }
    public Color Muted { get; }
    public Color Primary { get; }
    public Color PrimaryDark { get; }
    public Color Success { get; }
    public Color Warning { get; }
    public Color Danger { get; }
    public Color TableHeader { get; }
    public Color RowEven { get; }
    public Color RowOdd { get; }
    public Color RowStopped { get; }
    public Color NavBg { get; }

    public AppTheme(bool dark)
    {
        IsDark = dark;
        if (dark)
        {
            Bg = Color.ParseColor("#0F172A");
            Card = Color.ParseColor("#1E293B");
            CardAlt = Color.ParseColor("#162033");
            Border = Color.ParseColor("#334155");
            Text = Color.ParseColor("#F8FAFC");
            Muted = Color.ParseColor("#94A3B8");
            Primary = Color.ParseColor("#4F46E5");
            PrimaryDark = Color.ParseColor("#3730A3");
            Success = Color.ParseColor("#10B981");
            Warning = Color.ParseColor("#F59E0B");
            Danger = Color.ParseColor("#EF4444");
            TableHeader = Color.ParseColor("#273469");
            RowEven = Color.ParseColor("#1B2A4A");
            RowOdd = Color.ParseColor("#16223C");
            RowStopped = Color.ParseColor("#3B1D24");
            NavBg = Color.ParseColor("#131C31");
        }
        else
        {
            Bg = Color.ParseColor("#F1F5F9");
            Card = Color.ParseColor("#FFFFFF");
            CardAlt = Color.ParseColor("#F8FAFC");
            Border = Color.ParseColor("#CBD5E1");
            Text = Color.ParseColor("#0F172A");
            Muted = Color.ParseColor("#475569");
            Primary = Color.ParseColor("#4338CA");
            PrimaryDark = Color.ParseColor("#312E81");
            Success = Color.ParseColor("#059669");
            Warning = Color.ParseColor("#D97706");
            Danger = Color.ParseColor("#DC2626");
            TableHeader = Color.ParseColor("#3B55C6");
            RowEven = Color.ParseColor("#FFFFFF");
            RowOdd = Color.ParseColor("#F8FAFC");
            RowStopped = Color.ParseColor("#FEE2E2");
            NavBg = Color.ParseColor("#FFFFFF");
        }
    }
}

public static class UiKit
{
    public static int Dp(Context ctx, int dp)
    {
        float density = ctx.Resources?.DisplayMetrics?.Density ?? 2f;
        return (int)(dp * density + 0.5f);
    }

    public static AlertDialog.Builder DialogBuilder(Context ctx, AppTheme t)
    {
        int style = t.IsDark
            ? Android.Resource.Style.ThemeDeviceDefaultDialogAlert
            : Android.Resource.Style.ThemeDeviceDefaultLightDialogAlert;
        return new AlertDialog.Builder(ctx, style);
    }

    public static GradientDrawable RoundedBg(Context ctx, Color fill, int radiusDp = 12, Color? stroke = null, int strokeDp = 1)
    {
        var gd = new GradientDrawable();
        gd.SetColor(fill);
        gd.SetCornerRadius(Dp(ctx, radiusDp));
        if (stroke.HasValue)
            gd.SetStroke(Dp(ctx, strokeDp), stroke.Value);
        return gd;
    }

    public static GradientDrawable GradientBg(Context ctx, Color start, Color end, int radiusDp = 0)
    {
        var gd = new GradientDrawable(GradientDrawable.Orientation.TlBr, new int[] { start.ToArgb(), end.ToArgb() });
        if (radiusDp > 0) gd.SetCornerRadius(Dp(ctx, radiusDp));
        return gd;
    }

    public static LinearLayout VBox(Context ctx, int padDp = 0)
    {
        var ll = new LinearLayout(ctx)
        {
            Orientation = Android.Widget.Orientation.Vertical,
            LayoutDirection = LayoutDirection.Rtl
        };
        if (padDp > 0)
        {
            int p = Dp(ctx, padDp);
            ll.SetPadding(p, p, p, p);
        }
        return ll;
    }

    public static LinearLayout DialogBox(Context ctx, AppTheme t, int padDp = 14)
    {
        var ll = VBox(ctx, padDp);
        ll.SetBackgroundColor(t.Card);
        return ll;
    }

    public static LinearLayout HBox(Context ctx, int padDp = 0)
    {
        var ll = new LinearLayout(ctx)
        {
            Orientation = Android.Widget.Orientation.Horizontal,
            LayoutDirection = LayoutDirection.Rtl
        };
        if (padDp > 0)
        {
            int p = Dp(ctx, padDp);
            ll.SetPadding(p, p, p, p);
        }
        return ll;
    }

    public static LinearLayout Card(Context ctx, AppTheme t, int padDp = 10, int bottomMarginDp = 8)
    {
        var ll = VBox(ctx, padDp);
        ll.Background = RoundedBg(ctx, t.Card, 12, t.Border, 1);
        var lp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent);
        lp.BottomMargin = Dp(ctx, bottomMarginDp);
        ll.LayoutParameters = lp;
        return ll;
    }

    public static TextView Label(Context ctx, string text, Color color, float sp = 13f, bool bold = false, GravityFlags gravity = GravityFlags.Right | GravityFlags.CenterVertical)
    {
        var tv = new TextView(ctx)
        {
            Text = text,
            Gravity = gravity
        };
        tv.SetTextColor(color);
        tv.SetTextSize(ComplexUnitType.Sp, sp);
        if (bold) tv.SetTypeface(Typeface.Create(Typeface.Default ?? Typeface.SansSerif, TypefaceStyle.Bold));
        return tv;
    }

    public static EditText Input(Context ctx, AppTheme t, string hint, Android.Text.InputTypes inputType = Android.Text.InputTypes.ClassText)
    {
        var et = new EditText(ctx)
        {
            Hint = hint,
            InputType = inputType,
            Gravity = GravityFlags.Right | GravityFlags.CenterVertical
        };
        et.SetSingleLine(true);
        et.SetTextColor(t.Text);
        et.SetHintTextColor(t.Muted);
        et.SetTextSize(ComplexUnitType.Sp, 13.5f);
        et.Background = RoundedBg(ctx, t.CardAlt, 10, t.Border, 1);
        int ph = Dp(ctx, 10), pv = Dp(ctx, 8);
        et.SetPadding(ph, pv, ph, pv);
        return et;
    }

    public static Button StyledBtn(Context ctx, string text, Color bg, Color fg, int radiusDp = 10, float sp = 12.5f)
    {
        var btn = new Button(ctx)
        {
            Text = text,
            AllCaps = false
        };
        btn.SetTextColor(fg);
        btn.SetTextSize(ComplexUnitType.Sp, sp);
        btn.SetTypeface(Typeface.Create(Typeface.Default ?? Typeface.SansSerif, TypefaceStyle.Bold));
        btn.Background = RoundedBg(ctx, bg, radiusDp);
        int ph = Dp(ctx, 12), pv = Dp(ctx, 7);
        btn.SetPadding(ph, pv, ph, pv);
        btn.SetMinHeight(Dp(ctx, 36));
        btn.SetMinimumHeight(Dp(ctx, 36));
        return btn;
    }

    public static TextView Chip(Context ctx, AppTheme t, string text, bool active)
    {
        var tv = new TextView(ctx)
        {
            Text = text,
            Gravity = GravityFlags.Center
        };
        tv.SetTextSize(ComplexUnitType.Sp, 12f);
        tv.SetTypeface(Typeface.Create(Typeface.Default ?? Typeface.SansSerif, active ? TypefaceStyle.Bold : TypefaceStyle.Normal));
        tv.SetTextColor(active ? Color.White : t.Text);
        tv.Background = RoundedBg(ctx, active ? t.Primary : t.CardAlt, 18, active ? t.Primary : t.Border, 1);
        int ph = Dp(ctx, 12), pv = Dp(ctx, 6);
        tv.SetPadding(ph, pv, ph, pv);
        var lp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.WrapContent, ViewGroup.LayoutParams.WrapContent);
        lp.LeftMargin = Dp(ctx, 6);
        tv.LayoutParameters = lp;
        return tv;
    }

    public static Spinner StyledSpinner(Context ctx, AppTheme t, List<string> items)
    {
        var sp = new Spinner(ctx);
        sp.Background = RoundedBg(ctx, t.CardAlt, 10, t.Border, 1);
        int ph = Dp(ctx, 8), pv = Dp(ctx, 4);
        sp.SetPadding(ph, pv, ph, pv);
        sp.Adapter = new ThemedSpinnerAdapter(ctx, t, items);
        return sp;
    }

    public static void SetSpinnerItems(Context ctx, AppTheme t, Spinner sp, List<string> items, int selectedIdx = 0)
    {
        sp.Adapter = new ThemedSpinnerAdapter(ctx, t, items);
        if (items.Count > 0)
            sp.SetSelection(Math.Clamp(selectedIdx, 0, items.Count - 1), false);
    }

    public static BaseAdapter SimpleListAdapter(Context ctx, AppTheme t, List<string> items)
    {
        return new ThemedListAdapter(ctx, t, items);
    }

    private sealed class ThemedListAdapter : BaseAdapter
    {
        private readonly Context _ctx;
        private readonly AppTheme _theme;
        private readonly List<string> _items;

        public ThemedListAdapter(Context ctx, AppTheme theme, List<string> items)
        {
            _ctx = ctx;
            _theme = theme;
            _items = items;
        }

        public override int Count => _items.Count;
        public override Java.Lang.Object GetItem(int position) => new Java.Lang.String(_items[position]);
        public override long GetItemId(int position) => position;

        public override View GetView(int position, View? convertView, ViewGroup? parent)
        {
            var tv = convertView as TextView ?? new TextView(_ctx);
            tv.Text = _items[position];
            tv.SetTextColor(_theme.Text);
            tv.SetBackgroundColor(position % 2 == 0 ? _theme.RowEven : _theme.RowOdd);
            tv.SetTextSize(ComplexUnitType.Sp, 13f);
            tv.Gravity = GravityFlags.Right | GravityFlags.CenterVertical;
            int ph = Dp(_ctx, 10), pv = Dp(_ctx, 10);
            tv.SetPadding(ph, pv, ph, pv);
            return tv;
        }
    }

    private sealed class ThemedSpinnerAdapter : BaseAdapter
    {
        private readonly Context _ctx;
        private readonly AppTheme _theme;
        private readonly List<string> _items;

        public ThemedSpinnerAdapter(Context ctx, AppTheme theme, List<string> items)
        {
            _ctx = ctx;
            _theme = theme;
            _items = items;
        }

        public override int Count => _items.Count;
        public override Java.Lang.Object GetItem(int position) => new Java.Lang.String(_items[position]);
        public override long GetItemId(int position) => position;

        public override View GetView(int position, View? convertView, ViewGroup? parent)
        {
            var tv = convertView as TextView ?? new TextView(_ctx);
            tv.Text = _items[position];
            tv.SetTextColor(_theme.Text);
            tv.SetTextSize(ComplexUnitType.Sp, 12.5f);
            tv.Gravity = GravityFlags.Right | GravityFlags.CenterVertical;
            int p = Dp(_ctx, 6);
            tv.SetPadding(p, p, p, p);
            return tv;
        }

        public override View GetDropDownView(int position, View? convertView, ViewGroup? parent)
        {
            var tv = convertView as TextView ?? new TextView(_ctx);
            tv.Text = _items[position];
            tv.SetTextColor(_theme.Text);
            tv.SetBackgroundColor(_theme.Card);
            tv.SetTextSize(ComplexUnitType.Sp, 13.5f);
            tv.Gravity = GravityFlags.Right | GravityFlags.CenterVertical;
            int ph = Dp(_ctx, 12), pv = Dp(_ctx, 10);
            tv.SetPadding(ph, pv, ph, pv);
            return tv;
        }
    }
}
