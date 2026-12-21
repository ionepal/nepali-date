// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).
package com.ionepal.nepalidate;

/**
 * Thrown when a Bikram Sambat date, an AD date, a language code or a format pattern is not valid,
 * or when a result would fall outside BS 1000-01-01 ... the last day of BS 5001.
 */
public class NepaliDateException extends IllegalArgumentException {
    private static final long serialVersionUID = 1L;

    /** @param message what was wrong */
    public NepaliDateException(String message) {
        super(message);
    }
}
