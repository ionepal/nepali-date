// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).
package com.ionepal.nepalidatepicker.compose

import androidx.compose.runtime.Composable
import androidx.compose.runtime.Stable
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.saveable.Saver
import androidx.compose.runtime.saveable.listSaver
import androidx.compose.runtime.saveable.rememberSaveable
import androidx.compose.runtime.setValue
import com.ionepal.nepalidate.NepaliDate
import com.ionepal.nepalidatepicker.NavState
import com.ionepal.nepalidatepicker.PickerLogic
import com.ionepal.nepalidatepicker.SelectionMode
import com.ionepal.nepalidatepicker.ViewMode
import com.ionepal.nepalidatepicker.YearMonth

/**
 * The state of a Compose picker: the selection and the month shown. Create it with
 * [rememberNepaliDatePickerState] (kept across configuration changes) or with the constructor.
 *
 * The month shown first is [initialDisplayedMonth]'s month, else the selection's, else today's clamped to
 * [minDate]…[maxDate] (PICKER-SPEC §5).
 */
@Stable
class NepaliDatePickerState(
    initialSelectedDate: NepaliDate? = null,
    val mode: SelectionMode = SelectionMode.SINGLE,
    initialRangeStart: NepaliDate? = null,
    initialRangeEnd: NepaliDate? = null,
    initialDisplayedMonth: NepaliDate? = null,
    minDate: NepaliDate = NepaliDate.MIN,
    maxDate: NepaliDate = NepaliDate.MAX,
) {
    /** The selected date (single mode). */
    var selectedDate: NepaliDate? by mutableStateOf(initialSelectedDate)

    /** Start of the range (range mode). */
    var rangeStart: NepaliDate? by mutableStateOf(PickerLogic.normalizeRange(initialRangeStart, initialRangeEnd).first)

    /** End of the range (range mode); null while only the start is chosen. */
    var rangeEnd: NepaliDate? by mutableStateOf(PickerLogic.normalizeRange(initialRangeStart, initialRangeEnd).second)

    internal var nav: NavState by mutableStateOf(
        PickerLogic.showDate(
            initialDisplayedMonth ?: initialSelectedDate ?: PickerLogic.normalizeRange(initialRangeStart, initialRangeEnd).first
                ?: PickerLogic.clamp(NepaliDate.today(), minDate, maxDate),
        ),
    )

    /** Year of the month shown. */
    val displayedYear: Int get() = nav.ym.year

    /** Month shown, 1 = Baisakh … 12 = Chaitra. */
    val displayedMonth: Int get() = nav.ym.month

    /** Shows the days of a month. */
    fun showMonth(year: Int, month: Int) {
        NepaliDate.of(year, month, 1) // validates
        nav = PickerLogic.initialNav(YearMonth(year, month))
    }

    /** Sets the range (put in order). */
    fun setRange(start: NepaliDate?, end: NepaliDate?) {
        val r = PickerLogic.normalizeRange(start, end)
        rangeStart = r.first
        rangeEnd = r.second
    }

    companion object {
        /** Saves the selection and the month shown (as strings and ints). */
        val Saver: Saver<NepaliDatePickerState, Any> = listSaver(
            save = {
                listOf<Any?>(
                    it.selectedDate?.toString(),
                    it.rangeStart?.toString(),
                    it.rangeEnd?.toString(),
                    it.mode.name,
                    it.nav.ym.year,
                    it.nav.ym.month,
                    it.nav.mode.name,
                    it.nav.yearPage,
                )
            },
            restore = { list ->
                val year = list[4] as Int
                val month = list[5] as Int
                val state = NepaliDatePickerState(
                    initialSelectedDate = (list[0] as String?)?.let { NepaliDate.parse(it) },
                    mode = SelectionMode.valueOf(list[3] as String),
                    initialRangeStart = (list[1] as String?)?.let { NepaliDate.parse(it) },
                    initialRangeEnd = (list[2] as String?)?.let { NepaliDate.parse(it) },
                    initialDisplayedMonth = NepaliDate.of(year, month, 1),
                )
                state.nav = NavState(ViewMode.valueOf(list[6] as String), YearMonth(year, month), list[7] as Int)
                state
            },
        )
    }
}

/** A [NepaliDatePickerState] remembered across recompositions and configuration changes. */
@Composable
fun rememberNepaliDatePickerState(
    initialSelectedDate: NepaliDate? = null,
    initialDisplayedMonth: NepaliDate? = null,
    minDate: NepaliDate = NepaliDate.MIN,
    maxDate: NepaliDate = NepaliDate.MAX,
    mode: SelectionMode = SelectionMode.SINGLE,
    initialRangeStart: NepaliDate? = null,
    initialRangeEnd: NepaliDate? = null,
): NepaliDatePickerState = rememberSaveable(saver = NepaliDatePickerState.Saver) {
    NepaliDatePickerState(
        initialSelectedDate = initialSelectedDate,
        mode = mode,
        initialRangeStart = initialRangeStart,
        initialRangeEnd = initialRangeEnd,
        initialDisplayedMonth = initialDisplayedMonth,
        minDate = minDate,
        maxDate = maxDate,
    )
}

/** A range-mode [NepaliDatePickerState] for [NepaliDateRangePicker]. */
@Composable
fun rememberNepaliDateRangePickerState(
    initialRangeStart: NepaliDate? = null,
    initialRangeEnd: NepaliDate? = null,
    initialDisplayedMonth: NepaliDate? = null,
    minDate: NepaliDate = NepaliDate.MIN,
    maxDate: NepaliDate = NepaliDate.MAX,
): NepaliDatePickerState = rememberNepaliDatePickerState(
    initialDisplayedMonth = initialDisplayedMonth,
    minDate = minDate,
    maxDate = maxDate,
    mode = SelectionMode.RANGE,
    initialRangeStart = initialRangeStart,
    initialRangeEnd = initialRangeEnd,
)
