// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).
namespace IoNepal.NepaliDate;

/// <summary>
/// A difference between two Nepali dates counted the way an age is counted (see
/// <see cref="NepaliDate.PeriodUntil(NepaliDate)"/>). All three parts are negative when the end is earlier.
/// </summary>
/// <param name="Years">Whole years.</param>
/// <param name="Months">Whole months after the years (−11 … 11).</param>
/// <param name="Days">Days after the months.</param>
public readonly record struct NepaliPeriod(int Years, int Months, int Days);
