#pragma warning disable CA1422

using Android.App;
using Android.Content;
using Android.Graphics;
using Android.Graphics.Drawables;
using Android.Text;
using Android.Util;
using Android.Views;
using Android.Views.InputMethods;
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
    public Color RowAnomaly { get; }
    public Color RowSelectedBg { get; }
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
            RowAnomaly = Color.ParseColor("#3D2E14");
            RowSelectedBg = Color.ParseColor("#312E81");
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
            RowAnomaly = Color.ParseColor("#FEF3C7");
            RowSelectedBg = Color.ParseColor("#DBEAFE");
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

    public static void HideKeyboard(Activity activity)
    {
        try
        {
            var imm = activity.GetSystemService(Context.InputMethodService) as InputMethodManager;
            var token = activity.CurrentFocus?.WindowToken ?? activity.Window?.DecorView?.WindowToken;
            if (imm != null && token != null)
                imm.HideSoftInputFromWindow(token, 0);
        }
        catch { }
    }

    public static void ShowKeyboardFor(Context ctx, EditText editText)
    {
        try
        {
            editText.RequestFocus();
            editText.PostDelayed(() =>
            {
                try
                {
                    var imm = ctx.GetSystemService(Context.InputMethodService) as InputMethodManager;
                    imm?.ShowSoftInput(editText, ShowFlags.Implicit);
                }
                catch { }
            }, 120);
        }
        catch { }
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
            LayoutDirection = Android.Views.LayoutDirection.Rtl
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
            LayoutDirection = Android.Views.LayoutDirection.Rtl,
            BaselineAligned = false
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
        if (bold) tv.SetTypeface(Typeface.Default, TypefaceStyle.Bold);
        return tv;
    }

    public static EditText Input(Context ctx, AppTheme t, string hint, InputTypes inputType = InputTypes.ClassText)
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
        int ph = Dp(ctx, 10), pv = Dp(ctx, 9);
        et.SetPadding(ph, pv, ph, pv);
        return et;
    }

    public static Button StyledBtn(Context ctx, string text, Color bg, Color fg, int radiusDp = 10, float sp = 12.5f)
    {
        var btn = new Button(ctx)
        {
            Text = text
        };
        btn.SetAllCaps(false);
        btn.SetTextColor(fg);
        btn.SetTextSize(ComplexUnitType.Sp, sp);
        btn.SetTypeface(Typeface.Default, TypefaceStyle.Bold);
        btn.Background = RoundedBg(ctx, bg, radiusDp);
        int ph = Dp(ctx, 11), pv = Dp(ctx, 8);
        btn.SetPadding(ph, pv, ph, pv);
        btn.SetMinHeight(Dp(ctx, 38));
        btn.SetMinimumHeight(Dp(ctx, 38));
        return btn;
    }

    public static TextView Badge(Context ctx, string text, Color bg, Color fg, Color? border = null)
    {
        var tv = Label(ctx, text, fg, 10.5f, true, GravityFlags.Center);
        tv.Background = RoundedBg(ctx, bg, 10, border, 1);
        int ph = Dp(ctx, 7), pv = Dp(ctx, 3);
        tv.SetPadding(ph, pv, ph, pv);
        return tv;
    }

    public static TextView Chip(Context ctx, AppTheme t, string text, bool active, Color? customActiveBg = null)
    {
        var tv = new TextView(ctx)
        {
            Text = text,
            Gravity = GravityFlags.Center
        };
        tv.SetTextSize(ComplexUnitType.Sp, 12f);
        tv.SetTypeface(Typeface.Default, active ? TypefaceStyle.Bold : TypefaceStyle.Normal);
        Color activeBg = customActiveBg ?? t.Primary;
        tv.SetTextColor(active ? Color.White : t.Text);
        tv.Background = RoundedBg(ctx, active ? activeBg : t.CardAlt, 18, active ? activeBg : t.Border, 1);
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
        int ph = Dp(ctx, 8), pv = Dp(ctx, 2);
        sp.SetPadding(ph, pv, ph, pv);
        sp.SetMinimumHeight(Dp(ctx, 44));
        sp.Adapter = new ThemedSpinnerAdapter(ctx, t, items);
        return sp;
    }

    public static void SetSpinnerItems(Context ctx, AppTheme t, Spinner sp, List<string> items, int selectedIdx = 0)
    {
        sp.Adapter = new ThemedSpinnerAdapter(ctx, t, items);
        if (items.Count > 0)
            sp.SetSelection(Math.Clamp(selectedIdx, 0, items.Count - 1), false);
        sp.RequestLayout();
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
            tv.SetTextSize(ComplexUnitType.Sp, 12.2f);
            tv.SetSingleLine(true);
            tv.SetMaxLines(1);
            tv.Ellipsize = TextUtils.TruncateAt.End;
            tv.Gravity = GravityFlags.Right | GravityFlags.CenterVertical;
            tv.SetHeight(Dp(_ctx, 40));
            int ph = Dp(_ctx, 6);
            tv.SetPadding(ph, 0, ph, 0);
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
            int ph = Dp(_ctx, 12), pv = Dp(_ctx, 11);
            tv.SetPadding(ph, pv, ph, pv);
            return tv;
        }
    }
}
