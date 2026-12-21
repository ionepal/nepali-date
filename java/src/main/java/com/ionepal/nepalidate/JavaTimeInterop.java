// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).
package com.ionepal.nepalidate;

import java.time.LocalDate;

/**
 * Conversions between {@link NepaliDate} and {@code java.time.LocalDate}, by day count, so the same
 * physical day is always kept.
 *
 * <p><b>Android:</b> {@code java.time} needs Android API 26+, or core library desugaring on older versions.
 * These methods are kept out of {@link NepaliDate} on purpose: {@code NepaliDate} itself never refers to
 * {@code java.time}, so it loads and works (including reflection and Java serialization, which look at all
 * of a class's method signatures) on every Android version. Only this class needs {@code java.time}, and only
 * when it is used.
 *
 * <p>{@code LocalDate} counts days in the proleptic Gregorian calendar, so before AD 1582-10-15 its
 * year-month-day labels differ from {@link NepaliDate#toAd()} (which uses the Julian calendar there);
 * the day is the same.
 *
 * <p>Kotlin: {@code JavaTimeInterop.toLocalDate(d)}, or define your own extension
 * {@code fun NepaliDate.toLocalDate() = JavaTimeInterop.toLocalDate(this)}.
 */
public final class JavaTimeInterop {
    private JavaTimeInterop() {}

    /**
     * @param date a BS date
     * @return the same day as a {@code LocalDate}
     */
    public static LocalDate toLocalDate(NepaliDate date) {
        return LocalDate.ofEpochDay(date.toEpochDay());
    }

    /**
     * @param date an AD date
     * @return the same day as a BS date
     * @throws NepaliDateException if outside BS 1000-5001
     */
    public static NepaliDate fromLocalDate(LocalDate date) {
        return NepaliDate.fromEpochDay(date.toEpochDay());
    }
}
