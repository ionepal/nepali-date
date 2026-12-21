// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).
// Public types shared by the classic Views and the Compose pickers. Pure Kotlin: no Android classes here.
package com.ionepal.nepalidatepicker

import com.ionepal.nepalidate.NepaliDate

/** Whether the picker chooses one date or a range (start and end, end on or after start). */
enum class SelectionMode { SINGLE, RANGE }

/** Returns `true` for a date that may not be chosen (spec setting `isDateDisabled`). */
fun interface DateFilter {
    fun isDisabled(date: NepaliDate): Boolean
}

/** Gives a day a label, dot or text colour, for holidays and events (spec setting `dayDecorator`). */
fun interface DayDecorator {
    fun decorate(date: NepaliDate): DayDecoration?
}

/**
 * How one day is decorated. Colours are ARGB integers (`0xFFD32F2F.toInt()`, `Color.RED`, `Color(…).toArgb()`).
 *
 * @property label short text drawn under the day number (keep it to a few letters) and read by TalkBack
 * @property dotColor colour of a small dot under the day number (drawn when there is no label; colours the label otherwise)
 * @property textColor colour of the day number (selection and disabled colours still win)
 * @property tooltip longer text read by TalkBack after the day's name
 */
data class DayDecoration @JvmOverloads constructor(
    val label: String? = null,
    val dotColor: Int? = null,
    val textColor: Int? = null,
    val tooltip: String? = null,
)

/**
 * Every setting of the picker (PICKER-SPEC §3) except the value, the mode, `disabled` and `readOnly`, which
 * belong to each picker. Immutable; use [copy] to change one setting. The constructor checks the values and
 * throws [IllegalArgumentException] for a bad one.
 *
 * @property language `"en"`, `"ne"` (default) or `"hi"`: month and weekday names, buttons, accessibility labels
 * @property devanagariDigits digits in the grid, title and field; `null` = Devanagari for ne and hi, ASCII for en
 * @property firstDayOfWeek 0 = Sunday (default) … 6 = Saturday
 * @property weekendDays weekdays coloured as holidays, 0 = Sunday … 6 = Saturday; default Saturday
 * @property minDate first date that can be chosen; navigation stops at its month
 * @property maxDate last date that can be chosen; navigation stops at its month
 * @property isDateDisabled optional filter; days for which it returns true cannot be chosen
 * @property dayDecorator optional decorations for holidays and events
 * @property showAdDates small AD day numbers in the cells and the AD months under the title
 * @property showOtherMonths show (faded, selectable) the days of the neighbouring months in the 6-week grid
 * @property showTodayButton footer button that selects today
 * @property showClearButton footer button that clears the selection
 * @property displayFormat library format pattern for the field, default `d MMMM yyyy`
 * @property placeholder field placeholder; `null` = the language's default
 */
data class NepaliDatePickerSettings(
    val language: String = "ne",
    val devanagariDigits: Boolean? = null,
    val firstDayOfWeek: Int = 0,
    val weekendDays: Set<Int> = setOf(6),
    val minDate: NepaliDate = NepaliDate.MIN,
    val maxDate: NepaliDate = NepaliDate.MAX,
    val isDateDisabled: DateFilter? = null,
    val dayDecorator: DayDecorator? = null,
    val showAdDates: Boolean = false,
    val showOtherMonths: Boolean = true,
    val showTodayButton: Boolean = true,
    val showClearButton: Boolean = false,
    val displayFormat: String = "d MMMM yyyy",
    val placeholder: String? = null,
) {
    init {
        require(language == "en" || language == "ne" || language == "hi") {
            "language must be en, ne or hi, not $language"
        }
        require(firstDayOfWeek in 0..6) { "firstDayOfWeek must be 0-6, not $firstDayOfWeek" }
        require(weekendDays.all { it in 0..6 }) { "weekendDays must be 0-6: $weekendDays" }
        require(!minDate.isAfter(maxDate)) { "minDate $minDate is after maxDate $maxDate" }
        // Checks the pattern now rather than when the field first shows a date (throws for unknown letters).
        NepaliDate.MIN.format(displayFormat, "en")
    }

    /** The digits actually used: [devanagariDigits], or Devanagari for ne/hi and ASCII for en. */
    val useDevanagariDigits: Boolean
        get() = devanagariDigits ?: (language != "en")
}

/** Called when the user chooses a date (or clears it: `null`). */
fun interface OnDateChangeListener {
    fun onDateChange(date: NepaliDate?)
}

/** Called when the user changes the range; `end` is `null` while only the start has been chosen. */
fun interface OnRangeChangeListener {
    fun onRangeChange(start: NepaliDate?, end: NepaliDate?)
}

/** Called when another month is shown (`month` 1 = Baisakh … 12 = Chaitra). */
fun interface OnMonthChangeListener {
    fun onMonthChange(year: Int, month: Int)
}

/** Called when a dialog or popup opens. */
fun interface OnOpenListener {
    fun onOpen()
}

/** Called when a dialog or popup closes, whether a date was chosen or not. */
fun interface OnCloseListener {
    fun onClose()
}
