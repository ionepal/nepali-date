// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).
package com.ionepal.nepalidatepicker.compose

import androidx.compose.foundation.background
import androidx.compose.foundation.border
import androidx.compose.foundation.clickable
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.ColumnScope
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.fillMaxHeight
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.height
import androidx.compose.foundation.layout.heightIn
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.size
import androidx.compose.foundation.layout.width
import androidx.compose.foundation.shape.CircleShape
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material3.ButtonDefaults
import androidx.compose.material3.Icon
import androidx.compose.material3.IconButton
import androidx.compose.material3.Text
import androidx.compose.material3.TextButton
import androidx.compose.runtime.Composable
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.runtime.remember
import androidx.compose.runtime.rememberUpdatedState
import androidx.compose.runtime.snapshotFlow
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.drawBehind
import androidx.compose.ui.draw.shadow
import androidx.compose.ui.geometry.Offset
import androidx.compose.ui.geometry.Size
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.platform.LocalConfiguration
import androidx.compose.ui.platform.LocalContext
import androidx.compose.ui.res.painterResource
import androidx.compose.ui.semantics.CollectionInfo
import androidx.compose.ui.semantics.CollectionItemInfo
import androidx.compose.ui.semantics.Role
import androidx.compose.ui.semantics.clearAndSetSemantics
import androidx.compose.ui.semantics.collectionInfo
import androidx.compose.ui.semantics.collectionItemInfo
import androidx.compose.ui.semantics.contentDescription
import androidx.compose.ui.semantics.disabled
import androidx.compose.ui.semantics.heading
import androidx.compose.ui.semantics.onClick
import androidx.compose.ui.semantics.role
import androidx.compose.ui.semantics.selected
import androidx.compose.ui.semantics.semantics
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.text.style.TextAlign
import androidx.compose.ui.unit.Dp
import androidx.compose.ui.unit.dp
import com.ionepal.nepalidate.NepaliDate
import com.ionepal.nepalidatepicker.ChoiceCellModel
import com.ionepal.nepalidatepicker.DayCellModel
import com.ionepal.nepalidatepicker.NepaliDatePickerSettings
import com.ionepal.nepalidatepicker.PickerLogic
import com.ionepal.nepalidatepicker.PickerResources
import com.ionepal.nepalidatepicker.PickerStrings
import com.ionepal.nepalidatepicker.R
import com.ionepal.nepalidatepicker.SelectionMode
import com.ionepal.nepalidatepicker.ViewMode
import kotlinx.coroutines.flow.drop

/**
 * An inline Bikram Sambat date picker for Jetpack Compose (PICKER-SPEC §1–§5).
 *
 * ```kotlin
 * val state = rememberNepaliDatePickerState()
 * NepaliDatePicker(
 *     state = state,
 *     settings = NepaliDatePickerSettings(language = "ne", showAdDates = true),
 *     onDateChange = { date -> … },
 * )
 * ```
 * The state's mode decides single or range selection; [NepaliDateRangePicker] always selects a range.
 * Callbacks are called for the user's actions; [onMonthChange] whenever another month is shown.
 */
@Composable
fun NepaliDatePicker(
    state: NepaliDatePickerState,
    modifier: Modifier = Modifier,
    settings: NepaliDatePickerSettings = NepaliDatePickerSettings(),
    colors: NepaliDatePickerColors = NepaliDatePickerDefaults.colors(),
    style: NepaliDatePickerStyle = NepaliDatePickerDefaults.style(),
    enabled: Boolean = true,
    readOnly: Boolean = false,
    onDateChange: (NepaliDate?) -> Unit = {},
    onRangeChange: (NepaliDate?, NepaliDate?) -> Unit = { _, _ -> },
    onMonthChange: (year: Int, month: Int) -> Unit = { _, _ -> },
) {
    PickerFrame(modifier, colors, style) {
        PickerBody(
            state = state,
            mode = state.mode,
            settings = settings,
            colors = colors,
            style = style,
            enabled = enabled,
            readOnly = readOnly,
            showFooter = true,
            onDateChange = onDateChange,
            onRangeChange = onRangeChange,
            onMonthChange = onMonthChange,
        )
    }
}

/** An inline picker that always selects a range (first tap start, second tap end, PICKER-SPEC §5). */
@Composable
fun NepaliDateRangePicker(
    state: NepaliDatePickerState,
    modifier: Modifier = Modifier,
    settings: NepaliDatePickerSettings = NepaliDatePickerSettings(),
    colors: NepaliDatePickerColors = NepaliDatePickerDefaults.colors(),
    style: NepaliDatePickerStyle = NepaliDatePickerDefaults.style(),
    enabled: Boolean = true,
    readOnly: Boolean = false,
    onRangeChange: (start: NepaliDate?, end: NepaliDate?) -> Unit = { _, _ -> },
    onMonthChange: (year: Int, month: Int) -> Unit = { _, _ -> },
) {
    PickerFrame(modifier, colors, style) {
        PickerBody(
            state = state,
            mode = SelectionMode.RANGE,
            settings = settings,
            colors = colors,
            style = style,
            enabled = enabled,
            readOnly = readOnly,
            showFooter = true,
            onDateChange = {},
            onRangeChange = onRangeChange,
            onMonthChange = onMonthChange,
        )
    }
}

// ====================================================================== internals

@Composable
internal fun rememberPickerStrings(language: String): PickerStrings {
    val context = LocalContext.current
    val configuration = LocalConfiguration.current
    return remember(language, configuration) { PickerResources.strings(context, language) }
}

internal fun cellHeight(style: NepaliDatePickerStyle): Dp = maxOf(style.cellSize, 48.dp)

/** Background, border, shadow and fixed width of a picker. */
@Composable
internal fun PickerFrame(
    modifier: Modifier,
    colors: NepaliDatePickerColors,
    style: NepaliDatePickerStyle,
    content: @Composable ColumnScope.() -> Unit,
) {
    val shape = RoundedCornerShape(style.borderRadius)
    val borderModifier = if (colors.border.alpha > 0f) Modifier.border(1.dp, colors.border, shape) else Modifier
    Column(
        modifier = modifier
            .width(maxOf(style.cellSize, 48.dp) * 7 + 16.dp)
            .shadow(style.elevation, shape)
            .background(colors.background, shape)
            .then(borderModifier)
            .padding(8.dp),
        content = content,
    )
}

/** Today: show today's month and select today if it can be chosen. Returns true if the selection changed. */
internal fun selectToday(state: NepaliDatePickerState, mode: SelectionMode, settings: NepaliDatePickerSettings): Boolean {
    val today = NepaliDate.today()
    state.nav = PickerLogic.showDate(PickerLogic.clamp(today, settings.minDate, settings.maxDate))
    if (!PickerLogic.isSelectable(today, settings)) return false
    if (mode == SelectionMode.RANGE) {
        val r = PickerLogic.tapRange(state.rangeStart, state.rangeEnd, today)
        state.rangeStart = r.first
        state.rangeEnd = r.second
    } else {
        state.selectedDate = today
    }
    return true
}

internal fun clearSelection(state: NepaliDatePickerState, mode: SelectionMode) {
    if (mode == SelectionMode.RANGE) {
        state.rangeStart = null
        state.rangeEnd = null
    } else {
        state.selectedDate = null
    }
}

@Composable
internal fun PickerBody(
    state: NepaliDatePickerState,
    mode: SelectionMode,
    settings: NepaliDatePickerSettings,
    colors: NepaliDatePickerColors,
    style: NepaliDatePickerStyle,
    enabled: Boolean,
    readOnly: Boolean,
    showFooter: Boolean,
    onDateChange: (NepaliDate?) -> Unit,
    onRangeChange: (NepaliDate?, NepaliDate?) -> Unit,
    onMonthChange: (Int, Int) -> Unit,
) {
    val strings = rememberPickerStrings(settings.language)
    val today = remember { NepaliDate.today() }
    val nav = state.nav
    val canSelect = enabled && !readOnly

    val latestMonthChange = rememberUpdatedState(onMonthChange)
    LaunchedEffect(state) {
        snapshotFlow { state.nav.ym }
            .drop(1)
            .collect { ym -> latestMonthChange.value(ym.year, ym.month) }
    }

    fun tap(d: NepaliDate) {
        if (!canSelect || !PickerLogic.isSelectable(d, settings)) return
        if (mode == SelectionMode.RANGE) {
            val r = PickerLogic.tapRange(state.rangeStart, state.rangeEnd, d)
            state.rangeStart = r.first
            state.rangeEnd = r.second
        } else {
            state.selectedDate = d
        }
        if (!state.nav.ym.contains(d)) state.nav = PickerLogic.showDate(d)
        if (mode == SelectionMode.RANGE) onRangeChange(state.rangeStart, state.rangeEnd) else onDateChange(state.selectedDate)
    }

    // ---------------------------------------------------------------- header
    val title = PickerLogic.title(nav, settings)
    Row(
        modifier = Modifier
            .fillMaxWidth()
            .background(colors.surface, RoundedCornerShape(style.borderRadius)),
        verticalAlignment = Alignment.CenterVertically,
    ) {
        val prevLabel = when (nav.mode) {
            ViewMode.DAYS -> strings.previousMonth
            ViewMode.MONTHS -> strings.previousYear
            ViewMode.YEARS -> strings.previousYears
        }
        val nextLabel = when (nav.mode) {
            ViewMode.DAYS -> strings.nextMonth
            ViewMode.MONTHS -> strings.nextYear
            ViewMode.YEARS -> strings.nextYears
        }
        val canPrev = enabled && PickerLogic.canPrev(nav, settings)
        val canNext = enabled && PickerLogic.canNext(nav, settings)
        IconButton(onClick = { state.nav = PickerLogic.prev(state.nav, settings) }, enabled = canPrev) {
            Icon(
                painter = painterResource(R.drawable.np_ic_chevron_left),
                contentDescription = prevLabel,
                tint = if (canPrev) colors.text else colors.disabled,
            )
        }
        val titleAction = when (nav.mode) {
            ViewMode.DAYS -> strings.chooseMonth
            ViewMode.MONTHS -> strings.chooseYear
            ViewMode.YEARS -> strings.chooseDate
        }
        Column(
            modifier = Modifier
                .weight(1f)
                .heightIn(min = 48.dp)
                .clickable(enabled = enabled, onClickLabel = titleAction, role = Role.Button) {
                    state.nav = PickerLogic.titleTap(state.nav)
                }
                .semantics { heading() },
            horizontalAlignment = Alignment.CenterHorizontally,
            verticalArrangement = Arrangement.Center,
        ) {
            Text(
                text = title,
                color = if (enabled) colors.text else colors.disabled,
                fontSize = style.fontSize * 1.15f,
                fontFamily = style.fontFamily,
                fontWeight = FontWeight.Bold,
                textAlign = TextAlign.Center,
            )
            if (settings.showAdDates && nav.mode == ViewMode.DAYS) {
                Text(
                    text = PickerLogic.adSubtitle(nav.ym, settings),
                    color = colors.mutedText,
                    fontSize = style.fontSize * 0.8f,
                    fontFamily = style.fontFamily,
                    textAlign = TextAlign.Center,
                )
            }
        }
        IconButton(onClick = { state.nav = PickerLogic.next(state.nav, settings) }, enabled = canNext) {
            Icon(
                painter = painterResource(R.drawable.np_ic_chevron_right),
                contentDescription = nextLabel,
                tint = if (canNext) colors.text else colors.disabled,
            )
        }
    }

    // ---------------------------------------------------------------- grid
    val cellH = cellHeight(style)
    val headerH = 32.dp
    Box(
        modifier = Modifier
            .fillMaxWidth()
            .padding(top = 4.dp)
            .height(headerH + cellH * 6),
    ) {
        when (nav.mode) {
            ViewMode.DAYS -> {
                val cells = PickerLogic.dayCells(
                    nav.ym, settings, mode, state.selectedDate, state.rangeStart, state.rangeEnd, today, strings,
                )
                val headers = PickerLogic.weekdayHeaders(settings)
                Column(Modifier.fillMaxSize().semantics { collectionInfo = CollectionInfo(rowCount = 6, columnCount = 7) }) {
                    Row(Modifier.fillMaxWidth().height(headerH)) {
                        for (h in headers) {
                            Box(
                                modifier = Modifier
                                    .weight(1f)
                                    .fillMaxHeight()
                                    .semantics { contentDescription = h.full },
                                contentAlignment = Alignment.Center,
                            ) {
                                Text(
                                    text = h.short,
                                    color = if (h.isWeekend) colors.weekend else colors.mutedText,
                                    fontSize = style.fontSize * 0.85f,
                                    fontFamily = style.fontFamily,
                                )
                            }
                        }
                    }
                    for (row in 0 until 6) {
                        Row(Modifier.fillMaxWidth().height(cellH)) {
                            for (col in 0 until 7) {
                                val cell = cells[row * 7 + col]
                                DayCell(
                                    cell = cell,
                                    row = row,
                                    col = col,
                                    modifier = Modifier.weight(1f).fillMaxHeight(),
                                    colors = colors,
                                    style = style,
                                    interactive = canSelect,
                                    onTap = { cell.date?.let { tap(it) } },
                                )
                            }
                        }
                    }
                }
            }
            ViewMode.MONTHS -> ChoiceGrid(
                items = PickerLogic.monthChoices(nav.ym.year, settings, chosen(state, mode), today),
                colors = colors,
                style = style,
                enabled = enabled,
                onChoose = { state.nav = PickerLogic.chooseMonth(state.nav, it, settings) },
            )
            ViewMode.YEARS -> ChoiceGrid(
                items = PickerLogic.yearChoices(nav.yearPage, settings, chosen(state, mode), today),
                colors = colors,
                style = style,
                enabled = enabled,
                onChoose = { state.nav = PickerLogic.chooseYear(state.nav, it, settings) },
            )
        }
    }

    // ---------------------------------------------------------------- footer
    if (showFooter && (settings.showTodayButton || settings.showClearButton)) {
        Row(Modifier.fillMaxWidth(), horizontalArrangement = Arrangement.End) {
            if (settings.showClearButton) {
                TextButton(
                    onClick = {
                        clearSelection(state, mode)
                        if (mode == SelectionMode.RANGE) onRangeChange(null, null) else onDateChange(null)
                    },
                    enabled = canSelect,
                    colors = ButtonDefaults.textButtonColors(contentColor = colors.primary, disabledContentColor = colors.disabled),
                ) { Text(strings.clear, fontFamily = style.fontFamily) }
            }
            if (settings.showTodayButton) {
                TextButton(
                    onClick = {
                        if (selectToday(state, mode, settings)) {
                            if (mode == SelectionMode.RANGE) onRangeChange(state.rangeStart, state.rangeEnd) else onDateChange(state.selectedDate)
                        }
                    },
                    enabled = canSelect,
                    colors = ButtonDefaults.textButtonColors(contentColor = colors.primary, disabledContentColor = colors.disabled),
                ) { Text(strings.today, fontFamily = style.fontFamily) }
            }
        }
    }
}

private fun chosen(state: NepaliDatePickerState, mode: SelectionMode): NepaliDate? =
    if (mode == SelectionMode.RANGE) state.rangeStart else state.selectedDate

@Composable
private fun DayCell(
    cell: DayCellModel,
    row: Int,
    col: Int,
    modifier: Modifier,
    colors: NepaliDatePickerColors,
    style: NepaliDatePickerStyle,
    interactive: Boolean,
    onTap: () -> Unit,
) {
    if (!cell.visible || cell.date == null) {
        Box(modifier)
        return
    }
    // With an AD day number in the top-right corner the circle is smaller, so the ring of today and the selection
    // circle do not run through that number.
    val circle = if (cell.adText != null) minOf(cellHeight(style), 48.dp) * 0.62f else minOf(cellHeight(style), 48.dp) - 6.dp
    val decoration = cell.decoration
    val decoText = decoration?.textColor
    val decoDot = decoration?.dotColor
    val decoLabel = decoration?.label
    val textColor = when {
        cell.isSelected -> colors.onPrimary
        !cell.enabled -> colors.disabled
        !cell.inMonth -> colors.mutedText
        decoText != null -> Color(decoText)
        cell.isWeekend -> colors.weekend
        else -> colors.text
    }
    val clickable = interactive && cell.enabled
    val range = colors.range
    Box(
        modifier = modifier
            .drawBehind {
                val band = circle.toPx()
                val top = (size.height - band) / 2f
                when {
                    cell.isInRange -> drawRect(range, topLeft = Offset(0f, top), size = Size(size.width, band))
                    cell.isRangeStart && !cell.isRangeEnd ->
                        drawRect(range, topLeft = Offset(size.width / 2f, top), size = Size(size.width / 2f, band))
                    cell.isRangeEnd && !cell.isRangeStart ->
                        drawRect(range, topLeft = Offset(0f, top), size = Size(size.width / 2f, band))
                }
            }
            .clickable(enabled = clickable, role = Role.Button, onClick = onTap)
            .clearAndSetSemantics {
                contentDescription = cell.label
                if (clickable) {
                    onClick {
                        onTap()
                        true
                    }
                }
                role = Role.Button
                selected = cell.isSelected
                collectionItemInfo = CollectionItemInfo(rowIndex = row, rowSpan = 1, columnIndex = col, columnSpan = 1)
                if (!clickable) disabled()
            },
    ) {
        val inner = Modifier
            .align(Alignment.Center)
            .size(circle)
            .then(if (cell.isSelected) Modifier.background(colors.primary, CircleShape) else Modifier)
            .then(if (cell.isToday && !cell.isSelected) Modifier.border(1.5.dp, colors.todayBorder, CircleShape) else Modifier)
        Box(inner, contentAlignment = Alignment.Center) {
            Text(
                text = cell.text,
                color = textColor,
                fontSize = style.fontSize,
                fontFamily = style.fontFamily,
                fontWeight = if (cell.isToday || cell.isSelected) FontWeight.Bold else FontWeight.Normal,
            )
        }
        val ad = cell.adText
        if (ad != null) {
            Text(
                text = ad,
                modifier = Modifier.align(Alignment.TopEnd).padding(top = 2.dp, end = 3.dp),
                color = colors.mutedText, // drawn outside the selection circle
                fontSize = style.fontSize * 0.55f,
                fontFamily = style.fontFamily,
            )
        }
        if (!decoLabel.isNullOrEmpty()) {
            Text(
                text = decoLabel,
                modifier = Modifier.align(Alignment.BottomCenter),
                color = if (cell.isSelected) colors.onPrimary else (if (decoDot != null) Color(decoDot) else colors.mutedText),
                fontSize = style.fontSize * 0.5f,
                fontFamily = style.fontFamily,
                maxLines = 1,
            )
        } else if (decoDot != null) {
            Box(
                Modifier
                    .align(Alignment.BottomCenter)
                    .padding(bottom = 6.dp)
                    .size(4.dp)
                    .background(if (cell.isSelected) colors.onPrimary else Color(decoDot), CircleShape),
            )
        }
    }
}

@Composable
private fun ChoiceGrid(
    items: List<ChoiceCellModel>,
    colors: NepaliDatePickerColors,
    style: NepaliDatePickerStyle,
    enabled: Boolean,
    onChoose: (Int) -> Unit,
) {
    val shape = RoundedCornerShape(minOf(style.borderRadius, 24.dp))
    Column(Modifier.fillMaxSize().semantics { collectionInfo = CollectionInfo(rowCount = 4, columnCount = 3) }) {
        for (row in 0 until 4) {
            Row(Modifier.fillMaxWidth().weight(1f)) {
                for (col in 0 until 3) {
                    val item = items[row * 3 + col]
                    val cellModifier = Modifier.weight(1f).fillMaxHeight().padding(4.dp)
                    if (!item.visible) {
                        Box(cellModifier)
                        continue
                    }
                    val clickable = enabled && item.enabled
                    Box(
                        modifier = cellModifier
                            .heightIn(min = 48.dp)
                            .then(if (item.isSelected) Modifier.background(colors.primary, shape) else Modifier)
                            .then(if (item.isCurrent && !item.isSelected) Modifier.border(1.5.dp, colors.todayBorder, shape) else Modifier)
                            .clickable(enabled = clickable, role = Role.Button) { onChoose(item.value) }
                            .clearAndSetSemantics {
                                contentDescription = item.label
                                if (clickable) {
                                    onClick {
                                        onChoose(item.value)
                                        true
                                    }
                                }
                                role = Role.Button
                                selected = item.isSelected
                                collectionItemInfo = CollectionItemInfo(rowIndex = row, rowSpan = 1, columnIndex = col, columnSpan = 1)
                                if (!clickable) disabled()
                            },
                        contentAlignment = Alignment.Center,
                    ) {
                        Text(
                            text = item.text,
                            color = when {
                                item.isSelected -> colors.onPrimary
                                !item.enabled -> colors.disabled
                                else -> colors.text
                            },
                            fontSize = style.fontSize,
                            fontFamily = style.fontFamily,
                            fontWeight = if (item.isSelected || item.isCurrent) FontWeight.Bold else FontWeight.Normal,
                        )
                    }
                }
            }
        }
    }
}
