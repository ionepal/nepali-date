// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).
package com.ionepal.nepalidate;

import java.io.InvalidObjectException;
import java.io.ObjectStreamException;
import java.io.Serializable;
import java.util.ArrayList;
import java.util.Collections;
import java.util.List;
import java.util.regex.Matcher;
import java.util.regex.Pattern;

/**
 * A Bikram Sambat (BS) date from 1000-01-01 to the last day of 5001. Immutable and thread-safe.
 *
 * <p>Every date follows {@link BsCalendar#CALENDAR_RULE} (Surya-Dhruva 1.0), the fixed Jyotis Patro calendar
 * standard built on the Surya Siddhanta. Every operation whose
 * result would fall outside the supported range throws {@link NepaliDateException}.
 *
 * <p>This class uses only {@code int}, {@code long} and {@code String}, so it works on every Android version.
 * Conversions to and from {@code java.time.LocalDate} are in {@link JavaTimeInterop}.
 *
 * <pre>{@code
 * NepaliDate d = NepaliDate.fromAd(2025, 4, 14);       // 2082-01-01
 * d.format("d MMMM yyyy, EEEE");                       // "1 Baisakh 2082, Monday"
 * d.format("d MMMM yyyy, EEEE", "ne");                 // the same in Nepali, with Devanagari digits
 * d.plusMonths(1).toString();                          // "2082-02-01"
 * }</pre>
 */
public final class NepaliDate implements Comparable<NepaliDate>, Serializable {
    private static final long serialVersionUID = 1L;
    private static final long NST_OFFSET_MS = (5L * 60 + 45) * 60000L;
    private static final long DAY_MS = 86400000L;
    private static final Pattern ISO = Pattern.compile("(\\d{4})([-/.])(\\d{1,2})\\2(\\d{1,2})");

    private final int year;
    private final int month;
    private final int day;
    private final int jdn;

    private NepaliDate(int year, int month, int day) {
        if (!BsCalendar.isValidBs(year, month, day)) {
            if (year < BsCalendar.FIRST_YEAR || year > BsCalendar.LAST_YEAR) throw BsCalendar.yearError();
            throw new NepaliDateException("BS " + year + "-" + month + "-" + day + " does not exist");
        }
        this.year = year;
        this.month = month;
        this.day = day;
        int off = BsCalendar.YEAR_START[year - BsCalendar.FIRST_YEAR];
        for (int m = 1; m < month; m++) off += BsCalendar.daysInMonth(year, m);
        this.jdn = BsCalendar.ANCHOR_JDN + off + day - 1;
    }

    /** The first supported date, BS 1000-01-01. */
    public static final NepaliDate MIN = fromJdn(BsCalendar.MIN_JDN);
    /** The last supported date, the last day of BS 5001. */
    public static final NepaliDate MAX = fromJdn(BsCalendar.MAX_JDN);

    // ---------------------------------------------------------------- creating

    /**
     * A BS date.
     * @param year 1000-5001
     * @param month 1 = Baisakh ... 12 = Chaitra
     * @param day 1 ... days in that month
     * @return the date
     * @throws NepaliDateException if the date does not exist
     */
    public static NepaliDate of(int year, int month, int day) { return new NepaliDate(year, month, day); }

    /**
     * Whether a BS date exists. Never throws.
     * @param year BS year
     * @param month BS month
     * @param day day of the month
     * @return true if {@link #of(int, int, int)} would succeed
     */
    public static boolean isValid(int year, int month, int day) { return BsCalendar.isValidBs(year, month, day); }

    /**
     * The BS date of a Julian Day Number.
     * @param jdn Julian Day Number
     * @return the date
     * @throws NepaliDateException if outside BS 1000-5001
     */
    public static NepaliDate fromJdn(int jdn) {
        if (jdn < BsCalendar.MIN_JDN || jdn > BsCalendar.MAX_JDN) throw BsCalendar.rangeError();
        int off = jdn - BsCalendar.ANCHOR_JDN;
        int lo = 0, hi = BsCalendar.LAST_YEAR - BsCalendar.FIRST_YEAR;
        while (lo < hi) {
            int mid = (lo + hi + 1) >>> 1;
            if (BsCalendar.YEAR_START[mid] <= off) lo = mid; else hi = mid - 1;
        }
        int y = BsCalendar.FIRST_YEAR + lo;
        int rest = off - BsCalendar.YEAR_START[lo], m = 1;
        while (rest >= BsCalendar.daysInMonth(y, m)) {
            rest -= BsCalendar.daysInMonth(y, m);
            m++;
        }
        return new NepaliDate(y, m, rest + 1);
    }

    /**
     * The BS date of an AD date given as three integers (Gregorian from 1582-10-15, Julian before).
     * For a {@code LocalDate} use {@link JavaTimeInterop#fromLocalDate}.
     * @param year AD year
     * @param month AD month 1-12
     * @param day AD day
     * @return the BS date
     * @throws NepaliDateException if the AD date does not exist or is outside BS 1000-5001
     */
    public static NepaliDate fromAd(int year, int month, int day) {
        if (!BsCalendar.isValidAd(year, month, day)) {
            throw new NepaliDateException("AD " + year + "-" + month + "-" + day + " does not exist");
        }
        return fromJdnChecked(BsCalendar.jdnFromAd(year, month, day));
    }

    /**
     * The BS date of a day counted from 1970-01-01 (the same count as {@code LocalDate.toEpochDay()}).
     * @param epochDay days since 1970-01-01
     * @return the BS date
     * @throws NepaliDateException if outside BS 1000-5001
     */
    public static NepaliDate fromEpochDay(long epochDay) {
        return fromJdnChecked(epochDay + BsCalendar.UNIX_EPOCH_JDN);
    }

    private static NepaliDate fromJdnChecked(long jdn) {
        if (jdn < BsCalendar.MIN_JDN || jdn > BsCalendar.MAX_JDN) throw BsCalendar.rangeError();
        return fromJdn((int) jdn);
    }

    /**
     * Today in Nepal: the system clock (UTC) plus 5 hours 45 minutes, whatever the device time zone.
     * @return today's BS date in Nepal
     */
    public static NepaliDate today() { return today(System.currentTimeMillis()); }

    /**
     * The date in Nepal at a given instant.
     * @param epochMillis milliseconds since 1970-01-01T00:00Z
     * @return the BS date in Nepal at that instant
     */
    public static NepaliDate today(long epochMillis) {
        return fromJdnChecked(Math.floorDiv(epochMillis, DAY_MS) + Math.floorDiv(Math.floorMod(epochMillis, DAY_MS) + NST_OFFSET_MS, DAY_MS) + BsCalendar.UNIX_EPOCH_JDN);
    }

    /**
     * Reads {@code yyyy-MM-dd}, {@code yyyy/MM/dd} or {@code yyyy.MM.dd}; month and day may have 1 or 2 digits;
     * ASCII or Devanagari digits; surrounding spaces are ignored.
     * @param text the text
     * @return the date
     * @throws NepaliDateException if the text is not in that form or the date does not exist
     */
    public static NepaliDate parse(String text) {
        String s = trimJsSpace(BsCalendar.toAsciiDigits(String.valueOf(text)));
        Matcher m = ISO.matcher(s);
        if (!m.matches()) throw new NepaliDateException("Not a BS date: " + text);
        return new NepaliDate(Integer.parseInt(m.group(1)), Integer.parseInt(m.group(3)), Integer.parseInt(m.group(4)));
    }

    // the whitespace set of JavaScript's \s, so that parse() behaves as in the reference library
    private static boolean isJsSpace(char c) {
        return c == ' ' || (c >= '\t' && c <= '\r') || c == '\u00a0' || c == '\u1680' || (c >= '\u2000' && c <= '\u200a')
                || c == '\u2028' || c == '\u2029' || c == '\u202f' || c == '\u205f' || c == '\u3000' || c == '\ufeff';
    }

    private static String trimJsSpace(String s) {
        int a = 0, b = s.length();
        while (a < b && isJsSpace(s.charAt(a))) a++;
        while (b > a && isJsSpace(s.charAt(b - 1))) b--;
        return s.substring(a, b);
    }

    // ---------------------------------------------------------------- reading

    /** @return the BS year, 1000-5001 */
    public int getYear() { return year; }

    /** @return the BS month, 1 = Baisakh ... 12 = Chaitra */
    public int getMonth() { return month; }

    /** @return the day of the month, 1-32 */
    public int getDay() { return day; }

    /** @return the weekday, 0 = Sunday ... 6 = Saturday */
    public int getWeekday() { return BsCalendar.weekdayOfJdn(jdn); }

    /** @return the day of the year, 1 = 1 Baisakh */
    public int getDayOfYear() { return jdn - (BsCalendar.ANCHOR_JDN + BsCalendar.YEAR_START[year - BsCalendar.FIRST_YEAR]) + 1; }

    /** @return the number of days in this month */
    public int lengthOfMonth() { return BsCalendar.daysInMonth(year, month); }

    /** @return the number of days in this year */
    public int lengthOfYear() { return BsCalendar.daysInYear(year); }

    /** @return the Julian Day Number */
    public int toJdn() { return jdn; }

    /** @return days since 1970-01-01 (the same count as {@code LocalDate.toEpochDay()}) */
    public long toEpochDay() { return jdn - BsCalendar.UNIX_EPOCH_JDN; }

    /** @return the AD date as three integers: Gregorian from 1582-10-15, Julian before */
    public AdDate toAd() { return BsCalendar.adFromJdn(jdn); }

    // ---------------------------------------------------------------- arithmetic

    /**
     * @param n days to add (may be negative)
     * @return the new date
     * @throws NepaliDateException if outside BS 1000-5001
     */
    public NepaliDate plusDays(int n) { return fromJdnChecked((long) jdn + n); }

    /**
     * @param n days to subtract
     * @return the new date
     * @throws NepaliDateException if outside BS 1000-5001
     */
    public NepaliDate minusDays(int n) { return fromJdnChecked((long) jdn - n); }

    /**
     * @param n weeks to add (7 days each)
     * @return the new date
     * @throws NepaliDateException if outside BS 1000-5001
     */
    public NepaliDate plusWeeks(int n) { return fromJdnChecked(jdn + 7L * n); }

    /**
     * @param n weeks to subtract
     * @return the new date
     * @throws NepaliDateException if outside BS 1000-5001
     */
    public NepaliDate minusWeeks(int n) { return fromJdnChecked(jdn - 7L * n); }

    /**
     * Moves the month; if the day does not exist in the new month, it becomes that month's last day
     * (32 Jestha + 1 month = 31 Asar when Asar has 31 days).
     * @param n months to add (may be negative)
     * @return the new date
     * @throws NepaliDateException if outside BS 1000-5001
     */
    public NepaliDate plusMonths(int n) { return addMonths(n); }

    private NepaliDate addMonths(long n) {
        long total = year * 12L + (month - 1) + n;
        long y = Math.floorDiv(total, 12L);
        int m = (int) Math.floorMod(total, 12L) + 1;
        if (y < BsCalendar.FIRST_YEAR || y > BsCalendar.LAST_YEAR) throw BsCalendar.rangeError();
        int yy = (int) y;
        return new NepaliDate(yy, m, Math.min(day, BsCalendar.daysInMonth(yy, m)));
    }

    /**
     * @param n months to subtract
     * @return the new date, day clamped as in {@link #plusMonths(int)}
     * @throws NepaliDateException if outside BS 1000-5001
     */
    public NepaliDate minusMonths(int n) { return addMonths(-(long) n); }

    /**
     * Same as {@code plusMonths(12 * n)}.
     * @param n years to add
     * @return the new date
     * @throws NepaliDateException if outside BS 1000-5001
     */
    public NepaliDate plusYears(int n) { return addMonths(12L * n); }

    /**
     * @param n years to subtract
     * @return the new date
     * @throws NepaliDateException if outside BS 1000-5001
     */
    public NepaliDate minusYears(int n) { return addMonths(-12L * n); }

    /**
     * @param day the new day of the month
     * @return same year and month with that day
     * @throws NepaliDateException if the day does not exist in this month
     */
    public NepaliDate withDay(int day) { return new NepaliDate(year, month, day); }

    /**
     * @param month the new month, 1-12
     * @return same year, that month, the day clamped to the month's last day
     * @throws NepaliDateException if the month is not 1-12
     */
    public NepaliDate withMonth(int month) {
        if (month < 1 || month > 12) throw new NepaliDateException("BS month must be 1-12");
        return new NepaliDate(year, month, Math.min(day, BsCalendar.daysInMonth(year, month)));
    }

    /**
     * @param year the new year, 1000-5001
     * @return that year, same month, the day clamped to the month's last day
     * @throws NepaliDateException if the year is out of range
     */
    public NepaliDate withYear(int year) {
        if (year < BsCalendar.FIRST_YEAR || year > BsCalendar.LAST_YEAR) throw BsCalendar.yearError();
        return new NepaliDate(year, month, Math.min(day, BsCalendar.daysInMonth(year, month)));
    }

    /** @return the 1st of this month */
    public NepaliDate firstDayOfMonth() { return new NepaliDate(year, month, 1); }

    /** @return the last day of this month */
    public NepaliDate lastDayOfMonth() { return new NepaliDate(year, month, lengthOfMonth()); }

    /** @return 1 Baisakh of this year */
    public NepaliDate firstDayOfYear() { return new NepaliDate(year, 1, 1); }

    /** @return the last day of Chaitra of this year */
    public NepaliDate lastDayOfYear() { return new NepaliDate(year, 12, BsCalendar.daysInMonth(year, 12)); }

    // ---------------------------------------------------------------- comparing

    /** Compares by day: negative, zero or positive. */
    @Override
    public int compareTo(NepaliDate other) { return Integer.compare(jdn, other.jdn); }

    /**
     * @param other another date
     * @return true if this date is earlier
     */
    public boolean isBefore(NepaliDate other) { return jdn < other.jdn; }

    /**
     * @param other another date
     * @return true if this date is later
     */
    public boolean isAfter(NepaliDate other) { return jdn > other.jdn; }

    /**
     * @param other another date
     * @return true if both are the same day
     */
    public boolean isEqual(NepaliDate other) { return jdn == other.jdn; }

    @Override
    public boolean equals(Object o) { return o instanceof NepaliDate && ((NepaliDate) o).jdn == jdn; }

    @Override
    public int hashCode() { return jdn; }

    /** @return the ISO form {@code yyyy-MM-dd} with ASCII digits */
    @Override
    public String toString() { return BsCalendar.isoString(year, month, day); }

    /**
     * @param end the other date
     * @return {@code end.toJdn() - this.toJdn()}, negative if {@code end} is earlier
     */
    public int daysUntil(NepaliDate end) { return end.jdn - jdn; }

    /**
     * Years, months and days from this date to {@code end}, counted the way an age is counted.
     * If {@code end} is earlier, all three parts are negative.
     * @param end the other date
     * @return the period
     */
    public NepaliPeriod periodUntil(NepaliDate end) {
        if (end.isBefore(this)) {
            NepaliPeriod p = end.periodUntil(this);
            return new NepaliPeriod(-p.getYears(), -p.getMonths(), -p.getDays());
        }
        int total = (end.year * 12 + end.month) - (year * 12 + month);
        if (end.day < day) total -= 1;
        int days = end.jdn - plusMonths(total).jdn;
        return new NepaliPeriod(Math.floorDiv(total, 12), Math.floorMod(total, 12), days);
    }

    /**
     * @param end the other date
     * @return whole months of {@link #periodUntil} ({@code years * 12 + months})
     */
    public int monthsUntil(NepaliDate end) { return periodUntil(end).toTotalMonths(); }

    /**
     * @param end the other date
     * @return whole years of {@link #periodUntil}
     */
    public int yearsUntil(NepaliDate end) { return periodUntil(end).getYears(); }

    // ---------------------------------------------------------------- Nepal fiscal year

    /** @return the Nepal fiscal year (1 Shrawan - last day of Asar): the year if month &gt;= 4, else year - 1 */
    public int getFiscalYear() { return month >= 4 ? year : year - 1; }

    /** @return 1 = Shrawan-Asoj, 2 = Kartik-Poush, 3 = Magh-Chaitra, 4 = Baisakh-Asar */
    public int getFiscalQuarter() { return month >= 4 ? (month - 4) / 3 + 1 : 4; }

    /** @return the fiscal year label in English digits, for example {@code "2082/83"} */
    public String fiscalYearLabel() { return fiscalYearLabel("en"); }

    /**
     * @param lang "en", "ne" or "hi" (Devanagari digits for ne and hi)
     * @return the fiscal year label, for example {@code "2082/83"}, in Devanagari digits for ne and hi
     * @throws NepaliDateException for another language code
     */
    public String fiscalYearLabel(String lang) {
        int fy = getFiscalYear();
        String s = fy + "/" + BsCalendar.pad((fy + 1) % 100, 2);
        return BsCalendar.langIndex(lang) == 0 ? s : BsCalendar.toDevanagari(s);
    }

    /**
     * @param fy fiscal year
     * @return 1 Shrawan of {@code fy}
     * @throws NepaliDateException if outside BS 1000-5001
     */
    public static NepaliDate fiscalYearStart(int fy) { return new NepaliDate(fy, 4, 1); }

    /**
     * @param fy fiscal year
     * @return the last day of Asar of {@code fy + 1}
     * @throws NepaliDateException if outside BS 1000-5001
     */
    public static NepaliDate fiscalYearEnd(int fy) {
        if (fy == Integer.MAX_VALUE) throw BsCalendar.yearError();
        return new NepaliDate(fy + 1, 3, BsCalendar.daysInMonth(fy + 1, 3));
    }

    // ---------------------------------------------------------------- month calendar

    /**
     * The weeks of a month for a calendar screen: each week has 7 entries, Sunday first; {@code null} before
     * the 1st and after the last day. 5 or 6 weeks. The lists cannot be changed.
     * @param year BS year
     * @param month BS month
     * @return the weeks
     * @throws NepaliDateException if the month does not exist
     */
    public static List<List<NepaliDate>> monthGrid(int year, int month) {
        NepaliDate first = new NepaliDate(year, month, 1);
        int len = first.lengthOfMonth();
        List<List<NepaliDate>> weeks = new ArrayList<List<NepaliDate>>(6);
        List<NepaliDate> week = new ArrayList<NepaliDate>(7);
        for (int i = 0; i < first.getWeekday(); i++) week.add(null);
        for (int d = 1; d <= len; d++) {
            week.add(new NepaliDate(year, month, d));
            if (week.size() == 7) {
                weeks.add(Collections.unmodifiableList(week));
                week = new ArrayList<NepaliDate>(7);
            }
        }
        if (!week.isEmpty()) {
            while (week.size() < 7) week.add(null);
            weeks.add(Collections.unmodifiableList(week));
        }
        return Collections.unmodifiableList(weeks);
    }

    // ---------------------------------------------------------------- names and formatting

    /** @return the English month name, for example "Baisakh" */
    public String monthName() { return monthName("en"); }

    /**
     * @param lang "en", "ne" or "hi"
     * @return the month name
     * @throws NepaliDateException for another language code
     */
    public String monthName(String lang) { return BsCalendar.monthName(month, BsCalendar.langIndex(lang)); }

    /** @return the English weekday name, for example "Sunday" */
    public String weekdayName() { return weekdayName("en"); }

    /**
     * @param lang "en", "ne" or "hi"
     * @return the weekday name
     * @throws NepaliDateException for another language code
     */
    public String weekdayName(String lang) { return BsCalendar.weekdayName(getWeekday(), BsCalendar.langIndex(lang)); }

    /**
     * Formats in English; see {@link #format(String, String)}.
     * @param pattern the pattern
     * @return the formatted text
     * @throws NepaliDateException for an invalid pattern
     */
    public String format(String pattern) { return format(pattern, "en"); }

    /**
     * Formats the date. Tokens: {@code yyyy} year, {@code yy} last two digits of the year, {@code MMMM} month
     * name, {@code MM} month with 2 digits, {@code M} month, {@code dd} day with 2 digits, {@code d} day,
     * {@code EEEE} weekday name, {@code EEE} short weekday name. Text in single quotes is copied as it is
     * ({@code ''} is one quote). Any other ASCII letter is an error; every other character is copied.
     * For "ne" and "hi" numbers are written in Devanagari digits.
     * @param pattern the pattern, for example {@code "d MMMM yyyy, EEEE"}
     * @param lang "en", "ne" or "hi"
     * @return the formatted text
     * @throws NepaliDateException for an invalid pattern or language code
     */
    public String format(String pattern, String lang) {
        int L = BsCalendar.langIndex(lang);
        String p = String.valueOf(pattern);
        StringBuilder out = new StringBuilder();
        int i = 0;
        while (i < p.length()) {
            char c = p.charAt(i);
            if (c == '\'') {
                int j = i + 1;
                StringBuilder lit = new StringBuilder();
                while (true) {
                    if (j >= p.length()) throw new NepaliDateException("Unclosed quote in pattern");
                    if (p.charAt(j) == '\'') {
                        if (j + 1 < p.length() && p.charAt(j + 1) == '\'') {
                            lit.append('\'');
                            j += 2;
                            continue;
                        }
                        break;
                    }
                    lit.append(p.charAt(j++));
                }
                out.append(j == i + 1 ? "'" : lit.toString());
                i = j + 1;
                continue;
            }
            if ((c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z')) {
                int j = i;
                while (j < p.length() && p.charAt(j) == c) j++;
                int run = j - i;
                if (c == 'y' && run == 4) out.append(num(BsCalendar.pad(year, 4), L));
                else if (c == 'y' && run == 2) out.append(num(BsCalendar.pad(year % 100, 2), L));
                else if (c == 'M' && run == 4) out.append(BsCalendar.monthName(month, L));
                else if (c == 'M' && run == 2) out.append(num(BsCalendar.pad(month, 2), L));
                else if (c == 'M' && run == 1) out.append(num(Integer.toString(month), L));
                else if (c == 'd' && run == 2) out.append(num(BsCalendar.pad(day, 2), L));
                else if (c == 'd' && run == 1) out.append(num(Integer.toString(day), L));
                else if (c == 'E' && run == 4) out.append(BsCalendar.weekdayName(getWeekday(), L));
                else if (c == 'E' && run == 3) out.append(BsCalendar.weekdayShortName(getWeekday(), L));
                else throw new NepaliDateException("Unknown pattern letters \"" + p.substring(i, j) + "\"");
                i = j;
                continue;
            }
            out.append(c);
            i++;
        }
        return out.toString();
    }

    private static String num(String s, int langIndex) { return langIndex == 0 ? s : BsCalendar.toDevanagari(s); }

    // ---------------------------------------------------------------- serialization

    private Object readResolve() throws ObjectStreamException {
        try {
            return new NepaliDate(year, month, day);
        } catch (NepaliDateException e) {
            throw new InvalidObjectException(e.getMessage());
        }
    }
}
