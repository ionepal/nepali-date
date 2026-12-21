// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).
package com.ionepal.nepalidate;

import java.io.Serializable;

/**
 * An AD (Common Era) date as three integers: the Gregorian calendar from 1582-10-15, the Julian calendar
 * before it (the historical convention). Immutable. For a {@code java.time.LocalDate} see {@link JavaTimeInterop}.
 */
public final class AdDate implements Serializable {
    private static final long serialVersionUID = 1L;

    private final int year;
    private final int month;
    private final int day;

    AdDate(int year, int month, int day) {
        this.year = year;
        this.month = month;
        this.day = day;
    }

    /** @return the AD year */
    public int getYear() { return year; }

    /** @return the AD month, 1 = January ... 12 = December */
    public int getMonth() { return month; }

    /** @return the day of the month */
    public int getDay() { return day; }

    @Override
    public boolean equals(Object o) {
        if (this == o) return true;
        if (!(o instanceof AdDate)) return false;
        AdDate a = (AdDate) o;
        return a.year == year && a.month == month && a.day == day;
    }

    @Override
    public int hashCode() { return (year * 12 + month) * 31 + day; }

    /** @return the ISO form {@code yyyy-MM-dd} */
    @Override
    public String toString() { return BsCalendar.isoString(year, month, day); }
}
