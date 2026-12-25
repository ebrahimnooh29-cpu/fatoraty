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

    public static int ParseMonthNumber(string? monthStr)
    {
        if (string.IsNullOrWhiteSpace(monthStr)) return 0;
        string ascii = ToAsciiDigits(monthStr).Trim();
        if (int.TryParse(ascii, out int num) && num >= 1 && num <= 12) return num;

        string norm = NormalizeArabicName(monthStr);
        if (norm.Contains("يناير") || norm.Contains("كانون الثاني") || norm.Contains("محرم")) return 1;
        if (norm.Contains("فبراير") || norm.Contains("شباط") || norm.Contains("صفر")) return 2;
        if (norm.Contains("مارس") || norm.Contains("اذار") || norm.Contains("ربيع الاول")) return 3;
        if (norm.Contains("ابريل") || norm.Contains("نيسان") || norm.Contains("ربيع الثاني")) return 4;
        if (norm.Contains("مايو") || norm.Contains("ايار") || norm.Contains("جمادي الاولي")) return 5;
        if (norm.Contains("يونيو") || norm.Contains("حزيران") || norm.Contains("جمادي الاخره")) return 6;
        if (norm.Contains("يوليو") || norm.Contains("تموز") || norm.Contains("رجب")) return 7;
        if (norm.Contains("اغسطس") || norm.Contains("اب") || norm.Contains("شعبان")) return 8;
        if (norm.Contains("سبتمبر") || norm.Contains("ايلول") || norm.Contains("رمضان")) return 9;
        if (norm.Contains("اكتوبر") || norm.Contains("تشرين الاول") || norm.Contains("شوال")) return 10;
        if (norm.Contains("نوفمبر") || norm.Contains("تشرين الثاني") || norm.Contains("ذو القعده")) return 11;
        if (norm.Contains("ديسمبر") || norm.Contains("كانون الاول") || norm.Contains("ذو الحجه")) return 12;

        var sb = new StringBuilder();
        foreach (char c in ascii)
        {
            if (c >= '0' && c <= '9') sb.Append(c);
            else if (sb.Length > 0) break;
        }
        return int.TryParse(sb.ToString(), out int extracted) ? Math.Clamp(extracted, 0, 99) : 0;
    }

    public static int CycleSortKey(int year, string? monthStr)
    {
        if (year <= 0) return 0;
        int m = ParseMonthNumber(monthStr);
        return year * 100 + Math.Clamp(m, 0, 99);
    }

    public static int CycleSortKey(string? yearStr, string? monthStr)
    {
        int.TryParse(ToAsciiDigits(yearStr ?? "").Trim(), out int y);
        return CycleSortKey(y, monthStr);
    }

    public static string SanitizeFileSegment(string? input)
    {
        if (string.IsNullOrWhiteSpace(input)) return "";
        var sb = new StringBuilder(input.Length);
        foreach (char c in input.Trim())
        {
            if (char.IsLetterOrDigit(c) || c == '-' || c == '_') sb.Append(c);
            else if (c == ' ' || c == '/' || c == '\\') sb.Append('_');
        }
        string s = sb.ToString().Trim('_');
        while (s.Contains("__")) s = s.Replace("__", "_");
        return s.Length > 28 ? s.Substring(0, 28) : s;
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

    public static string ExtractTimePart(string? rawDate)
    {
        string ascii = ToAsciiDigits(rawDate).Trim();
        if (ascii.Length >= 16 && ascii[10] == ' ')
            return ascii.Substring(11, 5);
        return ascii;
    }

    public static ConsumptionAnalysis AnalyzeConsumption(List<int>? historicalUsages, int candidateUsage, int fallbackLimit)
    {
        int safeFallback = fallbackLimit > 0 ? fallbackLimit : 60;
        if (historicalUsages == null || historicalUsages.Count == 0)
        {
            return new ConsumptionAnalysis
            {
                HasHistory = false,
                AverageUsage = 0,
                MaxPrevUsage = 0,
                AlertThreshold = safeFallback,
                IsUnusual = candidateUsage >= safeFallback
            };
        }

        double avg = Math.Round(historicalUsages.Average(), 1);
        int maxPrev = historicalUsages.Max();
        int threshold = Math.Max((int)Math.Ceiling(maxPrev * 1.25), maxPrev + 5);
        return new ConsumptionAnalysis
        {
            HasHistory = true,
            AverageUsage = avg,
            MaxPrevUsage = maxPrev,
            AlertThreshold = threshold,
            IsUnusual = candidateUsage >= threshold
        };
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

    // Strict priority search: exact/prefix/contiguous sequential matches always rank first
    public static int SearchMatchScore(string idStr, string normName, string rawQuery)
    {
        string q = NormalizeArabicName(rawQuery);
        if (string.IsNullOrEmpty(q)) return 0;

        if (idStr == q) return 2000;
        if (normName == q) return 1950;
        if (idStr.StartsWith(q, StringComparison.Ordinal)) return 1850;

        if (normName.StartsWith(q, StringComparison.Ordinal))
            return 1750 - Math.Min(normName.Length - q.Length, 100);

        var nameWords = normName.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var qTokens = q.Split(' ', StringSplitOptions.RemoveEmptyEntries);

        if (qTokens.Length == 1)
        {
            string t = qTokens[0];
            if (nameWords.Length > 0 && nameWords[0] == t) return 1650;
            if (nameWords.Length > 0 && nameWords[0].StartsWith(t, StringComparison.Ordinal)) return 1550;
            for (int i = 1; i < nameWords.Length; i++)
            {
                if (nameWords[i] == t) return 1300 - Math.Min(i * 20, 100);
                if (nameWords[i].StartsWith(t, StringComparison.Ordinal)) return 1150 - Math.Min(i * 20, 100);
            }
            if (idStr.Contains(t, StringComparison.Ordinal)) return 1050;
            if (normName.Contains(t, StringComparison.Ordinal)) return 950;

            if (t.Length >= 3)
            {
                for (int i = 0; i < nameWords.Length; i++)
                {
                    string w = nameWords[i];
                    if (WithinOneEdit(w, t) || (w.Length > t.Length && WithinOneEdit(w.Substring(0, t.Length), t)))
                        return i == 0 ? 700 : 550;
                }
            }
            return -1;
        }

        if (nameWords.Length >= qTokens.Length)
        {
            bool seqFromZero = true;
            for (int k = 0; k < qTokens.Length; k++)
            {
                if (!nameWords[k].StartsWith(qTokens[k], StringComparison.Ordinal))
                {
                    seqFromZero = false;
                    break;
                }
            }
            if (seqFromZero)
                return 1650 - Math.Min((nameWords.Length - qTokens.Length) * 15, 90);
        }

        int subPos = normName.IndexOf(q, StringComparison.Ordinal);
        if (subPos > 0)
        {
            bool startsWithFirst = nameWords.Length > 0 && nameWords[0].StartsWith(qTokens[0], StringComparison.Ordinal);
            return 1350 + (startsWithFirst ? 80 : 0) - Math.Min(subPos * 3, 120);
        }

        for (int start = 1; start <= nameWords.Length - qTokens.Length; start++)
        {
            bool seqAtStart = true;
            for (int k = 0; k < qTokens.Length; k++)
            {
                if (!nameWords[start + k].StartsWith(qTokens[k], StringComparison.Ordinal))
                {
                    seqAtStart = false;
                    break;
                }
            }
            if (seqAtStart)
                return 1250 - Math.Min(start * 25, 100);
        }

        int prevMatchIdx = -1;
        bool strictlyOrdered = true;
        int exactOrPrefixCount = 0;
        int totalGap = 0;
        bool firstStarts = nameWords.Length > 0 && nameWords[0].StartsWith(qTokens[0], StringComparison.Ordinal);

        foreach (string qt in qTokens)
        {
            int foundIdx = -1;
            bool isStrong = false;

            if (idStr == qt || idStr.StartsWith(qt, StringComparison.Ordinal))
            {
                foundIdx = 0;
                isStrong = true;
            }
            else
            {
                for (int pass = 0; pass < 2 && foundIdx < 0; pass++)
                {
                    int startIdx = (pass == 0 && prevMatchIdx >= 0) ? prevMatchIdx + 1 : 0;
                    int endIdx = (pass == 0) ? nameWords.Length : Math.Min(prevMatchIdx + 1, nameWords.Length);
                    for (int i = startIdx; i < endIdx; i++)
                    {
                        string nw = nameWords[i];
                        if (nw.StartsWith(qt, StringComparison.Ordinal))
                        {
                            foundIdx = i;
                            isStrong = true;
                            break;
                        }
                        if (nw.Contains(qt, StringComparison.Ordinal) ||
                            (qt.Length >= 3 && (WithinOneEdit(nw, qt) || (nw.Length > qt.Length && WithinOneEdit(nw.Substring(0, qt.Length), qt)))))
                        {
                            if (foundIdx < 0) foundIdx = i;
                        }
                    }
                }
            }

            if (foundIdx < 0) return -1;
            if (isStrong) exactOrPrefixCount++;
            if (prevMatchIdx >= 0)
            {
                if (foundIdx > prevMatchIdx) totalGap += (foundIdx - prevMatchIdx - 1);
                else strictlyOrdered = false;
            }
            prevMatchIdx = foundIdx;
        }

        int score = 600 + exactOrPrefixCount * 40;
        if (strictlyOrdered) score += 260 - Math.Min(totalGap * 40, 160);
        if (firstStarts) score += 140;
        return score;
    }

    private static readonly HashSet<string> StopWords = new()
    {
        "بن", "ابن", "الشيخ", "الحاج", "الاستاذ", "استاذ", "الدكتور", "دكتور", "المهندس", "مهندس",
        "الاخ", "عم", "خالي", "عمي", "ابو", "ام", "محل", "بقالة", "مشروع", "مياه", "عداد", "ماء", "رقم"
    };

    private static readonly string[] GluedPrefixes = { "محمد", "احمد", "علي", "صالح", "ناجي", "عبده", "سعيد", "خالد", "طاهر" };

    public static string[] TokenizeNameForMatch(string name)
    {
        string n = NormalizeArabicName(name);
        if (string.IsNullOrEmpty(n)) return Array.Empty<string>();
        var raw = n.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var list = new List<string>(raw.Length + 2);
        foreach (var item in raw)
        {
            if (item.All(char.IsDigit)) continue;
            if (item.Length < 2 || StopWords.Contains(item)) continue;

            bool splitDone = false;
            foreach (var pref in GluedPrefixes)
            {
                if (item.Length >= pref.Length + 3 && item.StartsWith(pref, StringComparison.Ordinal))
                {
                    string rest = item.Substring(pref.Length);
                    if (rest != "ين" && rest != "يه" && rest != "ون" && !rest.StartsWith("ي"))
                    {
                        list.Add(pref);
                        string cleanRest = StripAlPrefix(rest);
                        if (cleanRest.Length >= 2 && !StopWords.Contains(cleanRest))
                            list.Add(cleanRest);
                        splitDone = true;
                        break;
                    }
                }
            }
            if (splitDone) continue;

            string stripped = StripAlPrefix(item);
            if (stripped.Length >= 2 && !StopWords.Contains(stripped))
                list.Add(stripped);
        }
        return list.ToArray();
    }

    private static bool TokensMatch(string a, string b)
    {
        if (a == b) return true;
        if (a.Length >= 4 && b.Length >= 4 && WithinOneEdit(a, b)) return true;
        if (a.Length >= 5 && b.Length >= 5 && (a.StartsWith(b, StringComparison.Ordinal) || b.StartsWith(a, StringComparison.Ordinal))) return true;
        return false;
    }

    // Strict 1-to-1 bipartite matching clamped to [0.0, 1.0]
    public static double NameSimilarityFromTokens(string[] subTokens, string[] contactTokens)
    {
        if (subTokens.Length == 0 || contactTokens.Length == 0) return 0;

        bool[] usedB = new bool[contactTokens.Length];
        int matches = 0;
        bool firstMatches = false;
        bool lastMatches = false;

        for (int i = 0; i < subTokens.Length; i++)
        {
            for (int j = 0; j < contactTokens.Length; j++)
            {
                if (usedB[j]) continue;
                if (TokensMatch(subTokens[i], contactTokens[j]))
                {
                    usedB[j] = true;
                    matches++;
                    if (i == 0 && j == 0) firstMatches = true;
                    if (i == subTokens.Length - 1 && j == contactTokens.Length - 1) lastMatches = true;
                    break;
                }
            }
        }

        if (matches < 2) return 0;
        if (!firstMatches && matches < 3) return 0;

        double ratioSub = (double)matches / subTokens.Length;
        double ratioContact = (double)matches / contactTokens.Length;
        double baseScore = (ratioSub * 0.55) + (ratioContact * 0.45);

        if (firstMatches) baseScore += 0.08;
        if (lastMatches) baseScore += 0.05;

        int extraUnmatchedInContact = contactTokens.Length - matches;
        if (extraUnmatchedInContact > 0)
            baseScore -= extraUnmatchedInContact * 0.12;

        if (!firstMatches)
            baseScore *= 0.65;

        double finalScore = Math.Clamp(baseScore, 0.0, 1.0);
        return finalScore >= 0.62 ? finalScore : 0;
    }
}
