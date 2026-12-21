// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).
package com.ionepal.nepalidatepicker.compose

import androidx.compose.material3.MaterialTheme
import androidx.compose.runtime.Composable
import androidx.compose.runtime.Immutable
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.text.font.FontFamily
import androidx.compose.ui.unit.Dp
import androidx.compose.ui.unit.TextUnit
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp

/** The colours of the Compose pickers (PICKER-SPEC §4). Create with [NepaliDatePickerDefaults.colors]. */
@Immutable
data class NepaliDatePickerColors(
    /** Selection, today ring, buttons. */
    val primary: Color,
    /** Text on the primary colour. */
    val onPrimary: Color,
    val background: Color,
    /** Header background. */
    val surface: Color,
    val text: Color,
    /** Days of other months, AD numbers, weekday headings. */
    val mutedText: Color,
    val weekend: Color,
    val disabled: Color,
    /** Days inside a range. */
    val range: Color,
    val todayBorder: Color,
    /** Outline of the picker; Color.Transparent = none. */
    val border: Color,
)

/** Sizes and font of the Compose pickers. Create with [NepaliDatePickerDefaults.style]. */
@Immutable
data class NepaliDatePickerStyle(
    val borderRadius: Dp,
    /** Height of a day cell; touch targets never go below 48dp. */
    val cellSize: Dp,
    /** null = the system font (which has Devanagari on every Android device). */
    val fontFamily: FontFamily?,
    /** Day number size (must be in sp); other text is scaled from it. */
    val fontSize: TextUnit,
    val elevation: Dp,
) {
    init {
        require(fontSize.isSp) { "fontSize must be given in sp" }
    }
}

object NepaliDatePickerDefaults {
    /** Colours defaulting from [MaterialTheme.colorScheme]; pass any of them to change it. */
    @Composable
    fun colors(
        primary: Color = MaterialTheme.colorScheme.primary,
        onPrimary: Color = MaterialTheme.colorScheme.onPrimary,
        background: Color = MaterialTheme.colorScheme.surface,
        surface: Color = MaterialTheme.colorScheme.surface,
        text: Color = MaterialTheme.colorScheme.onSurface,
        mutedText: Color = MaterialTheme.colorScheme.onSurfaceVariant,
        weekend: Color = MaterialTheme.colorScheme.error,
        disabled: Color = MaterialTheme.colorScheme.onSurface.copy(alpha = 0.38f),
        range: Color = MaterialTheme.colorScheme.primaryContainer,
        todayBorder: Color = primary,
        border: Color = MaterialTheme.colorScheme.outlineVariant,
    ): NepaliDatePickerColors = NepaliDatePickerColors(
        primary, onPrimary, background, surface, text, mutedText, weekend, disabled, range, todayBorder, border,
    )

    /** The built-in light theme (fixed colours, independent of MaterialTheme). */
    fun lightColors(): NepaliDatePickerColors = NepaliDatePickerColors(
        primary = Color(0xFF1A5FB4),
        onPrimary = Color(0xFFFFFFFF),
        background = Color(0xFFFFFFFF),
        surface = Color(0xFFFFFFFF),
        text = Color(0xFF1F1F1F),
        mutedText = Color(0xFF757575),
        weekend = Color(0xFFC62828),
        disabled = Color(0x611F1F1F),
        range = Color(0xFFD6E4F7),
        todayBorder = Color(0xFF1A5FB4),
        border = Color(0xFFDADCE0),
    )

    /** The dark theme preset. */
    fun darkColors(): NepaliDatePickerColors = NepaliDatePickerColors(
        primary = Color(0xFF8AB4F8),
        onPrimary = Color(0xFF0B1E3A),
        background = Color(0xFF1E1F22),
        surface = Color(0xFF2A2B2F),
        text = Color(0xFFE8EAED),
        mutedText = Color(0xFF9AA0A6),
        weekend = Color(0xFFF28B82),
        disabled = Color(0x61E8EAED),
        range = Color(0xFF2D3E5C),
        todayBorder = Color(0xFF8AB4F8),
        border = Color(0xFF3C4043),
    )

    fun style(
        borderRadius: Dp = 16.dp,
        cellSize: Dp = 48.dp,
        fontFamily: FontFamily? = null,
        fontSize: TextUnit = 14.sp,
        elevation: Dp = 0.dp,
    ): NepaliDatePickerStyle = NepaliDatePickerStyle(borderRadius, cellSize, fontFamily, fontSize, elevation)
}
