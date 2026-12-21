// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).
// Runs the shared conformance vectors (libraries/conformance/vectors.json) that every ionepal library must pass,
// plus a few .NET-specific checks. No test framework: prints a summary and exits with 1 on any failure.
// Usage: dotnet run --project tests/ConformanceTests [-- path/to/vectors.json]
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using IoNepal.NepaliDate;

internal static class Program
{
    private static int _passed, _failed;
    private static readonly Dictionary<string, (int Pass, int Fail)> Groups = new();
    private static string _group = "";

    private static int Main(string[] args)
    {
        string path = args.Length > 0 ? args[0] : FindVectors();
        using var doc = JsonDocument.Parse(File.ReadAllText(path));
        var V = doc.RootElement;
        Console.WriteLine($"Vectors: {Path.GetFullPath(path)}");

        Group("data and names");
        Eq(BsCalendar.DataVersion, V.GetProperty("version").GetString(), "version");
        Eq(BsCalendar.FirstYear, I(V, "firstYear"), "firstYear");
        Eq(BsCalendar.LastYear, I(V, "lastYear"), "lastYear");
        // "rule" is checked when present; older "publishedFirst"/"publishedLast"/"source" fields are ignored.
        if (V.TryGetProperty("rule", out var rule)) Eq(BsCalendar.CalendarRule, rule.GetString(), "rule");
        Eq(BsCalendar.CalendarRule, "Surya-Dhruva 1.0", "CalendarRule");
        Eq(NepaliDate.MinValue.ToString(), S(V, "min"), "min");
        Eq(NepaliDate.MaxValue.ToString(), S(V, "max"), "max");
        var names = V.GetProperty("names");
        NamesEq(BsCalendar.MonthNames, names.GetProperty("months"), "months");
        NamesEq(BsCalendar.WeekdayNames, names.GetProperty("weekdays"), "weekdays");
        NamesEq(BsCalendar.WeekdayShortNames, names.GetProperty("weekdaysShort"), "weekdaysShort");

        Group("every year start");
        var starts = V.GetProperty("yearStartJdn").EnumerateArray().Select(e => e.GetInt64()).ToArray();
        int firstYear = I(V, "firstYear");
        for (int i = 0; i < starts.Length; i++)
        {
            if (i < starts.Length - 1) Eq(NepaliDate.Of(firstYear + i, 1, 1).ToJdn(), starts[i], $"year {firstYear + i}");
            else Eq(NepaliDate.MaxValue.ToJdn() + 1L, starts[i], "end of table");
        }

        Group("conversions");
        foreach (var v in V.GetProperty("conversions").EnumerateArray())
        {
            string bs = S(v, "bs"), ad = S(v, "ad");
            Check(() =>
            {
                var d = NepaliDate.Parse(bs);
                int[] a = ad.Split('-').Select(int.Parse).ToArray();
                var (ay, am, adDay) = d.ToAd();
                string adIso = $"{ay:0000}-{am:00}-{adDay:00}";
                return d.ToJdn() == v.GetProperty("jdn").GetInt64()
                    && adIso == ad
                    && NepaliDate.FromAd(a[0], a[1], a[2]).ToString() == bs
                    && NepaliDate.FromJdn(v.GetProperty("jdn").GetInt64()).ToString() == bs
                    && d.Weekday == I(v, "weekday") && d.DayOfYear == I(v, "dayOfYear")
                    && d.LengthOfMonth() == I(v, "lengthOfMonth") && d.LengthOfYear() == I(v, "lengthOfYear")
                    && BsCalendar.BsToAd(d.Year, d.Month, d.Day) == (a[0], a[1], a[2])
                    && BsCalendar.AdToBs(a[0], a[1], a[2]) == (d.Year, d.Month, d.Day);
            }, v.GetRawText());
        }
        foreach (var v in V.GetProperty("invalidBs").EnumerateArray())
        {
            int[] t = v.EnumerateArray().Select(e => e.GetInt32()).ToArray();
            Check(() => !NepaliDate.IsValid(t[0], t[1], t[2]) && !BsCalendar.IsValidBs(t[0], t[1], t[2]), "isValid " + v.GetRawText());
            Fails(() => NepaliDate.Of(t[0], t[1], t[2]), "of " + v.GetRawText());
        }
        foreach (var v in V.GetProperty("invalidAd").EnumerateArray())
        {
            int[] t = v.EnumerateArray().Select(e => e.GetInt32()).ToArray();
            Fails(() => NepaliDate.FromAd(t[0], t[1], t[2]), "fromAd " + v.GetRawText());
        }

        Group("arithmetic");
        RunList(V, "plusDays", (d, n) => d.PlusDays(n));
        RunList(V, "plusDays", (d, n) => d.MinusDays(-n));
        RunList(V, "plusMonths", (d, n) => d.PlusMonths(n));
        RunList(V, "plusMonths", (d, n) => d.MinusMonths(-n));
        RunList(V, "plusYears", (d, n) => d.PlusYears(n));
        RunList(V, "plusYears", (d, n) => d.MinusYears(-n));
        RunList(V, "withMonth", (d, n) => d.WithMonth(n));
        RunList(V, "withYear", (d, n) => d.WithYear(n));

        Group("periods");
        foreach (var v in V.GetProperty("period").EnumerateArray())
        {
            Check(() =>
            {
                var a = NepaliDate.Parse(S(v, "from"));
                var b = NepaliDate.Parse(S(v, "to"));
                var p = a.PeriodUntil(b);
                return p.Years == I(v, "years") && p.Months == I(v, "months") && p.Days == I(v, "days")
                    && a.DaysUntil(b) == I(v, "daysUntil") && b - a == I(v, "daysUntil")
                    && a.MonthsUntil(b) == I(v, "monthsUntil") && a.YearsUntil(b) == I(v, "yearsUntil");
            }, v.GetRawText());
        }

        Group("fiscal year");
        foreach (var v in V.GetProperty("fiscal").EnumerateArray())
        {
            if (v.TryGetProperty("fiscalYearStart", out var fys))
            {
                int fy = fys.GetInt32();
                Check(() => NepaliDate.FiscalYearStart(fy).ToString() == S(v, "start") && NepaliDate.FiscalYearEnd(fy).ToString() == S(v, "end"), v.GetRawText());
                continue;
            }
            Check(() =>
            {
                var d = NepaliDate.Parse(S(v, "date"));
                return d.FiscalYear == I(v, "fiscalYear") && d.FiscalQuarter == I(v, "fiscalQuarter")
                    && d.FiscalYearLabel("en") == S(v, "labelEn") && d.FiscalYearLabel("ne") == S(v, "labelNe");
            }, v.GetRawText());
        }

        Group("format and parse");
        foreach (var v in V.GetProperty("format").EnumerateArray())
        {
            string pattern = S(v, "pattern"), lang = S(v, "lang");
            if (IsError(v)) Fails(() => NepaliDate.Parse(S(v, "date")).Format(pattern, lang), v.GetRawText());
            else Check(() => NepaliDate.Parse(S(v, "date")).Format(pattern, lang) == S(v, "result"), v.GetRawText());
        }
        foreach (var v in V.GetProperty("parse").EnumerateArray())
        {
            string text = S(v, "text");
            if (IsError(v))
            {
                Fails(() => NepaliDate.Parse(text), v.GetRawText());
                Check(() => !NepaliDate.TryParse(text, out _), "TryParse " + v.GetRawText());
            }
            else
            {
                Check(() => NepaliDate.Parse(text).ToString() == S(v, "result"), v.GetRawText());
                Check(() => NepaliDate.TryParse(text, out var r) && r.ToString() == S(v, "result"), "TryParse " + v.GetRawText());
            }
        }

        Group("month grid");
        foreach (var v in V.GetProperty("monthGrid").EnumerateArray())
        {
            Check(() =>
            {
                var grid = NepaliDate.MonthGrid(I(v, "year"), I(v, "month"));
                var want = v.GetProperty("weeks").EnumerateArray().Select(w => w.EnumerateArray().Select(e => e.GetInt32()).ToArray()).ToArray();
                if (grid.Length != want.Length) return false;
                for (int w = 0; w < grid.Length; w++)
                {
                    if (grid[w].Length != 7 || want[w].Length != 7) return false;
                    for (int c = 0; c < 7; c++)
                    {
                        int got = grid[w][c] is NepaliDate nd ? nd.Day : 0;
                        if (got != want[w][c]) return false;
                    }
                }
                return true;
            }, v.GetRawText());
        }

        HandWritten();

        Console.WriteLine();
        foreach (var kv in Groups) Console.WriteLine($"  {kv.Key,-20} {kv.Value.Pass,6} passed {kv.Value.Fail,4} failed");
        Console.WriteLine($"TOTAL {_passed} passed, {_failed} failed");
        return _failed == 0 ? 0 : 1;
    }

    private static void HandWritten()
    {
        Group(".NET checks");
        var d = NepaliDate.Of(2082, 1, 1);
        Eq(d.ToJdn(), 2460780, "JDN 2460780 = BS 2082-01-01");
        Eq(d.ToAd(), (2025, 4, 14), "ToAd");
        Eq(NepaliDate.FromAd(2025, 4, 14), d, "FromAd ints");
        Eq(d.Format("d MMMM yyyy, EEEE", "ne"), "१ वैशाख २०८२, सोमबार", "spec format example");
        Eq(d.DayOfWeek, DayOfWeek.Monday, "DayOfWeek");
        Eq(d.Weekday, 1, "Weekday");

        // operators
        var e = d + 45;
        var d2 = NepaliDate.Of(2082, 1, 1);
        Check(() => e - d == 45 && e - 45 == d && d < e && e > d && d <= d2 && d >= d2 && !(d < d2) && d != e && d == NepaliDate.Of(2082, 1, 1), "operators");
        Check(() => d.IsBefore(e) && e.IsAfter(d) && d.CompareTo(e) < 0 && e.CompareTo(d) > 0 && d.CompareTo(d) == 0, "compare");
        Check(() => ((IComparable)d).CompareTo(null) > 0 && d.Equals((object)NepaliDate.Of(2082, 1, 1)) && !d.Equals((object)"x"), "IComparable / Equals(object)");
        Check(() => new HashSet<NepaliDate> { d, NepaliDate.FromJdn(2460780), e }.Count == 2, "hash");
        var sorted = new List<NepaliDate> { e, NepaliDate.MaxValue, d, NepaliDate.MinValue };
        sorted.Sort();
        Check(() => sorted.SequenceEqual(new[] { NepaliDate.MinValue, d, e, NepaliDate.MaxValue }), "sort");

        // default
        Check(() => default(NepaliDate) == NepaliDate.MinValue && default(NepaliDate).ToString() == "1000-01-01", "default == MinValue");
        Check(() => NepaliDate.MinValue == NepaliDate.Of(1000, 1, 1) && NepaliDate.MaxValue.PlusDays(0) == NepaliDate.MaxValue, "Min/Max");
        Fails(() => NepaliDate.MaxValue + 1, "MaxValue + 1");
        Fails(() => NepaliDate.MinValue - 1, "MinValue - 1");
        Fails(() => d.PlusDays(int.MaxValue), "PlusDays(int.MaxValue)");
        Fails(() => d.MinusDays(int.MinValue), "MinusDays(int.MinValue)");
        Fails(() => d.PlusMonths(int.MaxValue), "PlusMonths(int.MaxValue)");
        Fails(() => d.MinusMonths(int.MinValue), "MinusMonths(int.MinValue)");
        Fails(() => d.PlusYears(int.MaxValue), "PlusYears(int.MaxValue)");
        Fails(() => d.PlusWeeks(int.MinValue), "PlusWeeks(int.MinValue)");
        Fails(() => NepaliDate.FromAd(int.MaxValue, 1, 1), "FromAd(int.MaxValue)");
        Fails(() => NepaliDate.FromAd(int.MinValue, 12, 31), "FromAd(int.MinValue)");
        Fails(() => d.WithDay(32), "WithDay(32)");
        Fails(() => d.WithMonth(13), "WithMonth(13)");
        Fails(() => d.Format("yyyy", "fr"), "unknown language");
        Check(() => typeof(ArgumentOutOfRangeException).IsAssignableFrom(typeof(NepaliDateException)), "exception type");

        // DateOnly / DateTime round trips (by day count)
#if !LIB_NETSTANDARD
        Check(() => d.ToDateOnly() == new DateOnly(2025, 4, 14) && NepaliDate.FromAd(new DateOnly(2025, 4, 14)) == d, "DateOnly");
        Check(() => d.ToDateTime() == new DateTime(2025, 4, 14) && NepaliDate.FromAd(new DateTime(2025, 4, 14, 23, 59, 59)) == d, "DateTime");
        bool allRound = true;
        for (long j = NepaliDate.MinValue.ToJdn(); j <= NepaliDate.MaxValue.ToJdn(); j += 997)
        {
            var x = NepaliDate.FromJdn(j);
            if (NepaliDate.FromAd(x.ToDateOnly()) != x || NepaliDate.FromAd(x.ToDateTime()) != x || x.ToDateOnly().DayNumber + 1721426 != x.ToJdn()) { allRound = false; break; }
        }
        Check(() => allRound, "DateOnly/DateTime round trip across the table");
        Check(() => NepaliDate.FromAd(NepaliDate.MaxValue.ToDateOnly()) == NepaliDate.MaxValue, "DateOnly MaxValue");
#endif
        Check(() => NepaliDate.FromAd(NepaliDate.MaxValue.ToDateTime()) == NepaliDate.MaxValue && NepaliDate.FromAd(NepaliDate.MinValue.ToDateTime()) == NepaliDate.MinValue, "DateTime Min/Max");

        // Today in Nepal: 2025-04-13 18:15 UTC is already 2025-04-14 in Nepal
        Eq(NepaliDate.Today(new DateTimeOffset(2025, 4, 13, 18, 15, 0, TimeSpan.Zero)), d, "Today(18:15 UTC)");
        Eq(NepaliDate.Today(new DateTimeOffset(2025, 4, 13, 18, 14, 59, TimeSpan.Zero)), d - 1, "Today(18:14:59 UTC)");
        Check(() => { var t = NepaliDate.Today(); return t > NepaliDate.Of(2080, 1, 1); }, "Today()");

        // TryParse / Parse
        Check(() => NepaliDate.TryParse(" २०८२/१/१ ", out var r) && r == d, "TryParse Devanagari");
        Check(() => !NepaliDate.TryParse(null, out var r) && r == default, "TryParse null");
        Check(() => !NepaliDate.TryParse("2082-01-32", out _), "TryParse 32 Baisakh 2082");
        Fails(() => NepaliDate.Parse(null!), "Parse null");

        // the rest of the API surface
        Check(() => d.PlusWeeks(2) == d + 14 && d.MinusWeeks(1) == d - 7, "weeks");
        Check(() => d.LastDayOfMonth().Day == d.LengthOfMonth() && d.FirstDayOfMonth() == d && d.FirstDayOfYear() == d && d.LastDayOfYear().PlusDays(1) == NepaliDate.Of(2083, 1, 1), "first/last day");
        Check(() => d.WithDay(15).Day == 15, "WithDay");
        Check(() => d.MonthName() == "Baisakh" && d.MonthName("ne") == "वैशाख" && d.WeekdayName("hi") == "सोमवार", "names");
        Check(() => BsCalendar.ToDevanagari("2082-01") == "२०८२-०१" && BsCalendar.ToAsciiDigits("२०८२-०१") == "2082-01", "digits");
        Check(() => d.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture) == "01/01/2082" && d.ToString("yyyy", new CultureInfo("ne-NP")) == "२०८२" && $"{d}" == "2082-01-01" && $"{d:yy}" == "82", "IFormattable");
#if !LIB_NETSTANDARD
        Check(() => { Span<char> buf = stackalloc char[16]; return d.TryFormat(buf, out int n, "yyyy/MM/dd", null) && buf.Slice(0, n).ToString() == "2082/01/01" && !d.TryFormat(buf.Slice(0, 3), out _, default, null); }, "ISpanFormattable");
#endif
        var (yy, mm, dd) = d;
        Check(() => (yy, mm, dd) == (2082, 1, 1), "Deconstruct");
        Check(() => NepaliDate.Of(2082, 9, 6).FiscalYearLabel("hi") == "२०८२/८३" && NepaliDate.Of(2082, 9, 6).FiscalQuarter == 2, "fiscal");
        Check(() => new NepaliPeriod(1, 2, 3) == new NepaliPeriod(1, 2, 3), "NepaliPeriod equality");
        Check(() => NepaliDate.MonthGrid(2082, 1).All(w => w.Length == 7) && NepaliDate.MonthGrid(2082, 1)[0][1] == d, "month grid of 2082-01");
    }

    // ---------------------------------------------------------------- helpers

    private static void RunList(JsonElement V, string name, Func<NepaliDate, int, NepaliDate> f)
    {
        foreach (var v in V.GetProperty(name).EnumerateArray())
        {
            int n = I(v, "n");
            string date = S(v, "date");
            if (IsError(v)) Fails(() => f(NepaliDate.Parse(date), n), name + " " + v.GetRawText());
            else Check(() => f(NepaliDate.Parse(date), n).ToString() == S(v, "result"), name + " " + v.GetRawText());
        }
    }

    private static void NamesEq(IReadOnlyDictionary<string, IReadOnlyList<string>> got, JsonElement want, string what)
    {
        var langs = want.EnumerateObject().Select(p => p.Name).ToList();
        Check(() => got.Count == langs.Count && langs.All(got.ContainsKey), what + " languages");
        foreach (var p in want.EnumerateObject())
        {
            var w = p.Value.EnumerateArray().Select(e => e.GetString()).ToList();
            Check(() => got.TryGetValue(p.Name, out var g) && g.SequenceEqual(w), $"{what}.{p.Name}");
        }
    }

    private static bool IsError(JsonElement v) => v.TryGetProperty("error", out var e) && e.ValueKind == JsonValueKind.True;
    private static int I(JsonElement v, string name) => v.GetProperty(name).GetInt32();
    private static string S(JsonElement v, string name) => v.GetProperty(name).GetString()!;

    private static void Group(string name) { _group = name; Groups[name] = (0, 0); }

    private static void Record(bool ok, string what)
    {
        var g = Groups[_group];
        if (ok) { _passed++; Groups[_group] = (g.Pass + 1, g.Fail); }
        else
        {
            _failed++; Groups[_group] = (g.Pass, g.Fail + 1);
            if (_failed <= 50) Console.WriteLine($"FAIL [{_group}] {what}");
        }
    }

    private static void Check(Func<bool> f, string what)
    {
        bool ok;
        try { ok = f(); }
        catch (Exception ex) { ok = false; what += $" threw {ex.GetType().Name}: {ex.Message}"; }
        Record(ok, what);
    }

    private static void Eq<T>(T got, T want, string what) =>
        Record(EqualityComparer<T>.Default.Equals(got, want), $"{what}: got {got}, want {want}");

    private static void Fails(Func<object> f, string what)
    {
        string? why = null;
        try { var r = f(); why = $"no error, got {r}"; }
        catch (NepaliDateException) { }
        catch (Exception ex) { why = $"threw {ex.GetType().Name}, not NepaliDateException"; }
        Record(why is null, why is null ? what : $"{what}: {why}");
    }

    private static string FindVectors()
    {
        foreach (var start in new[] { Directory.GetCurrentDirectory(), AppContext.BaseDirectory })
        {
            for (var dir = new DirectoryInfo(start); dir is not null; dir = dir.Parent)
            {
                string p = Path.Combine(dir.FullName, "conformance", "vectors.json");
                if (File.Exists(p)) return p;
            }
        }
        throw new FileNotFoundException("conformance/vectors.json not found; pass its path as the first argument");
    }
}
