// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).
package com.ionepal.nepalidate;

import java.io.Serializable;

/**
 * A difference between two BS dates in years, months and days, counted the way an age is counted
 * (see {@link NepaliDate#periodUntil(NepaliDate)}). All three parts are negative when the end is earlier.
 * Immutable.
 */
public final class NepaliPeriod implements Serializable {
    private static final long serialVersionUID = 1L;

    private final int years;
    private final int months;
    private final int days;

    NepaliPeriod(int years, int months, int days) {
        this.years = years;
        this.months = months;
        this.days = days;
    }

    /** @return whole years */
    public int getYears() { return years; }

    /** @return whole months after the years, -11 ... 11 */
    public int getMonths() { return months; }

    /** @return days after the years and months */
    public int getDays() { return days; }

    /** @return {@code years * 12 + months} */
    public int toTotalMonths() { return years * 12 + months; }

    @Override
    public boolean equals(Object o) {
        if (this == o) return true;
        if (!(o instanceof NepaliPeriod)) return false;
        NepaliPeriod p = (NepaliPeriod) o;
        return p.years == years && p.months == months && p.days == days;
    }

    @Override
    public int hashCode() { return (years * 31 + months) * 31 + days; }

    /** @return for example {@code P1Y2M3D} (ISO 8601 style) */
    @Override
    public String toString() { return "P" + years + "Y" + months + "M" + days + "D"; }
}
