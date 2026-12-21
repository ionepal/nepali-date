// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).
package com.ionepal.nepalidatepicker.compose

import androidx.compose.foundation.interaction.MutableInteractionSource
import androidx.compose.foundation.interaction.PressInteraction
import androidx.compose.foundation.text.KeyboardActions
import androidx.compose.foundation.text.KeyboardOptions
import androidx.compose.material3.Icon
import androidx.compose.material3.IconButton
import androidx.compose.material3.OutlinedTextField
import androidx.compose.material3.OutlinedTextFieldDefaults
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.rememberUpdatedState
import androidx.compose.runtime.setValue
import androidx.compose.ui.Modifier
import androidx.compose.ui.focus.onFocusChanged
import androidx.compose.ui.res.painterResource
import androidx.compose.material3.LocalTextStyle
import androidx.compose.ui.text.input.ImeAction
import com.ionepal.nepalidate.NepaliDate
import com.ionepal.nepalidatepicker.NepaliDatePickerSettings
import com.ionepal.nepalidatepicker.PickerLogic
import com.ionepal.nepalidatepicker.R
import com.ionepal.nepalidatepicker.SelectionMode

/**
 * A text field for a BS date: shows [value] with `settings.displayFormat`, accepts typed dates (`2082-01-15`,
 * `2082/1/15`, `२०८२-०१-१५`, `15 Baisakh 2082`, …; read on Done or when focus leaves) and opens
 * [NepaliDatePickerDialog] from the calendar icon (or from anywhere in the field when [allowTyping] is false).
 * Invalid text shows an error under the field; [onValueChange] is called only with valid, selectable dates
 * (or null when the text is cleared).
 */
@Composable
fun NepaliDateField(
    value: NepaliDate?,
    onValueChange: (NepaliDate?) -> Unit,
    modifier: Modifier = Modifier,
    settings: NepaliDatePickerSettings = NepaliDatePickerSettings(),
    colors: NepaliDatePickerColors = NepaliDatePickerDefaults.colors(),
    style: NepaliDatePickerStyle = NepaliDatePickerDefaults.style(),
    label: String? = null,
    enabled: Boolean = true,
    readOnly: Boolean = false,
    allowTyping: Boolean = true,
    onOpen: () -> Unit = {},
    onClose: () -> Unit = {},
    onMonthChange: (year: Int, month: Int) -> Unit = { _, _ -> },
) {
    PickerField(
        mode = SelectionMode.SINGLE,
        value = value,
        start = null,
        end = null,
        onCommit = { v, _, _ -> onValueChange(v) },
        modifier = modifier,
        settings = settings,
        colors = colors,
        style = style,
        label = label,
        enabled = enabled,
        readOnly = readOnly,
        allowTyping = allowTyping,
        onOpen = onOpen,
        onClose = onClose,
        onMonthChange = onMonthChange,
    )
}

/** A text field for a BS date range ("start – end"), with a range dialog. See [NepaliDateField]. */
@Composable
fun NepaliDateRangeField(
    start: NepaliDate?,
    end: NepaliDate?,
    onRangeChange: (start: NepaliDate?, end: NepaliDate?) -> Unit,
    modifier: Modifier = Modifier,
    settings: NepaliDatePickerSettings = NepaliDatePickerSettings(),
    colors: NepaliDatePickerColors = NepaliDatePickerDefaults.colors(),
    style: NepaliDatePickerStyle = NepaliDatePickerDefaults.style(),
    label: String? = null,
    enabled: Boolean = true,
    readOnly: Boolean = false,
    allowTyping: Boolean = true,
    onOpen: () -> Unit = {},
    onClose: () -> Unit = {},
    onMonthChange: (year: Int, month: Int) -> Unit = { _, _ -> },
) {
    PickerField(
        mode = SelectionMode.RANGE,
        value = null,
        start = start,
        end = end,
        onCommit = { _, s, e -> onRangeChange(s, e) },
        modifier = modifier,
        settings = settings,
        colors = colors,
        style = style,
        label = label,
        enabled = enabled,
        readOnly = readOnly,
        allowTyping = allowTyping,
        onOpen = onOpen,
        onClose = onClose,
        onMonthChange = onMonthChange,
    )
}

@Composable
private fun PickerField(
    mode: SelectionMode,
    value: NepaliDate?,
    start: NepaliDate?,
    end: NepaliDate?,
    onCommit: (NepaliDate?, NepaliDate?, NepaliDate?) -> Unit,
    modifier: Modifier,
    settings: NepaliDatePickerSettings,
    colors: NepaliDatePickerColors,
    style: NepaliDatePickerStyle,
    label: String?,
    enabled: Boolean,
    readOnly: Boolean,
    allowTyping: Boolean,
    onOpen: () -> Unit,
    onClose: () -> Unit,
    onMonthChange: (Int, Int) -> Unit,
) {
    val strings = rememberPickerStrings(settings.language)
    val shown = if (mode == SelectionMode.RANGE) PickerLogic.formatRange(start, end, settings) else PickerLogic.formatValue(value, settings)
    var text by remember(shown) { mutableStateOf(shown) }
    var error by remember(shown) { mutableStateOf<String?>(null) }
    var open by remember { mutableStateOf(false) }
    var hadFocus by remember { mutableStateOf(false) }
    val typing = allowTyping && !readOnly
    val latestOnOpen by rememberUpdatedState(onOpen)

    fun commit() {
        if (readOnly || text == shown) {
            error = null
            return
        }
        if (text.isBlank()) {
            error = null
            onCommit(null, null, null)
            return
        }
        if (mode == SelectionMode.RANGE) {
            val r = PickerLogic.parseRangeInput(text)
            if (r == null) {
                error = strings.invalidDate
                return
            }
            val second = r.second
            if (!PickerLogic.isSelectable(r.first, settings) || (second != null && !PickerLogic.isSelectable(second, settings))) {
                error = strings.dateNotAllowed
                return
            }
            error = null
            text = PickerLogic.formatRange(r.first, second, settings)
            onCommit(null, r.first, second)
        } else {
            val d = PickerLogic.parseInput(text)
            if (d == null) {
                error = strings.invalidDate
                return
            }
            if (!PickerLogic.isSelectable(d, settings)) {
                error = strings.dateNotAllowed
                return
            }
            error = null
            text = PickerLogic.formatValue(d, settings)
            onCommit(d, null, null)
        }
    }

    val interaction = remember { MutableInteractionSource() }
    if (!typing && enabled && !readOnly) {
        LaunchedEffect(interaction) {
            interaction.interactions.collect {
                if (it is PressInteraction.Release) {
                    open = true
                    latestOnOpen()
                }
            }
        }
    }

    val currentError = error
    OutlinedTextField(
        value = text,
        onValueChange = {
            text = it
            error = null
        },
        modifier = modifier.onFocusChanged { f ->
            if (f.hasFocus) {
                hadFocus = true
            } else if (hadFocus) {
                hadFocus = false
                commit()
            }
        },
        enabled = enabled,
        readOnly = !typing,
        textStyle = if (style.fontFamily != null) LocalTextStyle.current.copy(fontFamily = style.fontFamily) else LocalTextStyle.current,
        label = if (label != null) {
            { Text(label) }
        } else {
            null
        },
        placeholder = { Text(settings.placeholder ?: strings.placeholder) },
        trailingIcon = {
            IconButton(
                onClick = {
                    commit()
                    open = true
                    onOpen()
                },
                enabled = enabled && !readOnly,
            ) {
                Icon(painter = painterResource(R.drawable.np_ic_calendar), contentDescription = strings.openCalendar)
            }
        },
        supportingText = if (currentError != null) {
            { Text(currentError) }
        } else {
            null
        },
        isError = currentError != null,
        keyboardOptions = KeyboardOptions(imeAction = ImeAction.Done),
        keyboardActions = KeyboardActions(onDone = { commit() }),
        singleLine = true,
        interactionSource = interaction,
        colors = OutlinedTextFieldDefaults.colors(
            focusedBorderColor = colors.primary,
            focusedLabelColor = colors.primary,
            cursorColor = colors.primary,
            focusedTrailingIconColor = colors.primary,
            unfocusedTrailingIconColor = colors.primary,
        ),
    )

    if (open) {
        val dialogState = rememberNepaliDatePickerState(
            initialSelectedDate = value,
            minDate = settings.minDate,
            maxDate = settings.maxDate,
            mode = mode,
            initialRangeStart = start,
            initialRangeEnd = end,
        )
        NepaliDatePickerDialog(
            state = dialogState,
            onDismissRequest = {
                open = false
                onClose()
            },
            onConfirm = {
                open = false
                error = null
                if (mode == SelectionMode.RANGE) {
                    onCommit(null, dialogState.rangeStart, dialogState.rangeEnd)
                } else {
                    onCommit(dialogState.selectedDate, null, null)
                }
                onClose()
            },
            settings = settings,
            colors = colors,
            style = style,
            onMonthChange = onMonthChange,
        )
    }
}
