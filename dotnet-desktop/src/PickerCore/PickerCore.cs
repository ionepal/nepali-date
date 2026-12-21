// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).
// Shared, UI-free picker logic (PICKER-SPEC.md): settings, month/month-list/year-list views, limits, range rules,
// keyboard moves, typed-input parsing, labels in en/ne/hi and digits. Internal; linked into both packages.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace IoNepal.NepaliDate.Pickers
{
    /// <summary>Every picker setting of PICKER-SPEC §3 that the logic needs, with the spec defaults.</summary>
    internal sealed class PickerOptions
    {
        public const string DefaultDisplayFormat = "d MMMM yyyy";

        private string _language = "ne";
        private int _firstDayOfWeek;
        private int[] _weekendDays = { 6 };

        public bool RangeMode;

        /// <summary>en, ne or hi; anything else becomes ne.</summary>
        public string Language
        {
            get => _language;
            set => _language = NormalizeLanguage(value);
        }

        /// <summary>null = Devanagari for ne/hi, ASCII for en.</summary>
        public bool? DevanagariDigits;

        public int FirstDayOfWeek
        {
            get => _firstDayOfWeek;
            set => _firstDayOfWeek = value >= 0 && value <= 6 ? value : 0;
        }

        public int[] WeekendDays
        {
            get => _weekendDays;
            set => _weekendDays = CleanWeekdays(value);
        }

        public NepaliDate? MinDate, MaxDate;
        public Func<NepaliDate, bool>? IsDateDisabled;
        /// <summary>Tooltip of a day (from the day decorator); added to its accessible name.</summary>
        public Func<NepaliDate, string?>? TooltipOf;
        public bool ShowAdDates;
        public bool ShowOtherMonths = true;
        public bool ShowTodayButton = true;
        public bool ShowClearButton;
        public string DisplayFormat = DefaultDisplayFormat;
        public string? Placeholder;
        /// <summary>Fixed "today" (tests and demos); null = NepaliDate.Today() in Nepal time.</summary>
        public NepaliDate? TodayOverride;

        public bool UseDevanagari => DevanagariDigits ?? _language != "en";
        public PickerStrings Strings => PickerStrings.Of(_language);
        public NepaliDate Today => TodayOverride ?? NepaliDate.Today();

        public NepaliDate Min
        {
            get
            {
                NepaliDate a = MinDate ?? NepaliDate.MinValue, b = MaxDate ?? NepaliDate.MaxValue;
                return b < a ? b : a;
            }
        }

        public NepaliDate Max
        {
            get
            {
                NepaliDate a = MinDate ?? NepaliDate.MinValue, b = MaxDate ?? NepaliDate.MaxValue;
                return b < a ? a : b;
            }
        }

        public string EffectivePlaceholder =>
            !string.IsNullOrEmpty(Placeholder) ? Placeholder! : RangeMode ? Strings.PlaceholderRange : Strings.Placeholder;

        public static string NormalizeLanguage(string? language)
        {
            string l = (language ?? "").Trim().ToLowerInvariant();
            return l == "en" || l == "ne" || l == "hi" ? l : "ne";
        }

        /// <summary>Weekdays 0-6 without duplicates, in the given order.</summary>
        public static int[] CleanWeekdays(int[]? days)
        {
            var list = new List<int>();
            if (days != null) foreach (int d in days) if (d >= 0 && d <= 6 && !list.Contains(d)) list.Add(d);
            return list.ToArray();
        }

        public bool IsWeekend(int weekday) => Array.IndexOf(_weekendDays, weekday) >= 0;
    }

    internal static class PickerCore
    {
        public const int YearPageSize = 20;
        public const int YearColumns = 4;
        public const int MonthColumns = 3;

        private static int Mod(int a, int b) => ((a % b) + b) % b;

        // ---------------------------------------------------------------- text

        /// <summary>The digits of a text in the picker's digit style.</summary>
        public static string LocalDigits(string text, PickerOptions o) =>
            o.UseDevanagari ? BsCalendar.ToDevanagari(text) : BsCalendar.ToAsciiDigits(text);

        public static string LocalDigits(int number, PickerOptions o) =>
            LocalDigits(number.ToString(CultureInfo.InvariantCulture), o);

        /// <summary>A date written with a library pattern, in the picker's language and digits.</summary>
        public static string FormatDate(NepaliDate? date, string? pattern, PickerOptions o)
        {
            if (date == null) return "";
            string text;
            try { text = date.Value.Format(string.IsNullOrEmpty(pattern) ? o.DisplayFormat : pattern!, o.Language); }
            catch (NepaliDateException) { text = date.Value.ToString(); }
            return LocalDigits(text, o);
        }

        /// <summary>"start – end" (either may be missing while choosing).</summary>
        public static string FormatRange(NepaliDate? start, NepaliDate? end, PickerOptions o)
        {
            if (start == null && end == null) return "";
            return (FormatDate(start, null, o) + " – " + FormatDate(end, null, o)).Trim();
        }

        /// <summary>Accessible name of a day, e.g. "Monday, 1 Baisakh 2082" (in the picker's language and digits).</summary>
        public static string DayName(NepaliDate date, PickerOptions o) =>
            LocalDigits(BsCalendar.WeekdayNames[o.Language][date.Weekday] + ", " + date.Day.ToString(CultureInfo.InvariantCulture) + " " +
                        BsCalendar.MonthNames[o.Language][date.Month - 1] + " " + date.Year.ToString(CultureInfo.InvariantCulture), o);

        /// <summary>"Baisakh 2082".</summary>
        public static string MonthTitle(int year, int month, PickerOptions o) =>
            BsCalendar.MonthNames[o.Language][month - 1] + " " + LocalDigits(year, o);

        /// <summary>The AD months a BS month covers, e.g. "Apr–May 2025" or "Dec 2025–Jan 2026".</summary>
        public static string AdMonthsTitle(int year, int month, PickerOptions o)
        {
            var first = NepaliDate.Of(year, month, 1);
            var a = first.ToAd();
            var b = first.LastDayOfMonth().ToAd();
            string[] n = o.Strings.AdMonths;
            string text;
            if (a.Year == b.Year)
                text = a.Month == b.Month ? n[a.Month - 1] + " " + a.Year : n[a.Month - 1] + "–" + n[b.Month - 1] + " " + a.Year;
            else
                text = n[a.Month - 1] + " " + a.Year + "–" + n[b.Month - 1] + " " + b.Year;
            return LocalDigits(text, o);
        }

        // ---------------------------------------------------------------- limits

        public static bool IsOutOfLimits(NepaliDate date, PickerOptions o) => date < o.Min || date > o.Max;

        /// <summary>True if the day cannot be chosen: outside min/max or rejected by IsDateDisabled (an exception counts as disabled).</summary>
        public static bool IsDisabled(NepaliDate? date, PickerOptions o)
        {
            if (date == null || IsOutOfLimits(date.Value, o)) return true;
            if (o.IsDateDisabled != null)
            {
                try { return o.IsDateDisabled(date.Value); }
                catch (Exception) { return true; }
            }
            return false;
        }

        public static NepaliDate Clamp(NepaliDate date, PickerOptions o)
        {
            NepaliDate min = o.Min, max = o.Max;
            return date < min ? min : date > max ? max : date;
        }

        /// <summary>The month delta months away, or false outside the library years.</summary>
        public static bool ShiftMonth(int year, int month, int delta, out int newYear, out int newMonth)
        {
            long total = (long)year * 12 + (month - 1) + delta;
            long y = total >= 0 ? total / 12 : (total - 11) / 12;
            newYear = (int)y;
            newMonth = (int)(total - y * 12) + 1;
            return y >= BsCalendar.FirstYear && y <= BsCalendar.LastYear;
        }

        /// <summary>True if any day of the month lies within [min, max].</summary>
        public static bool IsMonthInLimits(int year, int month, PickerOptions o)
        {
            if (year < BsCalendar.FirstYear || year > BsCalendar.LastYear || month < 1 || month > 12) return false;
            var first = NepaliDate.Of(year, month, 1);
            return !(first > o.Max) && !(first.LastDayOfMonth() < o.Min);
        }

        public static bool CanShiftMonth(int year, int month, int delta, PickerOptions o) =>
            ShiftMonth(year, month, delta, out int y, out int m) && IsMonthInLimits(y, m, o);

        /// <summary>The month shown first: the value's month, else today's clamped to [min, max] (PICKER-SPEC §5).</summary>
        public static void InitialView(PickerOptions o, NepaliDate? value, out int year, out int month)
        {
            var d = value ?? Clamp(o.Today, o);
            year = d.Year;
            month = d.Month;
        }

        /// <summary>The day that gets keyboard focus when a month is shown.</summary>
        public static NepaliDate InitialFocus(int year, int month, PickerOptions o, NepaliDate? preferred)
        {
            if (preferred != null && preferred.Value.Year == year && preferred.Value.Month == month) return preferred.Value;
            var today = o.Today;
            if (today.Year == year && today.Month == month) return Clamp(today, o);
            return Clamp(NepaliDate.Of(year, month, 1), o);
        }

        // ---------------------------------------------------------------- views

        public static WeekdayHeader[] BuildWeekdays(PickerOptions o)
        {
            var list = new WeekdayHeader[7];
            for (int i = 0; i < 7; i++)
            {
                int wd = (o.FirstDayOfWeek + i) % 7;
                list[i] = new WeekdayHeader
                {
                    Weekday = wd,
                    Short = BsCalendar.WeekdayShortNames[o.Language][wd],
                    Long = BsCalendar.WeekdayNames[o.Language][wd],
                    Weekend = o.IsWeekend(wd),
                };
            }
            return list;
        }

        /// <summary>The 6 × 7 view of a month, starting at FirstDayOfWeek.</summary>
        public static MonthView BuildMonth(int year, int month, PickerOptions o,
            NepaliDate? value, NepaliDate? rangeStart, NepaliDate? rangeEnd, NepaliDate? focus)
        {
            var first = NepaliDate.Of(year, month, 1);
            int offset = Mod(first.Weekday - o.FirstDayOfWeek, 7);
            long startJdn = first.ToJdn() - offset;
            bool range = o.RangeMode;
            NepaliDate? rs = range ? rangeStart : null, re = range ? rangeEnd : null, val = range ? null : value;
            var today = o.Today;
            var s = o.Strings;
            var view = new MonthView
            {
                Year = year,
                Month = month,
                Title = MonthTitle(year, month, o),
                AdTitle = o.ShowAdDates ? AdMonthsTitle(year, month, o) : "",
                Weekdays = BuildWeekdays(o),
                CanPrevious = CanShiftMonth(year, month, -1, o),
                CanNext = CanShiftMonth(year, month, 1, o),
            };
            for (int i = 0; i < 42; i++)
            {
                var cell = new DayCell { Row = i / 7, Column = i % 7 };
                view.Cells[i] = cell;
                long jdn = startJdn + i;
                NepaliDate date;
                try { date = NepaliDate.FromJdn(jdn); }
                catch (NepaliDateException) { cell.Hidden = true; cell.Disabled = true; continue; }
                cell.Date = date;
                cell.InMonth = date.Year == year && date.Month == month;
                cell.Hidden = !cell.InMonth && !o.ShowOtherMonths;
                cell.RangeStart = rs != null && date == rs.Value;
                cell.RangeEnd = re != null && date == re.Value;
                cell.InRange = rs != null && re != null && !(date < rs.Value) && !(date > re.Value);
                cell.Selected = range ? cell.RangeStart || cell.RangeEnd : val != null && date == val.Value;
                cell.Today = date == today;
                cell.Weekend = o.IsWeekend(date.Weekday);
                cell.Disabled = cell.Hidden || IsDisabled(date, o);
                cell.Focused = !cell.Hidden && focus != null && date == focus.Value;
                if (cell.Hidden) continue;
                cell.Label = LocalDigits(date.Day, o);
                if (o.ShowAdDates) cell.AdLabel = LocalDigits(date.ToAd().Day, o);
                var name = new StringBuilder(DayName(date, o));
                if (cell.Today) name.Append(", ").Append(s.Today);
                if (cell.Selected && !range) name.Append(", ").Append(s.Selected);
                if (cell.RangeStart) name.Append(", ").Append(s.RangeStart);
                if (cell.RangeEnd) name.Append(", ").Append(s.RangeEnd);
                if (o.TooltipOf != null)
                {
                    string? tip = null;
                    try { tip = o.TooltipOf(date); } catch (Exception) { tip = null; }
                    if (!string.IsNullOrEmpty(tip)) name.Append(", ").Append(tip);
                }
                if (cell.Disabled) name.Append(", ").Append(s.Unavailable);
                cell.AccessibleName = name.ToString();
            }
            return view;
        }

        /// <summary>The 12 months of a year (3 columns).</summary>
        public static GridView BuildMonths(int year, PickerOptions o, NepaliDate? chosen, int viewMonth)
        {
            var g = new GridView
            {
                Title = LocalDigits(year, o),
                Columns = MonthColumns,
                CanPrevious = year - 1 >= Math.Max(BsCalendar.FirstYear, o.Min.Year),
                CanNext = year + 1 <= Math.Min(BsCalendar.LastYear, o.Max.Year),
            };
            for (int m = 1; m <= 12; m++)
            {
                g.Items.Add(new GridItem
                {
                    Value = m,
                    Label = BsCalendar.MonthNames[o.Language][m - 1],
                    Disabled = !IsMonthInLimits(year, m, o),
                    Selected = chosen != null && chosen.Value.Year == year && chosen.Value.Month == m,
                    Current = m == viewMonth,
                });
            }
            return g;
        }

        /// <summary>First year of the year-list page that contains the year.</summary>
        public static int YearPageStart(int year) => year - Mod(year, YearPageSize);

        /// <summary>One page of 20 years (4 columns).</summary>
        public static GridView BuildYears(int pageStart, PickerOptions o, NepaliDate? chosen, int viewYear)
        {
            int lo = Math.Max(BsCalendar.FirstYear, o.Min.Year), hi = Math.Min(BsCalendar.LastYear, o.Max.Year);
            int last = pageStart + YearPageSize - 1;
            var g = new GridView
            {
                Title = LocalDigits(Math.Max(pageStart, BsCalendar.FirstYear), o) + "–" + LocalDigits(Math.Min(last, BsCalendar.LastYear), o),
                Columns = YearColumns,
                CanPrevious = pageStart > lo,
                CanNext = last < hi,
            };
            for (int y = pageStart; y <= last; y++)
            {
                if (y < BsCalendar.FirstYear || y > BsCalendar.LastYear) continue;
                g.Items.Add(new GridItem
                {
                    Value = y,
                    Label = LocalDigits(y, o),
                    Disabled = y < lo || y > hi,
                    Selected = chosen != null && chosen.Value.Year == y,
                    Current = y == viewYear,
                });
            }
            return g;
        }

        // ---------------------------------------------------------------- selection

        /// <summary>
        /// Range rule (PICKER-SPEC §5): the first pick sets the start, the second the end (swapped if before the start),
        /// a third starts a new range. complete = true after the end is set.
        /// </summary>
        public static void RangePick(NepaliDate? start, NepaliDate? end, NepaliDate date,
            out NepaliDate? newStart, out NepaliDate? newEnd, out bool complete)
        {
            if (start == null || end != null) { newStart = date; newEnd = null; complete = false; return; }
            if (date < start.Value) { newStart = date; newEnd = start; complete = true; return; }
            newStart = start; newEnd = date; complete = true;
        }

        /// <summary>Start and end in order (end ≥ start).</summary>
        public static void OrderRange(ref NepaliDate? start, ref NepaliDate? end)
        {
            if (start != null && end != null && end.Value < start.Value) { var t = start; start = end; end = t; }
        }

        // ---------------------------------------------------------------- keyboard

        /// <summary>
        /// Where keyboard focus moves: arrows a day/week, PageUp/PageDown a month, Shift+PageUp/PageDown a year,
        /// Home/End the start/end of the week (by FirstDayOfWeek). Clamped to [min, max]. null for other keys.
        /// </summary>
        public static NepaliDate? KeyMove(NepaliDate date, PickerKey key, bool shift, PickerOptions o)
        {
            NepaliDate next;
            try
            {
                switch (key)
                {
                    case PickerKey.Left: next = date.PlusDays(-1); break;
                    case PickerKey.Right: next = date.PlusDays(1); break;
                    case PickerKey.Up: next = date.PlusDays(-7); break;
                    case PickerKey.Down: next = date.PlusDays(7); break;
                    case PickerKey.PageUp: next = shift ? date.PlusYears(-1) : date.PlusMonths(-1); break;
                    case PickerKey.PageDown: next = shift ? date.PlusYears(1) : date.PlusMonths(1); break;
                    case PickerKey.Home: next = date.PlusDays(-Mod(date.Weekday - o.FirstDayOfWeek, 7)); break;
                    case PickerKey.End: next = date.PlusDays(6 - Mod(date.Weekday - o.FirstDayOfWeek, 7)); break;
                    default: return null;
                }
            }
            catch (NepaliDateException)
            {
                next = key == PickerKey.Left || key == PickerKey.Up || key == PickerKey.PageUp || key == PickerKey.Home
                    ? NepaliDate.MinValue : NepaliDate.MaxValue;
            }
            return Clamp(next, o);
        }

        /// <summary>An index moved by a key in a grid of count items with cols columns; -1 for other keys.</summary>
        public static int GridKeyMove(int index, PickerKey key, int cols, int count)
        {
            int n;
            switch (key)
            {
                case PickerKey.Left: n = index - 1; break;
                case PickerKey.Right: n = index + 1; break;
                case PickerKey.Up: n = index - cols; break;
                case PickerKey.Down: n = index + cols; break;
                case PickerKey.Home: n = 0; break;
                case PickerKey.End: n = count - 1; break;
                default: return -1;
            }
            return Math.Max(0, Math.Min(count - 1, n));
        }

        // ---------------------------------------------------------------- typed input

        private static readonly Dictionary<string, int> MonthAliases = BuildAliases();

        private static string AliasKey(string name)
        {
            var sb = new StringBuilder(name.Length);
            foreach (char c in name.ToLowerInvariant()) if (!char.IsWhiteSpace(c) && c != '.') sb.Append(c);
            return sb.ToString();
        }

        private static Dictionary<string, int> BuildAliases()
        {
            var map = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var lang in new[] { "en", "ne", "hi" })
            {
                var names = BsCalendar.MonthNames[lang];
                for (int i = 0; i < 12; i++) map[AliasKey(names[i])] = i + 1;
            }
            object[] extra =
            {
                "baishakh", 1, "baisakh", 1, "vaisakh", 1, "vaishakh", 1, "bais", 1,
                "jeth", 2, "jestha", 2, "jyestha", 2,
                "asar", 3, "asadh", 3, "ashadh", 3, "ashar", 3,
                "shrawan", 4, "saun", 4, "sawan", 4, "srawan", 4, "shravan", 4,
                "bhadra", 5, "bhadau", 5, "bhado", 5,
                "asoj", 6, "ashwin", 6, "aswin", 6, "ashoj", 6,
                "kartik", 7, "kattik", 7, "kartika", 7,
                "mangsir", 8, "mansir", 8, "marga", 8, "margashirsha", 8,
                "poush", 9, "pus", 9, "paush", 9, "push", 9,
                "magh", 10, "falgun", 11, "fagun", 11, "phalgun", 11, "chaitra", 12, "chait", 12, "chaita", 12,
                "कार्तिक", 7, "कात्तिक", 7, "श्रावण", 4, "भाद्र", 5, "आश्विन", 6, "मार्ग", 8, "पौष", 9, "फाल्गुन", 11, "चैत्र", 12, "ज्येष्ठ", 2, "आषाढ", 3,
            };
            for (int i = 0; i < extra.Length; i += 2) map[AliasKey((string)extra[i])] = (int)extra[i + 1];
            return map;
        }

        private static readonly Regex DayFirst = new Regex(@"^(\d{1,2})\s+([^\s\d,]+)\s*,?\s+(\d{4})$", RegexOptions.CultureInvariant);
        private static readonly Regex MonthFirst = new Regex(@"^([^\s\d,]+)\s+(\d{1,2})\s*,?\s+(\d{4})$", RegexOptions.CultureInvariant);
        private static readonly Regex IsoRange = new Regex(@"^(\d{4}-\d{1,2}-\d{1,2})\s*/\s*(\d{4}-\d{1,2}-\d{1,2})$", RegexOptions.CultureInvariant);
        private static readonly Regex RangeSplit = new Regex(@"\s+(?:–|—|-|to|देखि|से|तक|सम्म)\s+", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);
        private static readonly Regex RangeTail = new Regex(@"\s+(?:सम्म|तक)$", RegexOptions.CultureInvariant);

        /// <summary>
        /// A date from typed text: yyyy-MM-dd, yyyy/MM/dd, yyyy.MM.dd, "d MMMM yyyy" or "MMMM d, yyyy" (month name in
        /// English, Nepali or Hindi); ASCII or Devanagari digits. null if not a valid BS date.
        /// </summary>
        public static NepaliDate? ParseDate(string? text)
        {
            if (text == null) return null;
            string t = BsCalendar.ToAsciiDigits(text).Trim();
            if (t.Length == 0) return null;
            if (NepaliDate.TryParse(t, out var iso)) return iso;
            int day, year;
            string name;
            var m = DayFirst.Match(t);
            if (m.Success) { day = int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture); name = m.Groups[2].Value; year = int.Parse(m.Groups[3].Value, CultureInfo.InvariantCulture); }
            else
            {
                m = MonthFirst.Match(t);
                if (!m.Success) return null;
                name = m.Groups[1].Value; day = int.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture); year = int.Parse(m.Groups[3].Value, CultureInfo.InvariantCulture);
            }
            if (!MonthAliases.TryGetValue(AliasKey(name), out int month) || !NepaliDate.IsValid(year, month, day)) return null;
            return NepaliDate.Of(year, month, day);
        }

        /// <summary>A range from "start – end" (also -, to, देखि, से, or ISO "start/end"); ordered; false if invalid.</summary>
        public static bool ParseRange(string? text, out NepaliDate start, out NepaliDate end)
        {
            start = end = default;
            if (text == null) return false;
            string t = BsCalendar.ToAsciiDigits(text).Trim();
            if (t.Length == 0) return false;
            string[] parts;
            var iso = IsoRange.Match(t);
            if (iso.Success) parts = new[] { iso.Groups[1].Value, iso.Groups[2].Value };
            else parts = RangeSplit.Split(t);
            if (parts.Length != 2) return false;
            var a = ParseDate(parts[0]);
            var b = ParseDate(RangeTail.Replace(parts[1], ""));
            if (a == null || b == null) return false;
            NepaliDate? s = a, e = b;
            OrderRange(ref s, ref e);
            start = s!.Value; end = e!.Value;
            return true;
        }

        /// <summary>Commits typed text: empty clears; otherwise the date (or range) must parse and be choosable.</summary>
        public static CommitResult CommitText(string? text, PickerOptions o)
        {
            string t = (text ?? "").Trim();
            if (t.Length == 0) return new CommitResult(true, null, null, null, CommitError.None);
            if (o.RangeMode)
            {
                if (!ParseRange(t, out var s, out var e)) return new CommitResult(false, null, null, null, CommitError.Invalid);
                if (IsDisabled(s, o) || IsDisabled(e, o)) return new CommitResult(false, null, null, null, CommitError.Disabled);
                return new CommitResult(true, null, s, e, CommitError.None);
            }
            var d = ParseDate(t);
            if (d == null) return new CommitResult(false, null, null, null, CommitError.Invalid);
            if (IsDisabled(d, o)) return new CommitResult(false, null, null, null, CommitError.Disabled);
            return new CommitResult(true, d, null, null, CommitError.None);
        }

        /// <summary>The message for a commit error in the picker's language.</summary>
        public static string ErrorText(CommitError error, PickerOptions o) =>
            error == CommitError.Invalid ? o.Strings.InvalidDate : error == CommitError.Disabled ? o.Strings.OutOfRange : "";

        // ---------------------------------------------------------------- weekday lists (designer / XAML text)

        /// <summary>"0,6" → {0, 6}; invalid entries are dropped.</summary>
        public static int[] ParseWeekdays(string? text)
        {
            var list = new List<int>();
            if (!string.IsNullOrEmpty(text))
                foreach (var part in text!.Split(new[] { ',', ' ', ';' }, StringSplitOptions.RemoveEmptyEntries))
                    if (int.TryParse(part, NumberStyles.Integer, CultureInfo.InvariantCulture, out int n) && n >= 0 && n <= 6 && !list.Contains(n)) list.Add(n);
            return list.ToArray();
        }

        public static string WeekdaysToString(int[]? days)
        {
            if (days == null) return "";
            var parts = new string[days.Length];
            for (int i = 0; i < days.Length; i++) parts[i] = days[i].ToString(CultureInfo.InvariantCulture);
            return string.Join(",", parts);
        }
    }
}
