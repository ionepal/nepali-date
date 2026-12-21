// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).
package com.ionepal.nepalidatepicker

import android.content.Context
import android.content.res.ColorStateList
import android.graphics.Color
import android.graphics.Typeface
import android.graphics.drawable.GradientDrawable
import android.os.Bundle
import android.os.Parcelable
import android.util.AttributeSet
import android.util.TypedValue
import android.view.Gravity
import android.view.KeyEvent
import android.view.View
import android.view.ViewGroup
import android.widget.Button
import android.widget.ImageButton
import android.widget.ImageView
import android.widget.LinearLayout
import android.widget.TextView
import androidx.annotation.StyleRes
import androidx.core.os.BundleCompat
import androidx.core.view.ViewCompat
import androidx.core.view.accessibility.AccessibilityNodeInfoCompat.AccessibilityActionCompat
import com.ionepal.nepalidate.NepaliDate
import kotlin.math.max
import kotlin.math.roundToInt

/**
 * An inline Bikram Sambat calendar (PICKER-SPEC §1–§5) for classic Android Views, usable from Kotlin and Java.
 *
 * A light `LinearLayout`: a header of real views (previous / next buttons and a title that opens the month and
 * year choosers), one custom-drawn grid for the 42 days (with a virtual accessibility node per day), and a footer
 * with the Today / Clear buttons. Every setting is available as a property / setter and as an XML attribute
 * (`app:npLanguage`, `app:npMinDate`, …); the look comes from the `NepaliDatePicker` style, the theme attribute
 * `nepaliDatePickerStyle`, `np…` colour attributes or [pickerTheme], defaulting to the app theme colours.
 *
 * ```xml
 * <com.ionepal.nepalidatepicker.NepaliCalendarView
 *     android:id="@+id/calendar"
 *     android:layout_width="wrap_content"
 *     android:layout_height="wrap_content"
 *     app:npLanguage="ne"
 *     app:npShowAdDates="true" />
 * ```
 *
 * Change listeners are called for the user's actions (taps, keys, footer buttons), not for values set in code.
 * The month listener is called whenever another month is shown.
 */
class NepaliCalendarView @JvmOverloads constructor(
    context: Context,
    attrs: AttributeSet? = null,
    defStyleAttr: Int = R.attr.nepaliDatePickerStyle,
    @StyleRes defStyleRes: Int = R.style.NepaliDatePicker,
) : LinearLayout(context, attrs, defStyleAttr, defStyleRes) {

    // Set at the end of init; overridden methods called by the super constructor check it.
    private var ready = false

    private var settingsValue: NepaliDatePickerSettings
    private var themeValue: NepaliPickerTheme
    private var strings: PickerStrings
    private var nav: NavState
    private var modeValue: SelectionMode
    private var selected: NepaliDate?
    private var startValue: NepaliDate?
    private var endValue: NepaliDate?
    private var readOnlyValue: Boolean
    private var focusDate: NepaliDate? = null

    /** False inside [NepaliDatePickerDialog], which shows its own button row. */
    internal var footerEnabled = true
        set(value) {
            field = value
            refresh()
        }

    /** True inside [NepaliDatePickerDialog]: no own background or elevation. */
    internal var embedded = false
        set(value) {
            field = value
            applyTheme()
        }

    private val headerRow = LinearLayout(context)
    private val prevButton = ImageButton(context)
    private val nextButton = ImageButton(context)
    private val titleBox = LinearLayout(context)
    private val titleView = TextView(context)
    private val subtitleView = TextView(context)
    internal val grid = MonthGridView(context)
    private val footerRow = LinearLayout(context)
    private val clearButton = Button(context)
    private val todayButton = Button(context)

    private var dateListener: OnDateChangeListener? = null
    private var rangeListener: OnRangeChangeListener? = null
    private var monthListener: OnMonthChangeListener? = null

    init {
        orientation = LinearLayout.VERTICAL
        val initial = ViewAttrs.read(context, attrs, defStyleAttr, defStyleRes)
        settingsValue = initial.settings
        modeValue = initial.mode
        selected = initial.selectedDate
        startValue = initial.rangeStart
        endValue = initial.rangeEnd
        readOnlyValue = initial.readOnly
        themeValue = NepaliPickerTheme.resolve(context, attrs, defStyleAttr, defStyleRes)
        strings = PickerResources.strings(context, settingsValue.language)
        val shown = if (modeValue == SelectionMode.RANGE) startValue else selected
        nav = PickerLogic.initialNav(PickerLogic.initialMonth(shown, NepaliDate.today(), settingsValue))
        buildChildren()
        ready = true
        applyTheme()
        refresh()
    }

    // ================================================================== public API

    /** All settings at once. Properties such as [language] change one setting. */
    var settings: NepaliDatePickerSettings
        get() = settingsValue
        set(value) = applySettings(value)

    /** The selected date in single mode (spec `value`). Setting it shows its month; listeners are not called. */
    var selectedDate: NepaliDate?
        get() = selected
        set(value) {
            selected = value
            if (value != null && modeValue == SelectionMode.SINGLE) showNav(PickerLogic.showDate(value)) else refresh()
        }

    var mode: SelectionMode
        get() = modeValue
        set(value) {
            if (value != modeValue) {
                modeValue = value
                refresh()
            }
        }

    /** Start of the selected range (range mode). */
    val rangeStart: NepaliDate? get() = startValue

    /** End of the selected range (range mode); null while only the start is chosen. */
    val rangeEnd: NepaliDate? get() = endValue

    /** Sets the range (the two are put in order). Shows the start's month; listeners are not called. */
    fun setRange(start: NepaliDate?, end: NepaliDate?) {
        val r = PickerLogic.normalizeRange(start, end)
        startValue = r.first
        endValue = r.second
        val first = r.first
        if (first != null && modeValue == SelectionMode.RANGE) showNav(PickerLogic.showDate(first)) else refresh()
    }

    var language: String
        get() = settingsValue.language
        set(value) = applySettings(settingsValue.copy(language = value))

    /** Devanagari digits; null = Devanagari for ne and hi, ASCII for en. */
    var devanagariDigits: Boolean?
        get() = settingsValue.devanagariDigits
        set(value) = applySettings(settingsValue.copy(devanagariDigits = value))

    var firstDayOfWeek: Int
        get() = settingsValue.firstDayOfWeek
        set(value) = applySettings(settingsValue.copy(firstDayOfWeek = value))

    var weekendDays: Set<Int>
        get() = settingsValue.weekendDays
        set(value) = applySettings(settingsValue.copy(weekendDays = value.toSet()))

    var minDate: NepaliDate
        get() = settingsValue.minDate
        set(value) = applySettings(settingsValue.copy(minDate = value))

    var maxDate: NepaliDate
        get() = settingsValue.maxDate
        set(value) = applySettings(settingsValue.copy(maxDate = value))

    /** Sets both limits at once (setting them one by one can fail while the old pair is in the way). */
    fun setDateLimits(min: NepaliDate, max: NepaliDate) = applySettings(settingsValue.copy(minDate = min, maxDate = max))

    /** Days for which the filter returns true cannot be chosen (spec `isDateDisabled`). */
    var dateFilter: DateFilter?
        get() = settingsValue.isDateDisabled
        set(value) = applySettings(settingsValue.copy(isDateDisabled = value))

    var dayDecorator: DayDecorator?
        get() = settingsValue.dayDecorator
        set(value) = applySettings(settingsValue.copy(dayDecorator = value))

    var showAdDates: Boolean
        get() = settingsValue.showAdDates
        set(value) = applySettings(settingsValue.copy(showAdDates = value))

    var showOtherMonths: Boolean
        get() = settingsValue.showOtherMonths
        set(value) = applySettings(settingsValue.copy(showOtherMonths = value))

    var showTodayButton: Boolean
        get() = settingsValue.showTodayButton
        set(value) = applySettings(settingsValue.copy(showTodayButton = value))

    var showClearButton: Boolean
        get() = settingsValue.showClearButton
        set(value) = applySettings(settingsValue.copy(showClearButton = value))

    /** Read-only: the user can look at other months but cannot change the selection. */
    var isReadOnly: Boolean
        get() = readOnlyValue
        set(value) {
            readOnlyValue = value
            refresh()
        }

    /** Colours, sizes and font. */
    var pickerTheme: NepaliPickerTheme
        get() = themeValue
        set(value) {
            themeValue = value
            applyTheme()
            refresh()
        }

    /** The year of the month shown. */
    val displayedYear: Int get() = nav.ym.year

    /** The month shown, 1 = Baisakh … 12 = Chaitra. */
    val displayedMonth: Int get() = nav.ym.month

    /** Shows the days of a month. */
    fun showMonth(year: Int, month: Int) {
        NepaliDate.of(year, month, 1) // validates
        showNav(PickerLogic.initialNav(YearMonth(year, month)))
    }

    fun setOnDateChangeListener(listener: OnDateChangeListener?) {
        dateListener = listener
    }

    fun setOnRangeChangeListener(listener: OnRangeChangeListener?) {
        rangeListener = listener
    }

    fun setOnMonthChangeListener(listener: OnMonthChangeListener?) {
        monthListener = listener
    }

    override fun setEnabled(enabled: Boolean) {
        super.setEnabled(enabled)
        refresh()
    }

    // ================================================================== actions (also used by the dialog)

    /** Today button: shows today's month and selects today if it can be chosen. */
    internal fun selectTodayFromUser() {
        if (!isEnabled || readOnlyValue) return
        val today = NepaliDate.today()
        showNav(PickerLogic.showDate(PickerLogic.clamp(today, settingsValue.minDate, settingsValue.maxDate)))
        if (PickerLogic.isSelectable(today, settingsValue)) tapDate(today)
    }

    /** Clear button. */
    internal fun clearFromUser() {
        if (!isEnabled || readOnlyValue) return
        if (modeValue == SelectionMode.RANGE) {
            startValue = null
            endValue = null
            refresh()
            rangeListener?.onRangeChange(null, null)
        } else {
            selected = null
            refresh()
            dateListener?.onDateChange(null)
        }
    }

    private fun tapDate(d: NepaliDate) {
        if (!isEnabled || readOnlyValue || !PickerLogic.isSelectable(d, settingsValue)) return
        focusDate = d
        if (modeValue == SelectionMode.RANGE) {
            val r = PickerLogic.tapRange(startValue, endValue, d)
            startValue = r.first
            endValue = r.second
        } else {
            selected = d
        }
        if (!nav.ym.contains(d) || nav.mode != ViewMode.DAYS) showNav(PickerLogic.showDate(d)) else refresh()
        if (modeValue == SelectionMode.RANGE) rangeListener?.onRangeChange(startValue, endValue) else dateListener?.onDateChange(selected)
    }

    private fun showNav(newNav: NavState) {
        val old = nav
        nav = newNav
        refresh()
        if (old.ym != newNav.ym) monthListener?.onMonthChange(newNav.ym.year, newNav.ym.month)
    }

    private fun applySettings(s: NepaliDatePickerSettings) {
        val languageChanged = s.language != settingsValue.language
        settingsValue = s
        if (languageChanged) strings = PickerResources.strings(context, s.language)
        val clamped = PickerLogic.clampMonth(nav.ym, s)
        if (clamped != nav.ym) showNav(PickerLogic.initialNav(clamped)) else refresh()
    }

    private fun onGridCellClick(index: Int) {
        if (!isEnabled) return
        when (nav.mode) {
            ViewMode.DAYS -> {
                val cell = grid.dayCells.getOrNull(index) ?: return
                val d = cell.date ?: return
                if (cell.visible && cell.enabled) tapDate(d)
            }
            ViewMode.MONTHS -> {
                val cell = grid.choiceCells.getOrNull(index) ?: return
                if (cell.enabled) showNav(PickerLogic.chooseMonth(nav, cell.value, settingsValue))
            }
            ViewMode.YEARS -> {
                val cell = grid.choiceCells.getOrNull(index) ?: return
                if (cell.enabled) showNav(PickerLogic.chooseYear(nav, cell.value, settingsValue))
            }
        }
    }

    /** Keyboard / D-pad (PICKER-SPEC §5). Returns false at a limit so that focus can leave the grid. */
    private fun onGridKey(keyCode: Int, event: KeyEvent): Boolean {
        if (nav.mode != ViewMode.DAYS) return onChoiceKey(keyCode)
        val focus = focusDate ?: return false
        val move = when (keyCode) {
            KeyEvent.KEYCODE_DPAD_LEFT -> Move.PREV_DAY
            KeyEvent.KEYCODE_DPAD_RIGHT -> Move.NEXT_DAY
            KeyEvent.KEYCODE_DPAD_UP -> Move.PREV_WEEK
            KeyEvent.KEYCODE_DPAD_DOWN -> Move.NEXT_WEEK
            KeyEvent.KEYCODE_PAGE_UP -> if (event.isShiftPressed) Move.PREV_YEAR else Move.PREV_MONTH
            KeyEvent.KEYCODE_PAGE_DOWN -> if (event.isShiftPressed) Move.NEXT_YEAR else Move.NEXT_MONTH
            KeyEvent.KEYCODE_MOVE_HOME -> Move.WEEK_START
            KeyEvent.KEYCODE_MOVE_END -> Move.WEEK_END
            KeyEvent.KEYCODE_ENTER, KeyEvent.KEYCODE_NUMPAD_ENTER, KeyEvent.KEYCODE_DPAD_CENTER, KeyEvent.KEYCODE_SPACE -> {
                tapDate(focus)
                return true
            }
            else -> return false
        }
        val next = PickerLogic.move(focus, move, settingsValue)
        if (next == focus) return false
        focusDate = next
        if (!nav.ym.contains(next)) showNav(PickerLogic.showDate(next)) else refresh()
        grid.announceFocus()
        return true
    }

    private fun onChoiceKey(keyCode: Int): Boolean {
        val current = grid.focusIndex
        val delta = when (keyCode) {
            KeyEvent.KEYCODE_DPAD_LEFT -> -1
            KeyEvent.KEYCODE_DPAD_RIGHT -> 1
            KeyEvent.KEYCODE_DPAD_UP -> -3
            KeyEvent.KEYCODE_DPAD_DOWN -> 3
            KeyEvent.KEYCODE_ENTER, KeyEvent.KEYCODE_NUMPAD_ENTER, KeyEvent.KEYCODE_DPAD_CENTER, KeyEvent.KEYCODE_SPACE -> {
                if (current < 0) return false
                onGridCellClick(current)
                return true
            }
            else -> return false
        }
        val next = current + delta
        if (current < 0 || next !in 0 until PickerLogic.CHOICE_CELLS || !grid.isVisibleCell(next)) return false
        grid.focusIndex = next
        grid.invalidate()
        grid.announceFocus()
        return true
    }

    // ================================================================== building and refreshing

    private fun dp(v: Float): Int = (v * resources.displayMetrics.density).roundToInt()

    private fun buildChildren() {
        val navSize = dp(48f)
        headerRow.orientation = LinearLayout.HORIZONTAL
        headerRow.gravity = Gravity.CENTER_VERTICAL

        prevButton.setImageResource(R.drawable.np_ic_chevron_left)
        nextButton.setImageResource(R.drawable.np_ic_chevron_right)
        for (b in arrayOf(prevButton, nextButton)) {
            b.background = ThemeColors.selectableBackground(context, true)
            b.scaleType = ImageView.ScaleType.CENTER
        }
        prevButton.setOnClickListener { showNav(PickerLogic.prev(nav, settingsValue)) }
        nextButton.setOnClickListener { showNav(PickerLogic.next(nav, settingsValue)) }

        titleBox.orientation = LinearLayout.VERTICAL
        titleBox.gravity = Gravity.CENTER
        titleBox.minimumHeight = navSize
        titleBox.isClickable = true
        titleBox.isFocusable = true
        titleBox.background = ThemeColors.selectableBackground(context, false)
        titleBox.setOnClickListener { if (isEnabled) showNav(PickerLogic.titleTap(nav)) }
        titleView.gravity = Gravity.CENTER
        subtitleView.gravity = Gravity.CENTER
        titleBox.addView(titleView, LinearLayout.LayoutParams(ViewGroup.LayoutParams.WRAP_CONTENT, ViewGroup.LayoutParams.WRAP_CONTENT))
        titleBox.addView(subtitleView, LinearLayout.LayoutParams(ViewGroup.LayoutParams.WRAP_CONTENT, ViewGroup.LayoutParams.WRAP_CONTENT))
        ViewCompat.setAccessibilityHeading(titleBox, true)

        headerRow.addView(prevButton, LinearLayout.LayoutParams(navSize, navSize))
        headerRow.addView(titleBox, LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WRAP_CONTENT, 1f))
        headerRow.addView(nextButton, LinearLayout.LayoutParams(navSize, navSize))
        addView(headerRow, LinearLayout.LayoutParams(ViewGroup.LayoutParams.MATCH_PARENT, ViewGroup.LayoutParams.WRAP_CONTENT))

        grid.onCellClick = { onGridCellClick(it) }
        grid.onKey = { keyCode, event -> onGridKey(keyCode, event) }
        val gridParams = LinearLayout.LayoutParams(ViewGroup.LayoutParams.MATCH_PARENT, ViewGroup.LayoutParams.WRAP_CONTENT)
        gridParams.topMargin = dp(4f)
        addView(grid, gridParams)

        footerRow.orientation = LinearLayout.HORIZONTAL
        footerRow.gravity = Gravity.END or Gravity.CENTER_VERTICAL
        for (b in arrayOf(clearButton, todayButton)) {
            styleTextButton(b)
            footerRow.addView(b, LinearLayout.LayoutParams(ViewGroup.LayoutParams.WRAP_CONTENT, ViewGroup.LayoutParams.WRAP_CONTENT))
        }
        clearButton.setOnClickListener { clearFromUser() }
        todayButton.setOnClickListener { selectTodayFromUser() }
        addView(footerRow, LinearLayout.LayoutParams(ViewGroup.LayoutParams.MATCH_PARENT, ViewGroup.LayoutParams.WRAP_CONTENT))

        val pad = dp(8f)
        setPadding(pad, pad, pad, pad)
    }

    /** A flat text button (used by the footer and the dialog). */
    internal fun styleTextButton(b: Button) {
        b.background = ThemeColors.selectableBackground(context, false)
        b.stateListAnimator = null
        b.isAllCaps = false
        b.minHeight = dp(48f)
        b.minimumHeight = dp(48f)
        b.minWidth = dp(64f)
        b.minimumWidth = dp(64f)
        b.setPadding(dp(12f), 0, dp(12f), 0)
        styleButtonText(b)
    }

    internal fun styleButtonText(b: Button) {
        val t = themeValue
        b.setTextColor(enabledColors(t.primaryColor, t.disabledColor))
        b.setTextSize(TypedValue.COMPLEX_UNIT_PX, t.fontSize)
        b.typeface = Typeface.create(t.typeface ?: Typeface.DEFAULT, Typeface.BOLD)
    }

    internal fun pickerStrings(): PickerStrings = strings

    private fun enabledColors(enabled: Int, disabled: Int): ColorStateList = ColorStateList(
        arrayOf(intArrayOf(-android.R.attr.state_enabled), intArrayOf()),
        intArrayOf(disabled, enabled),
    )

    private fun applyTheme() {
        if (!ready) return
        val t = themeValue
        if (embedded) {
            background = null
            elevation = 0f
        } else {
            val bg = GradientDrawable()
            bg.setColor(t.backgroundColor)
            bg.setCornerRadius(t.borderRadius)
            if (Color.alpha(t.borderColor) != 0) bg.setStroke(max(1, dp(1f)), t.borderColor)
            background = bg
            elevation = t.elevation
        }
        val header = GradientDrawable()
        header.setColor(t.surfaceColor)
        header.setCornerRadius(t.borderRadius)
        headerRow.background = header

        val regular = t.typeface ?: Typeface.DEFAULT
        titleView.setTextColor(enabledColors(t.textColor, t.disabledColor))
        titleView.setTextSize(TypedValue.COMPLEX_UNIT_PX, t.fontSize * 1.15f)
        titleView.typeface = Typeface.create(regular, Typeface.BOLD)
        subtitleView.setTextColor(t.mutedTextColor)
        subtitleView.setTextSize(TypedValue.COMPLEX_UNIT_PX, t.fontSize * 0.8f)
        subtitleView.typeface = regular
        val tint = enabledColors(t.textColor, t.disabledColor)
        prevButton.imageTintList = tint
        nextButton.imageTintList = tint
        styleButtonText(clearButton)
        styleButtonText(todayButton)
        grid.pickerTheme = t
    }

    private fun refresh() {
        if (!ready) return
        val s = settingsValue
        val today = NepaliDate.today()
        val enabled = isEnabled
        val title = PickerLogic.title(nav, s)
        titleView.text = title
        val showSubtitle = s.showAdDates && nav.mode == ViewMode.DAYS
        subtitleView.visibility = if (showSubtitle) View.VISIBLE else View.GONE
        subtitleView.text = if (showSubtitle) PickerLogic.adSubtitle(nav.ym, s) else ""
        titleBox.isEnabled = enabled
        titleView.isEnabled = enabled
        ViewCompat.replaceAccessibilityAction(
            titleBox,
            AccessibilityActionCompat.ACTION_CLICK,
            when (nav.mode) {
                ViewMode.DAYS -> strings.chooseMonth
                ViewMode.MONTHS -> strings.chooseYear
                ViewMode.YEARS -> strings.chooseDate
            },
            null,
        )

        prevButton.isEnabled = enabled && PickerLogic.canPrev(nav, s)
        nextButton.isEnabled = enabled && PickerLogic.canNext(nav, s)
        prevButton.contentDescription = when (nav.mode) {
            ViewMode.DAYS -> strings.previousMonth
            ViewMode.MONTHS -> strings.previousYear
            ViewMode.YEARS -> strings.previousYears
        }
        nextButton.contentDescription = when (nav.mode) {
            ViewMode.DAYS -> strings.nextMonth
            ViewMode.MONTHS -> strings.nextYear
            ViewMode.YEARS -> strings.nextYears
        }

        val chosen = if (modeValue == SelectionMode.RANGE) startValue else selected
        grid.mode = nav.mode
        grid.gridLabel = title
        grid.isEnabled = enabled
        when (nav.mode) {
            ViewMode.DAYS -> {
                grid.weekdays = PickerLogic.weekdayHeaders(s)
                grid.dayCells = PickerLogic.dayCells(nav.ym, s, modeValue, selected, startValue, endValue, today, strings)
                syncDayFocus(today)
            }
            ViewMode.MONTHS -> {
                grid.choiceCells = PickerLogic.monthChoices(nav.ym.year, s, chosen, today)
                syncChoiceFocus()
            }
            ViewMode.YEARS -> {
                grid.choiceCells = PickerLogic.yearChoices(nav.yearPage, s, chosen, today)
                syncChoiceFocus()
            }
        }
        grid.modelChanged()

        footerRow.visibility = if (footerEnabled && (s.showTodayButton || s.showClearButton)) View.VISIBLE else View.GONE
        todayButton.visibility = if (s.showTodayButton) View.VISIBLE else View.GONE
        clearButton.visibility = if (s.showClearButton) View.VISIBLE else View.GONE
        todayButton.text = strings.today
        clearButton.text = strings.clear
        todayButton.isEnabled = enabled && !readOnlyValue
        clearButton.isEnabled = enabled && !readOnlyValue
    }

    private fun syncDayFocus(today: NepaliDate) {
        val ym = nav.ym
        val current = focusDate
        if (current == null || !ym.contains(current)) {
            val chosen = if (modeValue == SelectionMode.RANGE) startValue else selected
            val preferred = listOfNotNull(chosen, today).firstOrNull { ym.contains(it) } ?: NepaliDate.of(ym.year, ym.month, 1)
            focusDate = PickerLogic.clamp(preferred, settingsValue.minDate, settingsValue.maxDate)
        }
        val target = focusDate
        grid.focusIndex = grid.dayCells.indexOfFirst { it.visible && it.date == target }
    }

    private fun syncChoiceFocus() {
        val cells = grid.choiceCells
        val current = grid.focusIndex
        if (current in cells.indices && cells[current].visible) return
        var index = cells.indexOfFirst { it.visible && it.isSelected }
        if (index < 0) index = cells.indexOfFirst { it.visible && it.isCurrent }
        if (index < 0) index = cells.indexOfFirst { it.visible && it.enabled }
        grid.focusIndex = index
    }

    // ================================================================== saved state

    override fun onSaveInstanceState(): Parcelable {
        val b = Bundle()
        b.putParcelable(KEY_SUPER, super.onSaveInstanceState())
        b.putString(KEY_VALUE, selected?.toString())
        b.putString(KEY_START, startValue?.toString())
        b.putString(KEY_END, endValue?.toString())
        b.putInt(KEY_YEAR, nav.ym.year)
        b.putInt(KEY_MONTH, nav.ym.month)
        return b
    }

    override fun onRestoreInstanceState(state: Parcelable?) {
        if (state !is Bundle) {
            super.onRestoreInstanceState(state)
            return
        }
        super.onRestoreInstanceState(BundleCompat.getParcelable(state, KEY_SUPER, Parcelable::class.java))
        selected = parseOrNull(state.getString(KEY_VALUE))
        startValue = parseOrNull(state.getString(KEY_START))
        endValue = parseOrNull(state.getString(KEY_END))
        val y = state.getInt(KEY_YEAR, 0)
        val m = state.getInt(KEY_MONTH, 0)
        if (NepaliDate.isValid(y, m, 1)) nav = PickerLogic.initialNav(YearMonth(y, m))
        refresh()
    }

    private fun parseOrNull(text: String?): NepaliDate? = try {
        if (text == null) null else NepaliDate.parse(text)
    } catch (e: IllegalArgumentException) {
        null
    }

    private companion object {
        const val KEY_SUPER = "np_super"
        const val KEY_VALUE = "np_value"
        const val KEY_START = "np_start"
        const val KEY_END = "np_end"
        const val KEY_YEAR = "np_year"
        const val KEY_MONTH = "np_month"
    }
}
