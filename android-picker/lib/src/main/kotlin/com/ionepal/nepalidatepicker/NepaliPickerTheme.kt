// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).
package com.ionepal.nepalidatepicker

import android.content.Context
import android.content.res.TypedArray
import android.graphics.Typeface
import android.util.AttributeSet
import android.util.TypedValue
import androidx.annotation.ColorInt
import androidx.annotation.StyleRes
import androidx.core.content.res.ResourcesCompat

/**
 * Every visual property of the classic-View pickers (PICKER-SPEC §4). Immutable; change it with [toBuilder].
 * Sizes are in pixels. Usually it comes from XML (the `NepaliDatePicker` style and `np…` attributes); colours
 * that the style leaves out come from the app theme (Material 3 `colorPrimary`, `colorSurface`, … or AppCompat /
 * platform attributes).
 *
 * ```kotlin
 * calendarView.pickerTheme = calendarView.pickerTheme.toBuilder()
 *     .setPrimaryColor(Color.parseColor("#B71C1C"))
 *     .setCellSize(44f * resources.displayMetrics.density)
 *     .build()
 * calendarView.pickerTheme = NepaliPickerTheme.dark(context)
 * ```
 */
class NepaliPickerTheme internal constructor(
    /** Selection, today ring, buttons. */
    @get:ColorInt val primaryColor: Int,
    /** Text on the primary colour (the selected day). */
    @get:ColorInt val onPrimaryColor: Int,
    @get:ColorInt val backgroundColor: Int,
    /** Header background. */
    @get:ColorInt val surfaceColor: Int,
    @get:ColorInt val textColor: Int,
    /** Days of other months, AD numbers, weekday headings. */
    @get:ColorInt val mutedTextColor: Int,
    @get:ColorInt val weekendColor: Int,
    @get:ColorInt val disabledColor: Int,
    /** Days inside a range. */
    @get:ColorInt val rangeColor: Int,
    @get:ColorInt val todayBorderColor: Int,
    /** Outline of the picker; fully transparent = no outline. */
    @get:ColorInt val borderColor: Int,
    /** Corner radius in px. */
    val borderRadius: Float,
    /** Height of a day cell (and minimum width) in px; the default 48dp is the Android minimum touch target. */
    val cellSize: Float,
    /** Typeface of all text; null = the system default (which has Devanagari on every Android device). */
    val typeface: Typeface?,
    /** Day number text size in px; other text is scaled from it. */
    val fontSize: Float,
    /** Shadow elevation in px. */
    val elevation: Float,
) {
    fun toBuilder(): Builder = Builder(this)

    /** Builds a theme; start from an existing one with [NepaliPickerTheme.toBuilder]. */
    class Builder internal constructor(t: NepaliPickerTheme) {
        private var primaryColor = t.primaryColor
        private var onPrimaryColor = t.onPrimaryColor
        private var backgroundColor = t.backgroundColor
        private var surfaceColor = t.surfaceColor
        private var textColor = t.textColor
        private var mutedTextColor = t.mutedTextColor
        private var weekendColor = t.weekendColor
        private var disabledColor = t.disabledColor
        private var rangeColor = t.rangeColor
        private var todayBorderColor = t.todayBorderColor
        private var borderColor = t.borderColor
        private var borderRadius = t.borderRadius
        private var cellSize = t.cellSize
        private var typeface = t.typeface
        private var fontSize = t.fontSize
        private var elevation = t.elevation

        fun setPrimaryColor(@ColorInt color: Int): Builder = apply { primaryColor = color }
        fun setOnPrimaryColor(@ColorInt color: Int): Builder = apply { onPrimaryColor = color }
        fun setBackgroundColor(@ColorInt color: Int): Builder = apply { backgroundColor = color }
        fun setSurfaceColor(@ColorInt color: Int): Builder = apply { surfaceColor = color }
        fun setTextColor(@ColorInt color: Int): Builder = apply { textColor = color }
        fun setMutedTextColor(@ColorInt color: Int): Builder = apply { mutedTextColor = color }
        fun setWeekendColor(@ColorInt color: Int): Builder = apply { weekendColor = color }
        fun setDisabledColor(@ColorInt color: Int): Builder = apply { disabledColor = color }
        fun setRangeColor(@ColorInt color: Int): Builder = apply { rangeColor = color }
        fun setTodayBorderColor(@ColorInt color: Int): Builder = apply { todayBorderColor = color }
        fun setBorderColor(@ColorInt color: Int): Builder = apply { borderColor = color }
        fun setBorderRadius(px: Float): Builder = apply { borderRadius = px }
        fun setCellSize(px: Float): Builder = apply { cellSize = px }
        fun setTypeface(typeface: Typeface?): Builder = apply { this.typeface = typeface }
        fun setFontSize(px: Float): Builder = apply { fontSize = px }
        fun setElevation(px: Float): Builder = apply { elevation = px }

        fun build(): NepaliPickerTheme {
            require(cellSize > 0f) { "cellSize must be positive" }
            require(fontSize > 0f) { "fontSize must be positive" }
            return NepaliPickerTheme(
                primaryColor, onPrimaryColor, backgroundColor, surfaceColor, textColor, mutedTextColor, weekendColor,
                disabledColor, rangeColor, todayBorderColor, borderColor, borderRadius, cellSize, typeface, fontSize,
                elevation,
            )
        }
    }

    companion object {
        /** The theme of the context: its `nepaliDatePickerStyle`, else the `NepaliDatePicker` style, else app colours. */
        @JvmStatic
        fun fromContext(context: Context): NepaliPickerTheme =
            resolve(context, null, R.attr.nepaliDatePickerStyle, R.style.NepaliDatePicker)

        /** The theme of a style resource (a child of `NepaliDatePicker`), e.g. `R.style.NepaliDatePicker_Dark`. */
        @JvmStatic
        fun fromStyle(context: Context, @StyleRes styleRes: Int): NepaliPickerTheme = resolve(context, null, 0, styleRes)

        /** The built-in dark theme preset. */
        @JvmStatic
        fun dark(context: Context): NepaliPickerTheme = fromStyle(context, R.style.NepaliDatePicker_Dark)

        /** The built-in light theme preset (fixed colours, independent of the app theme). */
        @JvmStatic
        fun light(context: Context): NepaliPickerTheme = fromStyle(context, R.style.NepaliDatePicker_Light)

        internal fun resolve(context: Context, attrs: AttributeSet?, defStyleAttr: Int, defStyleRes: Int): NepaliPickerTheme {
            val a = context.obtainStyledAttributes(attrs, R.styleable.NepaliDatePicker, defStyleAttr, defStyleRes)
            try {
                return fromTypedArray(context, a)
            } finally {
                a.recycle()
            }
        }

        private fun fromTypedArray(context: Context, a: TypedArray): NepaliPickerTheme {
            val dm = context.resources.displayMetrics
            fun color(index: Int): Int? = if (a.hasValue(index)) a.getColor(index, 0) else null

            val primary = color(R.styleable.NepaliDatePicker_npPrimaryColor) ?: ThemeColors.primary(context)
            val text = color(R.styleable.NepaliDatePicker_npTextColor) ?: ThemeColors.text(context)
            val muted = color(R.styleable.NepaliDatePicker_npMutedTextColor) ?: ThemeColors.muted(context)
            val background = color(R.styleable.NepaliDatePicker_npBackgroundColor) ?: ThemeColors.background(context)

            var typeface: Typeface? = null
            val fontIdx = R.styleable.NepaliDatePicker_npFontFamily
            if (a.hasValue(fontIdx)) {
                val resId = a.getResourceId(fontIdx, 0)
                if (resId != 0) {
                    typeface = try {
                        ResourcesCompat.getFont(context, resId)
                    } catch (e: RuntimeException) {
                        null
                    }
                }
                if (typeface == null) {
                    val family = a.getString(fontIdx)
                    if (!family.isNullOrBlank()) typeface = Typeface.create(family, Typeface.NORMAL)
                }
            }

            return NepaliPickerTheme(
                primaryColor = primary,
                onPrimaryColor = color(R.styleable.NepaliDatePicker_npOnPrimaryColor) ?: ThemeColors.onPrimary(context),
                backgroundColor = background,
                surfaceColor = color(R.styleable.NepaliDatePicker_npSurfaceColor) ?: background,
                textColor = text,
                mutedTextColor = muted,
                weekendColor = color(R.styleable.NepaliDatePicker_npWeekendColor) ?: ThemeColors.weekend(context),
                disabledColor = color(R.styleable.NepaliDatePicker_npDisabledColor) ?: ThemeColors.withAlpha(text, 0x61),
                rangeColor = color(R.styleable.NepaliDatePicker_npRangeColor) ?: ThemeColors.range(context, primary),
                todayBorderColor = color(R.styleable.NepaliDatePicker_npTodayBorderColor) ?: primary,
                borderColor = color(R.styleable.NepaliDatePicker_npBorderColor) ?: ThemeColors.border(context, muted),
                borderRadius = a.getDimension(R.styleable.NepaliDatePicker_npBorderRadius, dp(16f, dm)),
                cellSize = a.getDimension(R.styleable.NepaliDatePicker_npCellSize, dp(48f, dm)).coerceAtLeast(1f),
                typeface = typeface,
                fontSize = a.getDimension(
                    R.styleable.NepaliDatePicker_npFontSize,
                    TypedValue.applyDimension(TypedValue.COMPLEX_UNIT_SP, 14f, dm),
                ).coerceAtLeast(1f),
                elevation = a.getDimension(R.styleable.NepaliDatePicker_npElevation, 0f),
            )
        }

        private fun dp(v: Float, dm: android.util.DisplayMetrics): Float =
            TypedValue.applyDimension(TypedValue.COMPLEX_UNIT_DIP, v, dm)
    }
}
