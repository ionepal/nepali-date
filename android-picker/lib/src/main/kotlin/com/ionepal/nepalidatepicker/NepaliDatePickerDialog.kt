// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).
package com.ionepal.nepalidatepicker

import android.app.Dialog
import android.content.Context
import android.graphics.Color
import android.graphics.drawable.ColorDrawable
import android.graphics.drawable.GradientDrawable
import android.graphics.drawable.InsetDrawable
import android.os.Build
import android.util.TypedValue
import android.view.KeyEvent
import android.view.View
import android.view.ViewGroup
import android.view.Window
import android.widget.Button
import android.widget.LinearLayout
import android.widget.TextView
import androidx.annotation.StyleRes
import com.ionepal.nepalidate.NepaliDate
import kotlin.math.max
import kotlin.math.roundToInt

/**
 * A date picker dialog for classic Views, built with [Builder] (no DialogFragment, so it works from any Activity
 * or Fragment). It shows a [NepaliCalendarView] with Today / Clear (when enabled) and Cancel / OK. The change
 * listeners are called when OK is pressed.
 *
 * ```kotlin
 * NepaliDatePickerDialog.Builder(this)
 *     .setLanguage("ne")
 *     .setSelectedDate(NepaliDate.today())
 *     .setOnDateChangeListener { date -> field.text = date?.format("d MMMM yyyy", "ne") }
 *     .show()
 * ```
 * ```java
 * new NepaliDatePickerDialog.Builder(this)
 *     .setMode(SelectionMode.RANGE)
 *     .setOnRangeChangeListener((start, end) -> { … })
 *     .show();
 * ```
 * Like any dialog it is dismissed when its Activity is destroyed; call [dismiss] in `onDestroy` if you keep it.
 */
class NepaliDatePickerDialog private constructor(b: Builder) {
    private lateinit var dialog: Dialog

    /** The calendar inside the dialog (for settings not covered by the builder). */
    val calendarView: NepaliCalendarView

    init {
        val context = b.context
        calendarView = NepaliCalendarView(context, null, 0, b.styleRes)
        val cal = calendarView
        b.theme?.let { cal.pickerTheme = it }
        cal.settings = b.settings
        cal.mode = b.mode
        cal.setRange(b.rangeStart, b.rangeEnd)
        cal.selectedDate = b.selectedDate
        val shown = if (b.mode == SelectionMode.RANGE) b.rangeStart else b.selectedDate
        if (shown == null) {
            val ym = PickerLogic.initialMonth(null, NepaliDate.today(), b.settings)
            cal.showMonth(ym.year, ym.month)
        }
        cal.footerEnabled = false
        cal.embedded = true
        cal.setOnMonthChangeListener(b.monthListener)

        val theme = cal.pickerTheme
        val strings = cal.pickerStrings()
        val density = context.resources.displayMetrics.density
        fun dp(v: Float): Int = (v * density).roundToInt()

        val root = LinearLayout(context)
        root.orientation = LinearLayout.VERTICAL
        root.setPadding(dp(8f), dp(8f), dp(8f), dp(4f))
        val bg = GradientDrawable()
        bg.setColor(theme.backgroundColor)
        bg.setCornerRadius(theme.borderRadius)
        if (Color.alpha(theme.borderColor) != 0) bg.setStroke(max(1, dp(1f)), theme.borderColor)
        root.background = bg

        val title = b.title
        if (title != null) {
            val tv = TextView(context)
            tv.text = title
            tv.setTextColor(theme.textColor)
            tv.setTextSize(TypedValue.COMPLEX_UNIT_PX, theme.fontSize * 1.3f)
            tv.setPadding(dp(16f), dp(8f), dp(16f), dp(8f))
            root.addView(tv, LinearLayout.LayoutParams(ViewGroup.LayoutParams.MATCH_PARENT, ViewGroup.LayoutParams.WRAP_CONTENT))
        }
        root.addView(cal, LinearLayout.LayoutParams(ViewGroup.LayoutParams.MATCH_PARENT, ViewGroup.LayoutParams.WRAP_CONTENT))

        val buttons = LinearLayout(context)
        buttons.orientation = LinearLayout.HORIZONTAL
        fun button(text: String, onClick: () -> Unit): Button {
            val btn = Button(context)
            btn.text = text
            cal.styleTextButton(btn)
            btn.setOnClickListener { onClick() }
            return btn
        }
        val wrap = LinearLayout.LayoutParams(ViewGroup.LayoutParams.WRAP_CONTENT, ViewGroup.LayoutParams.WRAP_CONTENT)
        if (b.settings.showTodayButton) buttons.addView(button(strings.today) { cal.selectTodayFromUser() }, LinearLayout.LayoutParams(wrap))
        if (b.settings.showClearButton) buttons.addView(button(strings.clear) { cal.clearFromUser() }, LinearLayout.LayoutParams(wrap))
        buttons.addView(View(context), LinearLayout.LayoutParams(0, 1, 1f))
        val cancel = button(strings.cancel) { dialog.cancel() }
        val ok = button(strings.ok) {
            if (cal.mode == SelectionMode.RANGE) b.rangeListener?.onRangeChange(cal.rangeStart, cal.rangeEnd)
            else b.dateListener?.onDateChange(cal.selectedDate)
            dialog.dismiss()
        }
        buttons.addView(cancel, LinearLayout.LayoutParams(wrap))
        buttons.addView(ok, LinearLayout.LayoutParams(wrap))
        root.addView(buttons, LinearLayout.LayoutParams(ViewGroup.LayoutParams.MATCH_PARENT, ViewGroup.LayoutParams.WRAP_CONTENT))

        // In range mode OK needs a complete range (or none).
        fun updateOk() {
            ok.isEnabled = cal.mode == SelectionMode.SINGLE || cal.rangeStart == null || cal.rangeEnd != null
        }
        cal.setOnRangeChangeListener { _, _ -> updateOk() }
        updateOk()

        dialog = Dialog(context)
        dialog.requestWindowFeature(Window.FEATURE_NO_TITLE)
        dialog.setContentView(root)
        dialog.setCanceledOnTouchOutside(b.cancelable)
        dialog.setCancelable(b.cancelable)
        dialog.window?.let { w ->
            w.setBackgroundDrawable(InsetDrawable(ColorDrawable(Color.TRANSPARENT), dp(16f)))
            // Window.setElevation exists from API 22; on API 21 the dialog keeps the platform shadow.
            if (theme.elevation > 0f && Build.VERSION.SDK_INT >= Build.VERSION_CODES.LOLLIPOP_MR1) w.setElevation(theme.elevation)
        }
        dialog.setOnShowListener { b.openListener?.onOpen() }
        dialog.setOnDismissListener { b.closeListener?.onClose() }
        dialog.setOnKeyListener { _, keyCode, event ->
            if (keyCode == KeyEvent.KEYCODE_ESCAPE && event.action == KeyEvent.ACTION_UP) {
                dialog.cancel()
                true
            } else {
                false
            }
        }
    }

    fun show() {
        dialog.show()
        dialog.window?.setLayout(ViewGroup.LayoutParams.WRAP_CONTENT, ViewGroup.LayoutParams.WRAP_CONTENT)
    }

    fun dismiss() = dialog.dismiss()

    fun cancel() = dialog.cancel()

    val isShowing: Boolean get() = dialog.isShowing

    /** Builds a [NepaliDatePickerDialog]. Every setter returns the builder. */
    class Builder(internal val context: Context) {
        internal var settings = NepaliDatePickerSettings()
        internal var mode = SelectionMode.SINGLE
        internal var selectedDate: NepaliDate? = null
        internal var rangeStart: NepaliDate? = null
        internal var rangeEnd: NepaliDate? = null
        @StyleRes internal var styleRes: Int = R.style.NepaliDatePicker
        internal var theme: NepaliPickerTheme? = null
        internal var title: CharSequence? = null
        internal var cancelable = true
        internal var dateListener: OnDateChangeListener? = null
        internal var rangeListener: OnRangeChangeListener? = null
        internal var monthListener: OnMonthChangeListener? = null
        internal var openListener: OnOpenListener? = null
        internal var closeListener: OnCloseListener? = null

        fun setSettings(settings: NepaliDatePickerSettings): Builder = apply { this.settings = settings }
        fun setMode(mode: SelectionMode): Builder = apply { this.mode = mode }
        fun setSelectedDate(date: NepaliDate?): Builder = apply { selectedDate = date }
        fun setRange(start: NepaliDate?, end: NepaliDate?): Builder = apply {
            val r = PickerLogic.normalizeRange(start, end)
            rangeStart = r.first
            rangeEnd = r.second
        }
        fun setLanguage(language: String): Builder = apply { settings = settings.copy(language = language) }
        fun setDevanagariDigits(devanagari: Boolean?): Builder = apply { settings = settings.copy(devanagariDigits = devanagari) }
        fun setFirstDayOfWeek(day: Int): Builder = apply { settings = settings.copy(firstDayOfWeek = day) }
        fun setWeekendDays(days: Set<Int>): Builder = apply { settings = settings.copy(weekendDays = days.toSet()) }
        fun setMinDate(date: NepaliDate): Builder = apply { settings = settings.copy(minDate = date) }
        fun setMaxDate(date: NepaliDate): Builder = apply { settings = settings.copy(maxDate = date) }
        fun setDateLimits(min: NepaliDate, max: NepaliDate): Builder = apply { settings = settings.copy(minDate = min, maxDate = max) }
        fun setDateFilter(filter: DateFilter?): Builder = apply { settings = settings.copy(isDateDisabled = filter) }
        fun setDayDecorator(decorator: DayDecorator?): Builder = apply { settings = settings.copy(dayDecorator = decorator) }
        fun setShowAdDates(show: Boolean): Builder = apply { settings = settings.copy(showAdDates = show) }
        fun setShowOtherMonths(show: Boolean): Builder = apply { settings = settings.copy(showOtherMonths = show) }
        fun setShowTodayButton(show: Boolean): Builder = apply { settings = settings.copy(showTodayButton = show) }
        fun setShowClearButton(show: Boolean): Builder = apply { settings = settings.copy(showClearButton = show) }
        /** A style (child of `NepaliDatePicker`), e.g. `R.style.NepaliDatePicker_Dark`. */
        fun setStyle(@StyleRes styleRes: Int): Builder = apply { this.styleRes = styleRes }
        /** A theme object; wins over [setStyle]. */
        fun setPickerTheme(theme: NepaliPickerTheme?): Builder = apply { this.theme = theme }
        fun setTitle(title: CharSequence?): Builder = apply { this.title = title }
        fun setCancelable(cancelable: Boolean): Builder = apply { this.cancelable = cancelable }
        /** Called with the chosen date when OK is pressed (single mode). */
        fun setOnDateChangeListener(listener: OnDateChangeListener?): Builder = apply { dateListener = listener }
        /** Called with the chosen range when OK is pressed (range mode). */
        fun setOnRangeChangeListener(listener: OnRangeChangeListener?): Builder = apply { rangeListener = listener }
        fun setOnMonthChangeListener(listener: OnMonthChangeListener?): Builder = apply { monthListener = listener }
        fun setOnOpenListener(listener: OnOpenListener?): Builder = apply { openListener = listener }
        fun setOnCloseListener(listener: OnCloseListener?): Builder = apply { closeListener = listener }

        fun build(): NepaliDatePickerDialog = NepaliDatePickerDialog(this)

        /** Builds and shows the dialog. */
        fun show(): NepaliDatePickerDialog = build().also { it.show() }
    }
}
