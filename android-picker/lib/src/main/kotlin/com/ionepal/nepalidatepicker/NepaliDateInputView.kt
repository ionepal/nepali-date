// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).
package com.ionepal.nepalidatepicker

import android.content.Context
import android.graphics.Rect
import android.os.Bundle
import android.os.Parcelable
import android.text.InputType
import android.util.AttributeSet
import android.view.MotionEvent
import android.view.View
import android.view.inputmethod.EditorInfo
import android.widget.EditText
import androidx.core.content.ContextCompat
import androidx.core.graphics.drawable.DrawableCompat
import androidx.core.os.BundleCompat
import androidx.core.view.ViewCompat
import com.ionepal.nepalidate.NepaliDate

/**
 * A text field for a BS date (or range): it shows the value with `displayFormat`, accepts typed dates
 * (`2082-01-15`, `2082/1/15`, `२०८२-०१-१५`, `15 Baisakh 2082`, …) and opens a [NepaliDatePickerDialog] from the
 * calendar icon (or from anywhere in the field when [allowTyping] is false). A typed date is read when the field
 * loses focus or the keyboard's Done key is pressed; invalid text shows an error.
 *
 * It is a plain `EditText`, so it can be placed inside a Material `TextInputLayout`.
 */
class NepaliDateInputView @JvmOverloads constructor(
    context: Context,
    attrs: AttributeSet? = null,
    defStyleAttr: Int = android.R.attr.editTextStyle,
) : EditText(context, attrs, defStyleAttr) {

    private var ready = false
    private var settingsValue: NepaliDatePickerSettings
    private var themeValue: NepaliPickerTheme
    private var strings: PickerStrings
    private var modeValue: SelectionMode
    private var selected: NepaliDate?
    private var startValue: NepaliDate?
    private var endValue: NepaliDate?
    private var readOnlyValue: Boolean
    private var allowTypingValue: Boolean
    private val userHint: CharSequence?
    private var iconDown = false
    private var dialog: NepaliDatePickerDialog? = null

    private var dateListener: OnDateChangeListener? = null
    private var rangeListener: OnRangeChangeListener? = null
    private var monthListener: OnMonthChangeListener? = null
    private var openListener: OnOpenListener? = null
    private var closeListener: OnCloseListener? = null

    init {
        val initial = ViewAttrs.read(context, attrs, R.attr.nepaliDatePickerStyle, R.style.NepaliDatePicker)
        settingsValue = initial.settings
        modeValue = initial.mode
        selected = initial.selectedDate
        startValue = initial.rangeStart
        endValue = initial.rangeEnd
        readOnlyValue = initial.readOnly
        allowTypingValue = initial.allowTyping
        themeValue = NepaliPickerTheme.resolve(context, attrs, R.attr.nepaliDatePickerStyle, R.style.NepaliDatePicker)
        strings = PickerResources.strings(context, settingsValue.language)
        userHint = hint
        inputType = InputType.TYPE_CLASS_TEXT or InputType.TYPE_TEXT_FLAG_NO_SUGGESTIONS
        maxLines = 1
        imeOptions = EditorInfo.IME_ACTION_DONE
        setOnEditorActionListener { _, actionId, _ ->
            if (actionId == EditorInfo.IME_ACTION_DONE) commitText()
            false
        }
        ViewCompat.addAccessibilityAction(this, strings.openCalendar) { _, _ ->
            openPicker()
            true
        }
        ready = true
        applyTheme()
        applyEditable()
        showValue()
    }

    // ================================================================== public API

    var settings: NepaliDatePickerSettings
        get() = settingsValue
        set(value) = applySettings(value)

    /** The date (single mode). Setting it in code does not call the listener. */
    var selectedDate: NepaliDate?
        get() = selected
        set(value) {
            selected = value
            error = null
            showValue()
        }

    var mode: SelectionMode
        get() = modeValue
        set(value) {
            modeValue = value
            showValue()
        }

    val rangeStart: NepaliDate? get() = startValue
    val rangeEnd: NepaliDate? get() = endValue

    fun setRange(start: NepaliDate?, end: NepaliDate?) {
        val r = PickerLogic.normalizeRange(start, end)
        startValue = r.first
        endValue = r.second
        error = null
        showValue()
    }

    var language: String
        get() = settingsValue.language
        set(value) = applySettings(settingsValue.copy(language = value))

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

    fun setDateLimits(min: NepaliDate, max: NepaliDate) = applySettings(settingsValue.copy(minDate = min, maxDate = max))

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

    /** Library format pattern of the shown value, default `d MMMM yyyy`. */
    var displayFormat: String
        get() = settingsValue.displayFormat
        set(value) = applySettings(settingsValue.copy(displayFormat = value))

    /** Placeholder; null = the language's placeholder (an `android:hint` in XML wins over both). */
    var placeholder: String?
        get() = settingsValue.placeholder
        set(value) = applySettings(settingsValue.copy(placeholder = value))

    /** Read-only: shows the value but cannot be typed into and does not open the dialog. */
    var isReadOnly: Boolean
        get() = readOnlyValue
        set(value) {
            readOnlyValue = value
            applyEditable()
        }

    /** Whether dates can be typed; false = tapping the field opens the dialog. */
    var allowTyping: Boolean
        get() = allowTypingValue
        set(value) {
            allowTypingValue = value
            applyEditable()
        }

    var pickerTheme: NepaliPickerTheme
        get() = themeValue
        set(value) {
            themeValue = value
            applyTheme()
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

    fun setOnOpenListener(listener: OnOpenListener?) {
        openListener = listener
    }

    fun setOnCloseListener(listener: OnCloseListener?) {
        closeListener = listener
    }

    /** Opens the picker dialog (unless disabled or read-only). */
    fun openPicker() {
        if (!isEnabled || readOnlyValue || dialog?.isShowing == true) return
        commitText()
        val builder = NepaliDatePickerDialog.Builder(context)
            .setSettings(settingsValue)
            .setMode(modeValue)
            .setSelectedDate(selected)
            .setRange(startValue, endValue)
            .setPickerTheme(themeValue)
            .setOnDateChangeListener { d -> setFromUser(d, null, null) }
            .setOnRangeChangeListener { s, e -> setFromUser(null, s, e) }
            .setOnMonthChangeListener { y, m -> monthListener?.onMonthChange(y, m) }
            .setOnOpenListener { openListener?.onOpen() }
            .setOnCloseListener {
                dialog = null
                closeListener?.onClose()
            }
        dialog = builder.show()
    }

    // ================================================================== internals

    private fun applySettings(s: NepaliDatePickerSettings) {
        val languageChanged = s.language != settingsValue.language
        settingsValue = s
        if (languageChanged) strings = PickerResources.strings(context, s.language)
        applyHint()
        showValue()
    }

    private fun applyHint() {
        if (userHint == null) hint = settingsValue.placeholder ?: strings.placeholder
    }

    private fun applyTheme() {
        if (!ready) return
        val icon = ContextCompat.getDrawable(context, R.drawable.np_ic_calendar)?.mutate()
        if (icon != null) {
            DrawableCompat.setTint(icon, themeValue.primaryColor)
            icon.setBounds(0, 0, icon.intrinsicWidth, icon.intrinsicHeight)
        }
        setCompoundDrawablesRelativeWithIntrinsicBounds(null, null, icon, null)
        compoundDrawablePadding = (8 * resources.displayMetrics.density).toInt()
        applyHint()
    }

    private fun applyEditable() {
        if (!ready) return
        val typing = allowTypingValue && !readOnlyValue
        isFocusableInTouchMode = typing
        isCursorVisible = typing
        showSoftInputOnFocus = typing
        isLongClickable = typing
        isClickable = true
    }

    private fun format(d: NepaliDate): String = PickerLogic.formatValue(d, settingsValue)

    private fun displayText(): String =
        if (modeValue == SelectionMode.RANGE) PickerLogic.formatRange(startValue, endValue, settingsValue)
        else PickerLogic.formatValue(selected, settingsValue)

    private fun showValue() {
        if (!ready) return
        val t = displayText()
        if (text?.toString() != t) setText(t)
    }

    private fun setFromUser(value: NepaliDate?, start: NepaliDate?, end: NepaliDate?) {
        error = null
        if (modeValue == SelectionMode.RANGE) {
            startValue = start
            endValue = end
            showValue()
            rangeListener?.onRangeChange(start, end)
        } else {
            selected = value
            showValue()
            dateListener?.onDateChange(value)
        }
    }

    /** Reads typed text. Unchanged text does nothing; blank text clears the value. */
    private fun commitText() {
        if (!ready || readOnlyValue) return
        val t = text?.toString().orEmpty()
        if (t == displayText()) return
        if (t.isBlank()) {
            setFromUser(null, null, null)
            return
        }
        if (modeValue == SelectionMode.RANGE) {
            val r = PickerLogic.parseRangeInput(t)
            val second = r?.second
            when {
                r == null -> error = strings.invalidDate
                !PickerLogic.isSelectable(r.first, settingsValue) || (second != null && !PickerLogic.isSelectable(second, settingsValue)) ->
                    error = strings.dateNotAllowed
                else -> setFromUser(null, r.first, second)
            }
        } else {
            val d = PickerLogic.parseInput(t)
            when {
                d == null -> error = strings.invalidDate
                !PickerLogic.isSelectable(d, settingsValue) -> error = strings.dateNotAllowed
                else -> setFromUser(d, null, null)
            }
        }
    }

    private fun isOnIcon(x: Float): Boolean {
        val icon = compoundDrawablesRelative[2] ?: return false
        val w = icon.bounds.width() + compoundDrawablePadding
        return if (layoutDirection == View.LAYOUT_DIRECTION_RTL) x <= paddingLeft + w else x >= width - paddingRight - w
    }

    override fun onTouchEvent(event: MotionEvent): Boolean {
        if (isEnabled && !readOnlyValue) {
            val typing = allowTypingValue
            when (event.actionMasked) {
                MotionEvent.ACTION_DOWN -> {
                    iconDown = isOnIcon(event.x)
                    if (iconDown || !typing) return true
                }
                MotionEvent.ACTION_UP -> {
                    if (iconDown || !typing) {
                        val wasIcon = iconDown
                        iconDown = false
                        if (!typing) performClick() else if (wasIcon && isOnIcon(event.x)) openPicker()
                        return true
                    }
                }
                MotionEvent.ACTION_CANCEL -> iconDown = false
            }
        }
        return super.onTouchEvent(event)
    }

    override fun performClick(): Boolean {
        val handled = super.performClick()
        if (ready && !allowTypingValue && isEnabled && !readOnlyValue) {
            openPicker()
            return true
        }
        return handled
    }

    override fun onFocusChanged(focused: Boolean, direction: Int, previouslyFocusedRect: Rect?) {
        super.onFocusChanged(focused, direction, previouslyFocusedRect)
        if (ready && !focused) commitText()
    }

    override fun onDetachedFromWindow() {
        dialog?.dismiss()
        dialog = null
        super.onDetachedFromWindow()
    }

    override fun onSaveInstanceState(): Parcelable {
        val b = Bundle()
        b.putParcelable(KEY_SUPER, super.onSaveInstanceState())
        b.putString(KEY_VALUE, selected?.toString())
        b.putString(KEY_START, startValue?.toString())
        b.putString(KEY_END, endValue?.toString())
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
    }
}
