// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).
package com.ionepal.nepalidate;

/**
 * Bikram Sambat calendar data and short helper functions: the data range and version, days in a month or
 * year, AD/BS conversion as plain integers, month and weekday names, and digit conversion.
 *
 * <p>Every date from {@link #FIRST_YEAR} to {@link #LAST_YEAR} follows {@link #CALENDAR_RULE} (Surya-Dhruva 1.0),
 * the fixed Jyotis Patro calendar standard built on the Surya Siddhanta. The month table is the same in every
 * ionepal library and is frozen: no date changes under version 1.0.
 *
 * <p>Uses only {@code int}, {@code long} and {@code String}; safe on every Android version.
 */
public final class BsCalendar {
    private BsCalendar() {}

    // The values below are read through id() so that they are not compile-time constants: code compiled
    // against one version of this library reports the data of the version it actually runs with.

    /** Version of the month table, for example {@code "2026-12-21"}. */
    public static final String DATA_VERSION = id(Data.VERSION);
    /** First BS year supported (1000). */
    public static final int FIRST_YEAR = id(Data.FIRST_YEAR);
    /** Last BS year supported (5001). */
    public static final int LAST_YEAR = id(Data.LAST_YEAR);
    /** The calendar rule every date follows: {@code "Surya-Dhruva 1.0"}. See https://ionepal.com/surya-dhruva */
    public static final String CALENDAR_RULE = id("Surya-Dhruva 1.0");

    private static String id(String s) { return s; }
    private static int id(int i) { return i; }

    static final int ANCHOR_JDN = Data.ANCHOR_JDN;
    static final long GREGORIAN_START_JDN = 2299161L; // 1582-10-15
    static final long UNIX_EPOCH_JDN = 2440588L;      // 1970-01-01

    /** Day offset of 1 Baisakh of every year from 1 Baisakh FIRST_YEAR, plus the end of the last year. */
    static final int[] YEAR_START = new int[Data.LAST_YEAR - Data.FIRST_YEAR + 2];
    static {
        int acc = 0;
        for (int y = 0; y <= Data.LAST_YEAR - Data.FIRST_YEAR; y++) {
            YEAR_START[y] = acc;
            for (int m = 0; m < 12; m++) acc += 29 + (Data.MONTHS.charAt(y * 12 + m) - '0');
            YEAR_START[y + 1] = acc;
        }
    }
    static final int MIN_JDN = ANCHOR_JDN;
    static final int MAX_JDN = ANCHOR_JDN + YEAR_START[YEAR_START.length - 1] - 1;

    private static final String[][] MONTH_NAMES = {
        {"Baisakh", "Jestha", "Asar", "Shrawan", "Bhadra", "Asoj", "Kartik", "Mangsir", "Poush", "Magh", "Falgun", "Chaitra"},
        {"\u0935\u0948\u0936\u093e\u0916", "\u091c\u0947\u0920", "\u0905\u0938\u093e\u0930", "\u0938\u093e\u0909\u0928", "\u092d\u0926\u094c", "\u0905\u0938\u094b\u091c", "\u0915\u093e\u0924\u094d\u0924\u093f\u0915", "\u092e\u0902\u0938\u093f\u0930", "\u092a\u0941\u0938", "\u092e\u093e\u0918", "\u092b\u093e\u0917\u0941\u0928", "\u091a\u0948\u0924"},
        {"\u0935\u0948\u0936\u093e\u0916", "\u091c\u0947\u0920", "\u0905\u0938\u093e\u0930", "\u0938\u093e\u0909\u0928", "\u092d\u0926\u094c", "\u0905\u0938\u094b\u091c", "\u0915\u093e\u0930\u094d\u0924\u093f\u0915", "\u092e\u0902\u0938\u093f\u0930", "\u092a\u0941\u0938", "\u092e\u093e\u0918", "\u092b\u093e\u0917\u0941\u0928", "\u091a\u0948\u0924"},
    };
    private static final String[][] WEEKDAY_NAMES = {
        {"Sunday", "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday"},
        {"\u0906\u0907\u0924\u092c\u093e\u0930", "\u0938\u094b\u092e\u092c\u093e\u0930", "\u092e\u0919\u094d\u0917\u0932\u092c\u093e\u0930", "\u092c\u0941\u0927\u092c\u093e\u0930", "\u092c\u093f\u0939\u0940\u092c\u093e\u0930", "\u0936\u0941\u0915\u094d\u0930\u092c\u093e\u0930", "\u0936\u0928\u093f\u092c\u093e\u0930"},
        {"\u0930\u0935\u093f\u0935\u093e\u0930", "\u0938\u094b\u092e\u0935\u093e\u0930", "\u092e\u0902\u0917\u0932\u0935\u093e\u0930", "\u092c\u0941\u0927\u0935\u093e\u0930", "\u0917\u0941\u0930\u0941\u0935\u093e\u0930", "\u0936\u0941\u0915\u094d\u0930\u0935\u093e\u0930", "\u0936\u0928\u093f\u0935\u093e\u0930"},
    };
    private static final String[][] WEEKDAY_SHORT_NAMES = {
        {"Sun", "Mon", "Tue", "Wed", "Thu", "Fri", "Sat"},
        {"\u0906\u0907\u0924", "\u0938\u094b\u092e", "\u092e\u0919\u094d\u0917\u0932", "\u092c\u0941\u0927", "\u092c\u093f\u0939\u0940", "\u0936\u0941\u0915\u094d\u0930", "\u0936\u0928\u093f"},
        {"\u0930\u0935\u093f", "\u0938\u094b\u092e", "\u092e\u0902\u0917\u0932", "\u092c\u0941\u0927", "\u0917\u0941\u0930\u0941", "\u0936\u0941\u0915\u094d\u0930", "\u0936\u0928\u093f"},
    };

    /** 0 for "en", 1 for "ne", 2 for "hi"; anything else is an error. */
    static int langIndex(String lang) {
        if ("en".equals(lang)) return 0;
        if ("ne".equals(lang)) return 1;
        if ("hi".equals(lang)) return 2;
        throw new NepaliDateException("Language must be en, ne or hi, not " + lang);
    }

    static String monthName(int month, int langIndex) { return MONTH_NAMES[langIndex][month - 1]; }
    static String weekdayName(int weekday, int langIndex) { return WEEKDAY_NAMES[langIndex][weekday]; }
    static String weekdayShortName(int weekday, int langIndex) { return WEEKDAY_SHORT_NAMES[langIndex][weekday]; }

    /**
     * The 12 month names, Baisakh first.
     * @param lang "en", "ne" or "hi"
     * @return a new array (changing it changes nothing in the library)
     * @throws NepaliDateException for another language code
     */
    public static String[] monthNames(String lang) { return MONTH_NAMES[langIndex(lang)].clone(); }

    /**
     * The 7 weekday names, Sunday first.
     * @param lang "en", "ne" or "hi"
     * @return a new array
     * @throws NepaliDateException for another language code
     */
    public static String[] weekdayNames(String lang) { return WEEKDAY_NAMES[langIndex(lang)].clone(); }

    /**
     * The 7 short weekday names, Sunday first.
     * @param lang "en", "ne" or "hi"
     * @return a new array
     * @throws NepaliDateException for another language code
     */
    public static String[] weekdayShortNames(String lang) { return WEEKDAY_SHORT_NAMES[langIndex(lang)].clone(); }

    /**
     * Days in a BS month.
     * @param year BS year, {@link #FIRST_YEAR}-{@link #LAST_YEAR}
     * @param month 1 = Baisakh ... 12 = Chaitra
     * @return 29 ... 32
     * @throws NepaliDateException if the year or month is out of range
     */
    public static int daysInMonth(int year, int month) {
        if (year < Data.FIRST_YEAR || year > Data.LAST_YEAR) throw yearError();
        if (month < 1 || month > 12) throw new NepaliDateException("BS month must be 1-12");
        return 29 + (Data.MONTHS.charAt((year - Data.FIRST_YEAR) * 12 + month - 1) - '0');
    }

    /**
     * Days in a BS year.
     * @param year BS year, {@link #FIRST_YEAR}-{@link #LAST_YEAR}
     * @return 365 or 366 (as the table gives)
     * @throws NepaliDateException if the year is out of range
     */
    public static int daysInYear(int year) {
        if (year < Data.FIRST_YEAR || year > Data.LAST_YEAR) throw yearError();
        return YEAR_START[year - Data.FIRST_YEAR + 1] - YEAR_START[year - Data.FIRST_YEAR];
    }

    /**
     * Whether a BS date exists. Never throws.
     * @param year BS year
     * @param month BS month
     * @param day day of the month
     * @return true if the date exists in BS 1000-5001
     */
    public static boolean isValidBs(int year, int month, int day) {
        if (year < Data.FIRST_YEAR || year > Data.LAST_YEAR || month < 1 || month > 12) return false;
        return day >= 1 && day <= daysInMonth(year, month);
    }

    /**
     * BS date of an AD date.
     * @param year AD year
     * @param month AD month 1-12
     * @param day AD day
     * @return the BS date
     * @throws NepaliDateException if the AD date does not exist or is outside BS 1000-5001
     */
    public static NepaliDate adToBs(int year, int month, int day) { return NepaliDate.fromAd(year, month, day); }

    /**
     * AD date of a BS date.
     * @param year BS year
     * @param month BS month
     * @param day BS day
     * @return the AD date (Gregorian from 1582-10-15, Julian before)
     * @throws NepaliDateException if the BS date does not exist
     */
    public static AdDate bsToAd(int year, int month, int day) { return NepaliDate.of(year, month, day).toAd(); }

    /**
     * Julian Day Number of an AD date: Gregorian from 1582-10-15, Julian before. Does not validate.
     * @param year AD year
     * @param month AD month
     * @param day AD day
     * @return the JDN
     */
    public static long jdnFromAd(int year, int month, int day) {
        long a = Math.floorDiv(14L - month, 12L), y = year + 4800L - a, m = month + 12L * a - 3;
        long greg = day + Math.floorDiv(153L * m + 2, 5L) + 365L * y + Math.floorDiv(y, 4L)
                - Math.floorDiv(y, 100L) + Math.floorDiv(y, 400L) - 32045L;
        return greg >= GREGORIAN_START_JDN ? greg : day + Math.floorDiv(153L * m + 2, 5L) + 365L * y + Math.floorDiv(y, 4L) - 32083L;
    }

    /**
     * AD date of a Julian Day Number: Gregorian from 1582-10-15, Julian before.
     * @param jdn the Julian Day Number
     * @return the AD date
     */
    public static AdDate adFromJdn(long jdn) {
        long b = 0, c;
        if (jdn >= GREGORIAN_START_JDN) {
            long a = jdn + 32044L;
            b = Math.floorDiv(4L * a + 3, 146097L);
            c = a - Math.floorDiv(146097L * b, 4L);
        } else {
            c = jdn + 32082L;
        }
        long d = Math.floorDiv(4L * c + 3, 1461L), e = c - Math.floorDiv(1461L * d, 4L), m = Math.floorDiv(5L * e + 2, 153L);
        return new AdDate((int) (100L * b + d - 4800L + Math.floorDiv(m, 10L)),
                (int) (m + 3 - 12L * Math.floorDiv(m, 10L)),
                (int) (e - Math.floorDiv(153L * m + 2, 5L) + 1));
    }

    static boolean isValidAd(int year, int month, int day) {
        if (month < 1 || month > 12 || day < 1 || day > 31) return false;
        AdDate back = adFromJdn(jdnFromAd(year, month, day));
        return back.getYear() == year && back.getMonth() == month && back.getDay() == day;
    }

    /**
     * Weekday of a Julian Day Number.
     * @param jdn the Julian Day Number
     * @return 0 = Sunday ... 6 = Saturday
     */
    public static int weekdayOfJdn(long jdn) { return (int) Math.floorMod(jdn + 1, 7L); }

    /**
     * Replaces the ASCII digits 0-9 with Devanagari digits.
     * @param text any text
     * @return the text with Devanagari digits
     */
    public static String toDevanagari(String text) {
        String s = String.valueOf(text);
        StringBuilder b = new StringBuilder(s.length());
        for (int i = 0; i < s.length(); i++) {
            char c = s.charAt(i);
            b.append(c >= '0' && c <= '9' ? (char) (0x0966 + (c - '0')) : c);
        }
        return b.toString();
    }

    /**
     * Replaces the Devanagari digits with ASCII digits 0-9.
     * @param text any text
     * @return the text with ASCII digits
     */
    public static String toAsciiDigits(String text) {
        String s = String.valueOf(text);
        StringBuilder b = new StringBuilder(s.length());
        for (int i = 0; i < s.length(); i++) {
            char c = s.charAt(i);
            b.append(c >= 0x0966 && c <= 0x096F ? (char) ('0' + (c - 0x0966)) : c);
        }
        return b.toString();
    }

    static NepaliDateException yearError() {
        return new NepaliDateException("BS year must be " + Data.FIRST_YEAR + "-" + Data.LAST_YEAR);
    }

    static NepaliDateException rangeError() {
        return new NepaliDateException("Date outside BS " + Data.FIRST_YEAR + "-" + Data.LAST_YEAR);
    }

    static String pad(long n, int width) {
        String s = Long.toString(n);
        if (s.length() >= width) return s;
        StringBuilder b = new StringBuilder(width);
        for (int i = s.length(); i < width; i++) b.append('0');
        return b.append(s).toString();
    }

    static String isoString(int y, int m, int d) { return pad(y, 4) + "-" + pad(m, 2) + "-" + pad(d, 2); }
}
