using System.Globalization;
using System.Text;

namespace FatoratyApp;

public static class ArabicUtils
{
    private static readonly char[] ArabicIndicDigits = { '٠', '١', '٢', '٣', '٤', '٥', '٦', '٧', '٨', '٩' };

    public static string ToArabicIndic(string? input)
    {
        if (string.IsNullOrEmpty(input)) return "";
        var sb = new StringBuilder(input.Length);
        foreach (char c in input)
        {
            if (c >= '0' && c <= '9') sb.Append(ArabicIndicDigits[c - '0']);
            else if (c >= '۰' && c <= '۹') sb.Append(ArabicIndicDigits[c - '۰']);
            else sb.Append(c);
        }
        return sb.ToString();
    }

    public static string ToAsciiDigits(string? input)
    {
        if (string.IsNullOrEmpty(input)) return "";
        var sb = new StringBuilder(input.Length);
        foreach (char c in input)
        {
            if (c >= '٠' && c <= '٩') sb.Append((char)('0' + (c - '٠')));
            else if (c >= '۰' && c <= '۹') sb.Append((char)('0' + (c - '۰')));
            else sb.Append(c);
        }
        return sb.ToString();
    }

    public static string FormatDisplay(string? text, bool arabicDigits)
    {
        if (string.IsNullOrEmpty(text)) return "";
        return arabicDigits ? ToArabicIndic(text) : ToAsciiDigits(text);
    }

    public static string FormatNum(long value, bool arabicDigits, bool thousands = false)
    {
        string raw = thousands
            ? value.ToString("N0", CultureInfo.InvariantCulture)
            : value.ToString(CultureInfo.InvariantCulture);
        return arabicDigits ? ToArabicIndic(raw) : raw;
    }

    public static string FormatPercent(double value, bool arabicDigits)
    {
        string raw = value.ToString("0.0", CultureInfo.InvariantCulture) + "%";
        return arabicDigits ? ToArabicIndic(raw) : raw;
    }

    // Preserved strictly for SQLite DB compatibility with admin app
    public static string FormatArabicTimestamp(DateTime dt) => ToArabicIndic(dt.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture));
    public static string FormatArabicDate(DateTime dt) => ToArabicIndic(dt.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));

    public static string ExtractIsoDate(string? rawDate)
    {
        string ascii = ToAsciiDigits(rawDate).Trim();
        if (ascii.Length >= 10 && ascii[4] == '-' && ascii[7] == '-')
            return ascii.Substring(0, 10);
        return "";
    }

    public static string NormalizePhoneLast9(string? phone)
    {
        if (string.IsNullOrWhiteSpace(phone)) return "";
        string ascii = ToAsciiDigits(phone);
        var digits = new StringBuilder();
        foreach (char c in ascii)
        {
            if (c >= '0' && c <= '9') digits.Append(c);
        }
        string d = digits.ToString();
        if (d.StartsWith("00967")) d = d.Substring(5);
        else if (d.StartsWith("967") && d.Length >= 12) d = d.Substring(3);
        while (d.StartsWith("0") && d.Length > 9) d = d.Substring(1);
        if (d.Length > 9) d = d.Substring(d.Length - 9);
        return d;
    }

    public static string FormatYemenWhatsAppNumber(string? phone)
    {
        string last9 = NormalizePhoneLast9(phone);
        if (string.IsNullOrEmpty(last9)) return "";
        if (last9.Length == 9 && last9.StartsWith("7")) return "967" + last9;
        return last9;
    }

    public static bool IsValidPhone(string? phone)
    {
        string d = NormalizePhoneLast9(phone);
        if (d.Length < 7) return false;
        return d.Any(c => c != '0');
    }

    private static string StripAlPrefix(string w)
    {
        if (w.Length >= 4 && w.StartsWith("ال")) return w.Substring(2);
        return w;
    }

    public static string NormalizeArabicName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name)) return "";
        string ascii = ToAsciiDigits(name.Trim());
        var sb = new StringBuilder(ascii.Length);
        foreach (char c in ascii)
        {
            if (c >= '\u064B' && c <= '\u065F') continue;
            if (c == '\u0640') continue;
            if (char.IsPunctuation(c) || char.IsSymbol(c))
            {
                sb.Append(' ');
                continue;
            }
            char mapped = c switch
            {
                'أ' or 'إ' or 'آ' or 'ٱ' => 'ا',
                'ة' => 'ه',
                'ى' => 'ي',
                'ؤ' => 'و',
                'ئ' => 'ي',
                _ => c
            };
            sb.Append(mapped);
        }
        string s = string.Join(" ", sb.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries)).ToLowerInvariant();
        s = s.Replace("عبد ", "عبد").Replace("ابو ", "ابو");
        return s;
    }

    private static bool WithinOneEdit(string a, string b)
    {
        int la = a.Length, lb = b.Length;
        if (Math.Abs(la - lb) > 1) return false;
        int i = 0, j = 0, diffs = 0;
        while (i < la && j < lb)
        {
            if (a[i] == b[j]) { i++; j++; continue; }
            diffs++;
            if (diffs > 1) return false;
            if (la > lb) i++;
            else if (lb > la) j++;
            else { i++; j++; }
        }
        if (i < la || j < lb) diffs++;
        return diffs <= 1;
    }

    public static int SearchMatchScore(string idStr, string normName, string rawQuery)
    {
        string q = NormalizeArabicName(rawQuery);
        if (string.IsNullOrEmpty(q)) return 0;

        if (idStr == q) return 1000;
        if (idStr.StartsWith(q, StringComparison.Ordinal)) return 900;
        if (normName.StartsWith(q, StringComparison.Ordinal)) return 800;

        var nameWords = normName.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var qTokens = q.Split(' ', StringSplitOptions.RemoveEmptyEntries);

        if (qTokens.Length == 1)
        {
            string t = qTokens[0];
            if (nameWords.Length > 0 && nameWords[0].StartsWith(t, StringComparison.Ordinal))
                return 780;
            for (int i = 1; i < nameWords.Length; i++)
            {
                if (nameWords[i].StartsWith(t, StringComparison.Ordinal))
                    return 620 - Math.Min(i * 10, 50);
            }
            if (normName.Contains(t, StringComparison.Ordinal))
                return 500;
            if (idStr.Contains(t, StringComparison.Ordinal))
                return 480;

            if (t.Length >= 3)
            {
                for (int i = 0; i < nameWords.Length; i++)
                {
                    string w = nameWords[i];
                    if (WithinOneEdit(w, t) || (w.Length > t.Length && WithinOneEdit(w.Substring(0, t.Length), t)))
                        return i == 0 ? 420 : 340;
                }
            }
            return -1;
        }

        bool firstStarts = nameWords.Length > 0 && nameWords[0].StartsWith(qTokens[0], StringComparison.Ordinal);
        int exactOrPrefixCount = 0;
        foreach (string qt in qTokens)
        {
            bool matched = false;
            if (idStr == qt || idStr.StartsWith(qt, StringComparison.Ordinal))
            {
                matched = true;
                exactOrPrefixCount++;
            }
            else
            {
                foreach (string nw in nameWords)
                {
                    if (nw.StartsWith(qt, StringComparison.Ordinal))
                    {
                        matched = true;
                        exactOrPrefixCount++;
                        break;
                    }
                    if (nw.Contains(qt, StringComparison.Ordinal))
                    {
                        matched = true;
                        break;
                    }
                    if (qt.Length >= 3 && (WithinOneEdit(nw, qt) || (nw.Length > qt.Length && WithinOneEdit(nw.Substring(0, qt.Length), qt))))
                    {
                        matched = true;
                        break;
                    }
                }
            }
            if (!matched) return -1;
        }

        int score = 350 + exactOrPrefixCount * 40;
        if (firstStarts) score += 250;
        if (normName.Contains(q, StringComparison.Ordinal)) score += 120;
        return score;
    }

    private static readonly HashSet<string> StopWords = new()
    {
        "بن", "ابن", "الشيخ", "الحاج", "الاستاذ", "الدكتور", "المهندس", "الاخ", "عم", "خالي", "عمي", "محل", "بقالة", "مشروع", "مياه"
    };

    public static double NameSimilarityScore(string a, string b)
    {
        string na = NormalizeArabicName(a);
        string nb = NormalizeArabicName(b);
        if (string.IsNullOrEmpty(na) || string.IsNullOrEmpty(nb)) return 0;
        if (na == nb) return 1.0;

        var ta = na.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                   .Where(w => w.Length >= 2 && !StopWords.Contains(w))
                   .Select(StripAlPrefix)
                   .ToArray();
        var tb = nb.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                   .Where(w => w.Length >= 2 && !StopWords.Contains(w))
                   .Select(StripAlPrefix)
                   .ToArray();
        if (ta.Length == 0 || tb.Length == 0) return 0;

        int matches = 0;
        bool firstMatches = ta[0] == tb[0] || (ta[0].Length >= 4 && tb[0].Length >= 4 && (ta[0].Contains(tb[0]) || tb[0].Contains(ta[0])));
        foreach (var w in ta)
        {
            if (tb.Any(x => x == w || (x.Length >= 4 && w.Length >= 4 && (x.Contains(w) || w.Contains(x)))))
                matches++;
        }

        if (matches < 2)
        {
            if (ta.Length == 1 && tb.Length == 1 && matches == 1 && ta[0].Length >= 4) return 0.75;
            return 0;
        }

        double ratioA = (double)matches / ta.Length;
        double ratioB = (double)matches / tb.Length;
        double score = (ratioA + ratioB) / 2.0;
        if (firstMatches) score = Math.Min(1.0, score + 0.12);
        return score >= 0.48 ? score : 0;
    }
}
