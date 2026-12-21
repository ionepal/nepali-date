// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).
// Android helpers shared by the Views and Compose pickers: localized words, theme colours, XML attributes.
package com.ionepal.nepalidatepicker

import android.annotation.SuppressLint
import android.content.Context
import android.content.res.Configuration
import android.content.res.Resources
import android.content.res.TypedArray
import android.graphics.drawable.Drawable
import android.util.AttributeSet
import com.ionepal.nepalidate.NepaliDate
import java.util.Locale

internal object PickerResources {
    private val cache = HashMap<String, PickerStrings>()

    /**
     * The picker's words in [language], read from the string resources of that language (so an app can override
     * them). If that language's resources are not installed (app bundle language splits), the built-in copy is used.
     */
    fun strings(context: Context, language: String): PickerStrings {
        synchronized(cache) {
            cache[language]?.let { return it }
        }
        val result = try {
            val conf = Configuration(context.resources.configuration)
            conf.setLocale(Locale(language))
            val res = context.createConfigurationContext(conf).resources
            if (res.getString(R.string.np_lang_code) != language) {
                PickerStrings.builtIn(language)
            } else {
                PickerStrings(
                    language = language,
                    today = res.getString(R.string.np_today),
                    todayMarker = res.getString(R.string.np_today_marker),
                    clear = res.getString(R.string.np_clear),
                    cancel = res.getString(R.string.np_cancel),
                    ok = res.getString(R.string.np_ok),
                    previousMonth = res.getString(R.string.np_previous_month),
                    nextMonth = res.getString(R.string.np_next_month),
                    previousYear = res.getString(R.string.np_previous_year),
                    nextYear = res.getString(R.string.np_next_year),
                    previousYears = res.getString(R.string.np_previous_years),
                    nextYears = res.getString(R.string.np_next_years),
                    chooseMonth = res.getString(R.string.np_choose_month),
                    chooseYear = res.getString(R.string.np_choose_year),
                    chooseDate = res.getString(R.string.np_choose_date),
                    openCalendar = res.getString(R.string.np_open_calendar),
                    rangeStart = res.getString(R.string.np_range_start),
                    rangeEnd = res.getString(R.string.np_range_end),
                    placeholder = res.getString(R.string.np_placeholder),
                    invalidDate = res.getString(R.string.np_invalid_date),
                    dateNotAllowed = res.getString(R.string.np_date_not_allowed),
                )
            }
        } catch (e: RuntimeException) {
            PickerStrings.builtIn(language)
        }
        synchronized(cache) { cache[language] = result }
        return result
    }
}

/** Colours of the app theme, used where the picker style sets none. */
internal object ThemeColors {
    private val FALLBACK_PRIMARY = 0xFF1A5FB4.toInt()
    private val FALLBACK_BACKGROUND = 0xFFFFFFFF.toInt()
    private val FALLBACK_TEXT = 0xFF1F1F1F.toInt()
    private val FALLBACK_MUTED = 0xFF757575.toInt()
    private val FALLBACK_WEEKEND = 0xFFC62828.toInt()

    fun primary(c: Context): Int =
        resolve(c, arrayOf("colorPrimary"), intArrayOf(android.R.attr.colorPrimary, android.R.attr.colorAccent), FALLBACK_PRIMARY)

    fun onPrimary(c: Context): Int = resolve(c, arrayOf("colorOnPrimary"), intArrayOf(), 0xFFFFFFFF.toInt())

    fun background(c: Context): Int =
        resolve(c, arrayOf("colorSurface"), intArrayOf(android.R.attr.colorBackground), FALLBACK_BACKGROUND)

    fun text(c: Context): Int =
        resolve(c, arrayOf("colorOnSurface"), intArrayOf(android.R.attr.textColorPrimary), FALLBACK_TEXT)

    fun muted(c: Context): Int =
        resolve(c, arrayOf("colorOnSurfaceVariant"), intArrayOf(android.R.attr.textColorSecondary), FALLBACK_MUTED)

    // android.R.attr.colorError is API 26; on older versions the theme has no value for it and the fallback is used.
    @SuppressLint("InlinedApi")
    fun weekend(c: Context): Int =
        resolve(c, arrayOf("colorError"), intArrayOf(android.R.attr.colorError), FALLBACK_WEEKEND)

    /** Material 3 colorPrimaryContainer, else the primary colour at 20 % opacity. */
    fun range(c: Context, primary: Int): Int =
        resolveOrNull(c, arrayOf("colorPrimaryContainer"), intArrayOf()) ?: withAlpha(primary, 0x33)

    fun border(c: Context, muted: Int): Int =
        resolveOrNull(c, arrayOf("colorOutlineVariant", "colorOutline"), intArrayOf()) ?: withAlpha(muted, 0x40)

    fun withAlpha(color: Int, alpha: Int): Int = (color and 0x00FFFFFF) or (alpha shl 24)

    private fun resolve(c: Context, appAttrs: Array<String>, platformAttrs: IntArray, fallback: Int): Int =
        resolveOrNull(c, appAttrs, platformAttrs) ?: fallback

    /**
     * Material Components / AppCompat attributes live in the app's resource package (the same package as this
     * library's own attributes after resource merging), so they are looked up by name there; this keeps the
     * library free of a Material or AppCompat dependency.
     */
    @SuppressLint("DiscouragedApi")
    private fun resolveOrNull(c: Context, appAttrs: Array<String>, platformAttrs: IntArray): Int? {
        val res = c.resources
        val pkg = try {
            res.getResourcePackageName(R.attr.nepaliDatePickerStyle)
        } catch (e: Resources.NotFoundException) {
            c.packageName
        }
        for (name in appAttrs) {
            val id = res.getIdentifier(name, "attr", pkg)
            if (id != 0) themeColor(c, id)?.let { return it }
        }
        for (attr in platformAttrs) themeColor(c, attr)?.let { return it }
        return null
    }

    private fun themeColor(c: Context, attr: Int): Int? {
        val a = c.obtainStyledAttributes(intArrayOf(attr))
        return try {
            if (a.hasValue(0)) a.getColor(0, 0) else null
        } catch (e: RuntimeException) {
            null
        } finally {
            a.recycle()
        }
    }

    fun selectableBackground(c: Context, borderless: Boolean): Drawable? {
        val attr = if (borderless) android.R.attr.selectableItemBackgroundBorderless else android.R.attr.selectableItemBackground
        val a = c.obtainStyledAttributes(intArrayOf(attr))
        return try {
            a.getDrawable(0)
        } finally {
            a.recycle()
        }
    }
}

/** The non-theme XML attributes of a picker view. */
internal class ViewAttrs(
    val settings: NepaliDatePickerSettings,
    val mode: SelectionMode,
    val selectedDate: NepaliDate?,
    val rangeStart: NepaliDate?,
    val rangeEnd: NepaliDate?,
    val readOnly: Boolean,
    val allowTyping: Boolean,
) {
    companion object {
        fun read(context: Context, attrs: AttributeSet?, defStyleAttr: Int, defStyleRes: Int): ViewAttrs {
            val a = context.obtainStyledAttributes(attrs, R.styleable.NepaliDatePicker, defStyleAttr, defStyleRes)
            try {
                return read(a)
            } finally {
                a.recycle()
            }
        }

        private fun read(a: TypedArray): ViewAttrs {
            val base = NepaliDatePickerSettings()
            val language = when (a.getInt(R.styleable.NepaliDatePicker_npLanguage, -1)) {
                0 -> "en"
                1 -> "ne"
                2 -> "hi"
                else -> base.language
            }
            val digitsIdx = R.styleable.NepaliDatePicker_npDevanagariDigits
            val weekendIdx = R.styleable.NepaliDatePicker_npWeekendDays
            val weekend = if (a.hasValue(weekendIdx)) {
                val flags = a.getInt(weekendIdx, 0)
                (0..6).filter { (flags and (1 shl it)) != 0 }.toSet()
            } else {
                base.weekendDays
            }
            val settings = NepaliDatePickerSettings(
                language = language,
                devanagariDigits = if (a.hasValue(digitsIdx)) a.getBoolean(digitsIdx, false) else null,
                firstDayOfWeek = a.getInt(R.styleable.NepaliDatePicker_npFirstDayOfWeek, base.firstDayOfWeek),
                weekendDays = weekend,
                minDate = date(a, R.styleable.NepaliDatePicker_npMinDate) ?: base.minDate,
                maxDate = date(a, R.styleable.NepaliDatePicker_npMaxDate) ?: base.maxDate,
                showAdDates = a.getBoolean(R.styleable.NepaliDatePicker_npShowAdDates, base.showAdDates),
                showOtherMonths = a.getBoolean(R.styleable.NepaliDatePicker_npShowOtherMonths, base.showOtherMonths),
                showTodayButton = a.getBoolean(R.styleable.NepaliDatePicker_npShowTodayButton, base.showTodayButton),
                showClearButton = a.getBoolean(R.styleable.NepaliDatePicker_npShowClearButton, base.showClearButton),
                displayFormat = a.getString(R.styleable.NepaliDatePicker_npDisplayFormat) ?: base.displayFormat,
                placeholder = a.getString(R.styleable.NepaliDatePicker_npPlaceholder),
            )
            val mode = if (a.getInt(R.styleable.NepaliDatePicker_npMode, 0) == 1) SelectionMode.RANGE else SelectionMode.SINGLE
            val range = PickerLogic.normalizeRange(
                date(a, R.styleable.NepaliDatePicker_npRangeStart),
                date(a, R.styleable.NepaliDatePicker_npRangeEnd),
            )
            return ViewAttrs(
                settings = settings,
                mode = mode,
                selectedDate = date(a, R.styleable.NepaliDatePicker_npSelectedDate),
                rangeStart = range.first,
                rangeEnd = range.second,
                readOnly = a.getBoolean(R.styleable.NepaliDatePicker_npReadOnly, false),
                allowTyping = a.getBoolean(R.styleable.NepaliDatePicker_npAllowTyping, true),
            )
        }

        /** A yyyy-MM-dd attribute; a bad value throws, so that a typo in a layout is found at once. */
        private fun date(a: TypedArray, index: Int): NepaliDate? {
            val text = a.getString(index) ?: return null
            return if (text.isBlank()) null else NepaliDate.parse(text)
        }
    }
}
