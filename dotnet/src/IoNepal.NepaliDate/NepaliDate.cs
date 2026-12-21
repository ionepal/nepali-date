// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace IoNepal.NepaliDate;

/// <summary>
/// An immutable Bikram Sambat (Nepali) date from BS 1000-01-01 to the last day of BS 5001.
/// </summary>
/// <remarks>
/// <para>Months are 1 = Baisakh … 12 = Chaitra; weekdays are 0 = Sunday … 6 = Saturday. Every operation whose
/// result does not exist or falls outside the table throws <see cref="NepaliDateException"/>.</para>
/// <para><c>default(NepaliDate)</c> is a valid date equal to <see cref="MinValue"/> (BS 1000-01-01): the struct
/// stores the day count from that date, so an unset field never holds an impossible date.</para>
/// <para>Equality, ordering and hashing are by day (Julian Day Number).</para>
/// </remarks>
public readonly struct NepaliDate : IEquatable<NepaliDate>, IComparable<NepaliDate>, IComparable, IFormattable
#if NET6_0_OR_GREATER
    , ISpanFormattable
#endif
{
    private const long TicksPerDay = TimeSpan.TicksPerDay;
    private static readonly TimeSpan NepalOffset = new TimeSpan(5, 45, 0);

    // Day offset from BS 1000-01-01, and the year/month/day as offsets so that default(NepaliDate) == MinValue.
    private readonly int _off;
    private readonly short _y0;
    private readonly byte _m0;
    private readonly byte _d0;

    private NepaliDate(int off, int year, int month, int day)
    {
        _off = off;
        _y0 = (short)(year - BsCalendar.FirstYear);
        _m0 = (byte)(month - 1);
        _d0 = (byte)(day - 1);
    }

    /// <summary>Creates a date; same as <see cref="Of(int, int, int)"/>.</summary>
    /// <exception cref="NepaliDateException">The date does not exist.</exception>
    public NepaliDate(int year, int month, int day)
    {
        if (!BsCalendar.IsValidBs(year, month, day))
        {
            if (year < BsCalendar.FirstYear || year > BsCalendar.LastYear) throw new NepaliDateException(BsCalendar.YearRangeMessage);
            throw new NepaliDateException($"BS {year}-{month}-{day} does not exist");
        }
        int off = BsCalendar.YearStart[year - BsCalendar.FirstYear];
        for (int m = 1; m < month; m++) off += BsCalendar.DaysInMonthUnchecked(year, m);
        this = new NepaliDate(off + day - 1, year, month, day);
    }

    // ---------------------------------------------------------------- creating

    /// <summary>The first date in the table, BS 1000-01-01 (also <c>default(NepaliDate)</c>).</summary>
    public static NepaliDate MinValue => default;

    /// <summary>The last date in the table, the last day of BS 5001.</summary>
    public static NepaliDate MaxValue { get; } = FromJdn(BsCalendar.MaxJdn);

    /// <summary>Creates a date from BS year, month (1–12) and day.</summary>
    /// <exception cref="NepaliDateException">The date does not exist (e.g. 32 Baisakh in a 31-day month).</exception>
    public static NepaliDate Of(int year, int month, int day) => new NepaliDate(year, month, day);

    /// <summary><c>true</c> if the BS date exists; never throws.</summary>
    public static bool IsValid(int year, int month, int day) => BsCalendar.IsValidBs(year, month, day);

    /// <summary>Creates a date from a Julian Day Number (JDN 2460780 = BS 2082-01-01).</summary>
    /// <exception cref="NepaliDateException">The day is outside the table.</exception>
    public static NepaliDate FromJdn(long jdn)
    {
        if (jdn < BsCalendar.MinJdn || jdn > BsCalendar.MaxJdn) throw new NepaliDateException(BsCalendar.OutsideMessage);
        int off = (int)(jdn - BsCalendar.MinJdn);
        int[] starts = BsCalendar.YearStart;
        int lo = 0, hi = BsCalendar.LastYear - BsCalendar.FirstYear;
        while (lo < hi)
        {
            int mid = (lo + hi + 1) >> 1;
            if (starts[mid] <= off) lo = mid; else hi = mid - 1;
        }
        int year = BsCalendar.FirstYear + lo;
        int rest = off - starts[lo], month = 1;
        while (rest >= BsCalendar.DaysInMonthUnchecked(year, month)) { rest -= BsCalendar.DaysInMonthUnchecked(year, month); month++; }
        return new NepaliDate(off, year, month, rest + 1);
    }

    /// <summary>Creates a date from an AD date given as three numbers: Gregorian from 1582-10-15, Julian before.</summary>
    /// <exception cref="NepaliDateException">The AD date does not exist or is outside the table.</exception>
    public static NepaliDate FromAd(int year, int month, int day)
    {
        if (!BsCalendar.IsValidAd(year, month, day)) throw new NepaliDateException($"AD {year}-{month}-{day} does not exist");
        return FromJdn(BsCalendar.JdnFromAd(year, month, day));
    }

    /// <summary>
    /// Creates a date from the calendar day of a <see cref="DateTime"/> (its <see cref="DateTime.Date"/>; the time
    /// and <see cref="DateTime.Kind"/> are ignored). Converted by day count, so the same physical day is kept.
    /// </summary>
    public static NepaliDate FromAd(DateTime date) => FromJdn(date.Ticks / TicksPerDay + BsCalendar.DayNumberJdnOffset);

#if NET6_0_OR_GREATER
    /// <summary>Creates a date from a <see cref="DateOnly"/>, by day count (the same physical day).</summary>
    public static NepaliDate FromAd(DateOnly date) => FromJdn((long)date.DayNumber + BsCalendar.DayNumberJdnOffset);
#endif

    /// <summary>Today in Nepal: the current UTC time + 5 h 45 min (Nepal Standard Time).</summary>
    public static NepaliDate Today() => Today(DateTimeOffset.UtcNow);

    /// <summary>The date in Nepal (UTC + 5:45) at the given instant.</summary>
    public static NepaliDate Today(DateTimeOffset now) => FromAd(now.UtcDateTime + NepalOffset);

    /// <summary>
    /// Parses <c>yyyy-MM-dd</c>, <c>yyyy/MM/dd</c> or <c>yyyy.MM.dd</c> (month and day 1 or 2 digits; ASCII or
    /// Devanagari digits; surrounding white space ignored).
    /// </summary>
    /// <exception cref="NepaliDateException">The text is not in that form or the date does not exist.</exception>
    public static NepaliDate Parse(string text)
    {
        if (text is null) throw new NepaliDateException("Not a BS date: null");
        if (!TryParseParts(text, out int y, out int m, out int d)) throw new NepaliDateException($"Not a BS date: {text}");
        return new NepaliDate(y, m, d);
    }

    /// <summary>Like <see cref="Parse(string)"/>, but returns <c>false</c> instead of throwing.</summary>
    public static bool TryParse(string? text, out NepaliDate result)
    {
        if (text is not null && TryParseParts(text, out int y, out int m, out int d) && BsCalendar.IsValidBs(y, m, d))
        {
            result = new NepaliDate(y, m, d);
            return true;
        }
        result = default;
        return false;
    }

    private static bool TryParseParts(string text, out int year, out int month, out int day)
    {
        year = month = day = 0;
        string s = BsCalendar.ToAsciiDigits(text);
        int start = 0, end = s.Length;
        while (start < end && IsSpace(s[start])) start++;
        while (end > start && IsSpace(s[end - 1])) end--;
        int i = start;
        if (!Digits(s, ref i, end, 4, 4, out year)) return false;
        if (i >= end || (s[i] != '-' && s[i] != '/' && s[i] != '.')) return false;
        char sep = s[i++];
        if (!Digits(s, ref i, end, 1, 2, out month)) return false;
        if (i >= end || s[i] != sep) return false;
        i++;
        if (!Digits(s, ref i, end, 1, 2, out day)) return false;
        return i == end;
    }

    private static bool IsSpace(char c) => char.IsWhiteSpace(c) || c == '﻿';

    private static bool Digits(string s, ref int i, int end, int min, int max, out int value)
    {
        value = 0;
        int n = 0;
        while (i < end && n < max && s[i] >= '0' && s[i] <= '9') { value = value * 10 + (s[i] - '0'); i++; n++; }
        if (n < min) return false;
        return !(i < end && s[i] >= '0' && s[i] <= '9');
    }

    // ---------------------------------------------------------------- reading

    /// <summary>BS year, 1000–5001.</summary>
    public int Year => _y0 + BsCalendar.FirstYear;

    /// <summary>Month, 1 = Baisakh … 12 = Chaitra.</summary>
    public int Month => _m0 + 1;

    /// <summary>Day of the month, from 1.</summary>
    public int Day => _d0 + 1;

    /// <summary>Weekday: 0 = Sunday (आइतबार) … 6 = Saturday (शनिबार).</summary>
    public int Weekday => BsCalendar.WeekdayOfJdn(ToJdn());

    /// <summary>The weekday as <see cref="System.DayOfWeek"/> (same numbering as <see cref="Weekday"/>).</summary>
    public DayOfWeek DayOfWeek => (DayOfWeek)Weekday;

    /// <summary>Day of the year, 1 = 1 Baisakh.</summary>
    public int DayOfYear => _off - BsCalendar.YearStart[_y0] + 1;

    /// <summary>Days in this date's month.</summary>
    public int LengthOfMonth() => BsCalendar.DaysInMonthUnchecked(Year, Month);

    /// <summary>Days in this date's year.</summary>
    public int LengthOfYear() => BsCalendar.DaysInYear(Year);

    /// <summary>The Julian Day Number of this date.</summary>
    public int ToJdn() => BsCalendar.MinJdn + _off;

    /// <summary>The AD date as three numbers: Gregorian from 1582-10-15, Julian before.</summary>
    public (int Year, int Month, int Day) ToAd() => BsCalendar.AdFromJdn(ToJdn());

    /// <summary>
    /// The same day as a <see cref="DateTime"/> at midnight, <see cref="DateTimeKind.Unspecified"/>. (Before
    /// AD 1582 its proleptic Gregorian labels differ from <see cref="ToAd"/>; the day is the same.)
    /// </summary>
    public DateTime ToDateTime() => new DateTime((ToJdn() - (long)BsCalendar.DayNumberJdnOffset) * TicksPerDay, DateTimeKind.Unspecified);

#if NET6_0_OR_GREATER
    /// <summary>The same day as a <see cref="DateOnly"/> (proleptic Gregorian; see <see cref="ToDateTime"/>).</summary>
    public DateOnly ToDateOnly() => DateOnly.FromDayNumber(ToJdn() - BsCalendar.DayNumberJdnOffset);
#endif

    /// <summary>Deconstructs into year, month and day.</summary>
    public void Deconstruct(out int year, out int month, out int day) { year = Year; month = Month; day = Day; }

    // ---------------------------------------------------------------- arithmetic

    /// <summary>Adds whole days (negative to go back).</summary>
    public NepaliDate PlusDays(int days) => FromJdn((long)ToJdn() + days);

    /// <summary>Subtracts whole days.</summary>
    public NepaliDate MinusDays(int days) => FromJdn((long)ToJdn() - days);

    /// <summary>Adds 7 × <paramref name="weeks"/> days.</summary>
    public NepaliDate PlusWeeks(int weeks) => FromJdn(ToJdn() + 7L * weeks);

    /// <summary>Subtracts 7 × <paramref name="weeks"/> days.</summary>
    public NepaliDate MinusWeeks(int weeks) => FromJdn(ToJdn() - 7L * weeks);

    /// <summary>Moves the month; a day missing in the new month becomes that month's last day.</summary>
    public NepaliDate PlusMonths(int months) => PlusMonthsCore(months);

    private NepaliDate PlusMonthsCore(long months)
    {
        long total = (long)Year * 12 + (Month - 1) + months;
        long y = BsCalendar.FloorDiv(total, 12);
        int m = (int)BsCalendar.Mod(total, 12) + 1;
        if (y < BsCalendar.FirstYear || y > BsCalendar.LastYear) throw new NepaliDateException(BsCalendar.OutsideMessage);
        return new NepaliDate((int)y, m, Math.Min(Day, BsCalendar.DaysInMonthUnchecked((int)y, m)));
    }

    /// <summary>Moves the month back; see <see cref="PlusMonths(int)"/>.</summary>
    public NepaliDate MinusMonths(int months) => PlusMonthsCore(-(long)months);

    /// <summary>Same as <c>PlusMonths(12 × years)</c>.</summary>
    public NepaliDate PlusYears(int years) => PlusMonthsCore(12L * years);

    /// <summary>Same as <c>MinusMonths(12 × years)</c>.</summary>
    public NepaliDate MinusYears(int years) => PlusMonthsCore(-12L * years);

    /// <summary>Same year and month with another day.</summary>
    /// <exception cref="NepaliDateException">The day does not exist in this month.</exception>
    public NepaliDate WithDay(int day) => new NepaliDate(Year, Month, day);

    /// <summary>Same year with another month; the day is clamped to that month's last day.</summary>
    public NepaliDate WithMonth(int month)
    {
        if (month < 1 || month > 12) throw new NepaliDateException("BS month must be 1-12");
        return new NepaliDate(Year, month, Math.Min(Day, BsCalendar.DaysInMonthUnchecked(Year, month)));
    }

    /// <summary>Same month in another year; the day is clamped to that month's last day.</summary>
    public NepaliDate WithYear(int year)
    {
        if (year < BsCalendar.FirstYear || year > BsCalendar.LastYear) throw new NepaliDateException(BsCalendar.YearRangeMessage);
        return new NepaliDate(year, Month, Math.Min(Day, BsCalendar.DaysInMonthUnchecked(year, Month)));
    }

    /// <summary>The 1st of this month.</summary>
    public NepaliDate FirstDayOfMonth() => new NepaliDate(Year, Month, 1);

    /// <summary>The last day of this month.</summary>
    public NepaliDate LastDayOfMonth() => new NepaliDate(Year, Month, LengthOfMonth());

    /// <summary>1 Baisakh of this year.</summary>
    public NepaliDate FirstDayOfYear() => new NepaliDate(Year, 1, 1);

    /// <summary>The last day of Chaitra of this year.</summary>
    public NepaliDate LastDayOfYear() => new NepaliDate(Year, 12, BsCalendar.DaysInMonthUnchecked(Year, 12));

    // ---------------------------------------------------------------- comparing and differences

    /// <summary><c>true</c> if this date is before <paramref name="other"/>.</summary>
    public bool IsBefore(NepaliDate other) => _off < other._off;

    /// <summary><c>true</c> if this date is after <paramref name="other"/>.</summary>
    public bool IsAfter(NepaliDate other) => _off > other._off;

    /// <summary>Days from this date to <paramref name="end"/> (negative if it is earlier).</summary>
    public int DaysUntil(NepaliDate end) => end._off - _off;

    /// <summary>Years, months and days from this date to <paramref name="end"/>, counted like an age.</summary>
    public NepaliPeriod PeriodUntil(NepaliDate end)
    {
        if (end.IsBefore(this))
        {
            var p = end.PeriodUntil(this);
            return new NepaliPeriod(-p.Years, -p.Months, -p.Days);
        }
        int total = (end.Year * 12 + end.Month) - (Year * 12 + Month);
        if (end.Day < Day) total -= 1;
        int days = end.ToJdn() - PlusMonths(total).ToJdn();
        return new NepaliPeriod((int)BsCalendar.FloorDiv(total, 12), (int)BsCalendar.Mod(total, 12), days);
    }

    /// <summary>Whole months from this date to <paramref name="end"/> (<c>Years × 12 + Months</c> of the period).</summary>
    public int MonthsUntil(NepaliDate end) { var p = PeriodUntil(end); return p.Years * 12 + p.Months; }

    /// <summary>Whole years from this date to <paramref name="end"/>.</summary>
    public int YearsUntil(NepaliDate end) => PeriodUntil(end).Years;

    /// <inheritdoc/>
    public int CompareTo(NepaliDate other) => _off.CompareTo(other._off);

    /// <inheritdoc/>
    public int CompareTo(object? obj)
    {
        if (obj is null) return 1;
        if (obj is NepaliDate d) return CompareTo(d);
        throw new ArgumentException("Object must be a NepaliDate", nameof(obj));
    }

    /// <inheritdoc/>
    public bool Equals(NepaliDate other) => _off == other._off;

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is NepaliDate d && Equals(d);

    /// <inheritdoc/>
    public override int GetHashCode() => _off;

#pragma warning disable CS1591 // operators are self-explanatory
    public static bool operator ==(NepaliDate a, NepaliDate b) => a._off == b._off;
    public static bool operator !=(NepaliDate a, NepaliDate b) => a._off != b._off;
    public static bool operator <(NepaliDate a, NepaliDate b) => a._off < b._off;
    public static bool operator >(NepaliDate a, NepaliDate b) => a._off > b._off;
    public static bool operator <=(NepaliDate a, NepaliDate b) => a._off <= b._off;
    public static bool operator >=(NepaliDate a, NepaliDate b) => a._off >= b._off;
#pragma warning restore CS1591

    /// <summary>Adds whole days.</summary>
    public static NepaliDate operator +(NepaliDate date, int days) => date.PlusDays(days);

    /// <summary>Subtracts whole days.</summary>
    public static NepaliDate operator -(NepaliDate date, int days) => date.MinusDays(days);

    /// <summary>Days from <paramref name="b"/> to <paramref name="a"/> (<c>a.ToJdn() − b.ToJdn()</c>).</summary>
    public static int operator -(NepaliDate a, NepaliDate b) => a._off - b._off;

    // ---------------------------------------------------------------- fiscal year

    /// <summary>Nepal fiscal year (1 Shrawan – end of Asar): the year if the month is Shrawan or later, else year − 1.</summary>
    public int FiscalYear => Month >= 4 ? Year : Year - 1;

    /// <summary>Fiscal quarter: Shrawan–Asoj = 1, Kartik–Poush = 2, Magh–Chaitra = 3, Baisakh–Asar = 4.</summary>
    public int FiscalQuarter => Month >= 4 ? (Month - 4) / 3 + 1 : 4;

    /// <summary>Fiscal year label such as <c>2082/83</c> (Devanagari digits for <c>ne</c> and <c>hi</c>).</summary>
    public string FiscalYearLabel(string lang = "en")
    {
        int fy = FiscalYear;
        string s = fy.ToString(CultureInfo.InvariantCulture) + "/" + ((fy + 1) % 100).ToString("00", CultureInfo.InvariantCulture);
        return BsCalendar.Lang(lang) == "en" ? s : BsCalendar.ToDevanagari(s);
    }

    /// <summary>First day of fiscal year <paramref name="fiscalYear"/>: 1 Shrawan of that year.</summary>
    public static NepaliDate FiscalYearStart(int fiscalYear) => new NepaliDate(fiscalYear, 4, 1);

    /// <summary>Last day of fiscal year <paramref name="fiscalYear"/>: the last day of Asar of the next year.</summary>
    public static NepaliDate FiscalYearEnd(int fiscalYear) =>
        new NepaliDate(fiscalYear + 1, 3, BsCalendar.DaysInMonth(fiscalYear + 1, 3));

    // ---------------------------------------------------------------- month grid

    /// <summary>
    /// The month as weeks of 7 entries, Sunday first, with <c>null</c> before the 1st and after the last day
    /// (5 or 6 weeks), for calendar screens and date pickers.
    /// </summary>
    public static NepaliDate?[][] MonthGrid(int year, int month)
    {
        var first = new NepaliDate(year, month, 1);
        int len = first.LengthOfMonth();
        var weeks = new List<NepaliDate?[]>(6);
        var week = new NepaliDate?[7];
        int col = first.Weekday;
        for (int d = 0; d < len; d++)
        {
            week[col++] = first.PlusDays(d);
            if (col == 7) { weeks.Add(week); week = new NepaliDate?[7]; col = 0; }
        }
        if (col > 0) weeks.Add(week);
        return weeks.ToArray();
    }

    // ---------------------------------------------------------------- names and formatting

    /// <summary>Month name in <c>en</c> (default), <c>ne</c> or <c>hi</c>.</summary>
    public string MonthName(string lang = "en") => BsCalendar.MonthNames[BsCalendar.Lang(lang)][Month - 1];

    /// <summary>Weekday name in <c>en</c> (default), <c>ne</c> or <c>hi</c>.</summary>
    public string WeekdayName(string lang = "en") => BsCalendar.WeekdayNames[BsCalendar.Lang(lang)][Weekday];

    /// <summary>
    /// Formats the date. Tokens: <c>yyyy</c> year, <c>yy</c> last two digits, <c>MMMM</c> month name, <c>MM</c>/<c>M</c>
    /// month, <c>dd</c>/<c>d</c> day, <c>EEEE</c> weekday, <c>EEE</c> short weekday. Text in single quotes is copied
    /// (<c>''</c> is one quote); any other ASCII letter is an error. Numbers are Devanagari for <c>ne</c> and <c>hi</c>.
    /// </summary>
    /// <example><c>NepaliDate.Of(2082, 1, 1).Format("d MMMM yyyy, EEEE", "ne")</c> → <c>"१ वैशाख २०८२, सोमबार"</c></example>
    /// <exception cref="NepaliDateException">Unknown pattern letters, an unclosed quote, or an unknown language.</exception>
    public string Format(string pattern, string lang = "en")
    {
        if (pattern is null) throw new NepaliDateException("Pattern must not be null");
        string L = BsCalendar.Lang(lang);
        string Num(string s) => L == "en" ? s : BsCalendar.ToDevanagari(s);
        string Inv(int n, string f) => n.ToString(f, CultureInfo.InvariantCulture);
        var o = new StringBuilder(pattern.Length + 16);
        int i = 0;
        string p = pattern;
        while (i < p.Length)
        {
            char c = p[i];
            if (c == '\'')
            {
                int j = i + 1;
                var lit = new StringBuilder();
                while (true)
                {
                    if (j >= p.Length) throw new NepaliDateException("Unclosed quote in pattern");
                    if (p[j] == '\'')
                    {
                        if (j + 1 < p.Length && p[j + 1] == '\'') { lit.Append('\''); j += 2; continue; }
                        break;
                    }
                    lit.Append(p[j++]);
                }
                if (j == i + 1) o.Append('\''); else o.Append(lit);
                i = j + 1;
                continue;
            }
            if ((c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z'))
            {
                int j = i;
                while (j < p.Length && p[j] == c) j++;
                int run = j - i;
                if (c == 'y' && run == 4) o.Append(Num(Inv(Year, "0000")));
                else if (c == 'y' && run == 2) o.Append(Num(Inv(Year % 100, "00")));
                else if (c == 'M' && run == 4) o.Append(MonthName(L));
                else if (c == 'M' && run == 2) o.Append(Num(Inv(Month, "00")));
                else if (c == 'M' && run == 1) o.Append(Num(Inv(Month, "0")));
                else if (c == 'd' && run == 2) o.Append(Num(Inv(Day, "00")));
                else if (c == 'd' && run == 1) o.Append(Num(Inv(Day, "0")));
                else if (c == 'E' && run == 4) o.Append(BsCalendar.WeekdayNames[L][Weekday]);
                else if (c == 'E' && run == 3) o.Append(BsCalendar.WeekdayShortNames[L][Weekday]);
                else throw new NepaliDateException($"Unknown pattern letters \"{p.Substring(i, run)}\"");
                i = j;
                continue;
            }
            o.Append(c);
            i++;
        }
        return o.ToString();
    }

    /// <summary>ISO form <c>yyyy-MM-dd</c> with ASCII digits.</summary>
    public override string ToString() =>
        Year.ToString("0000", CultureInfo.InvariantCulture) + "-" + Month.ToString("00", CultureInfo.InvariantCulture) + "-" + Day.ToString("00", CultureInfo.InvariantCulture);

    /// <summary>
    /// <see cref="Format(string, string)"/> with a pattern (ISO form when <c>null</c> or empty). The language is
    /// <c>ne</c> or <c>hi</c> when <paramref name="formatProvider"/> is a <see cref="CultureInfo"/> of that language,
    /// otherwise <c>en</c>.
    /// </summary>
    public string ToString(string? format, IFormatProvider? formatProvider)
    {
        if (string.IsNullOrEmpty(format)) return ToString();
        string lang = formatProvider is CultureInfo ci && (ci.TwoLetterISOLanguageName == "ne" || ci.TwoLetterISOLanguageName == "hi")
            ? ci.TwoLetterISOLanguageName : "en";
        return Format(format!, lang);
    }

#if NET6_0_OR_GREATER
    /// <summary>Writes <see cref="ToString(string?, IFormatProvider?)"/> into <paramref name="destination"/>.</summary>
    public bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format, IFormatProvider? provider)
    {
        string s = ToString(format.Length == 0 ? null : format.ToString(), provider);
        if (s.Length > destination.Length) { charsWritten = 0; return false; }
        s.AsSpan().CopyTo(destination);
        charsWritten = s.Length;
        return true;
    }
#endif
}
