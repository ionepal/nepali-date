// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).
package com.ionepal.nepalidatepicker.compose

import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.Spacer
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.padding
import androidx.compose.material3.ButtonDefaults
import androidx.compose.material3.Text
import androidx.compose.material3.TextButton
import androidx.compose.runtime.Composable
import androidx.compose.ui.Modifier
import androidx.compose.ui.unit.dp
import androidx.compose.ui.window.Dialog
import androidx.compose.ui.window.DialogProperties
import com.ionepal.nepalidatepicker.NepaliDatePickerSettings
import com.ionepal.nepalidatepicker.SelectionMode

/**
 * A dialog with a picker, Today / Clear (when enabled in [settings]) and Cancel / OK.
 * The dialog edits [state] directly; read the chosen value from it in [onConfirm]. To make Cancel discard the
 * changes, create the state when the dialog opens (as [NepaliDateField] does):
 *
 * ```kotlin
 * var open by remember { mutableStateOf(false) }
 * if (open) {
 *     val state = rememberNepaliDatePickerState(initialSelectedDate = date)
 *     NepaliDatePickerDialog(
 *         state = state,
 *         onDismissRequest = { open = false },
 *         onConfirm = { date = state.selectedDate; open = false },
 *     )
 * }
 * ```
 */
@Composable
fun NepaliDatePickerDialog(
    state: NepaliDatePickerState,
    onDismissRequest: () -> Unit,
    onConfirm: () -> Unit,
    modifier: Modifier = Modifier,
    settings: NepaliDatePickerSettings = NepaliDatePickerSettings(),
    colors: NepaliDatePickerColors = NepaliDatePickerDefaults.colors(),
    style: NepaliDatePickerStyle = NepaliDatePickerDefaults.style(),
    title: String? = null,
    onMonthChange: (year: Int, month: Int) -> Unit = { _, _ -> },
    properties: DialogProperties = DialogProperties(usePlatformDefaultWidth = false),
) {
    val strings = rememberPickerStrings(settings.language)
    val mode = state.mode
    Dialog(onDismissRequest = onDismissRequest, properties = properties) {
        val dialogStyle = if (style.elevation < 6.dp) style.copy(elevation = 6.dp) else style
        PickerFrame(modifier, colors, dialogStyle) {
            if (title != null) {
                Text(
                    text = title,
                    modifier = Modifier.padding(horizontal = 16.dp, vertical = 8.dp),
                    color = colors.text,
                    fontSize = style.fontSize * 1.3f,
                    fontFamily = style.fontFamily,
                )
            }
            PickerBody(
                state = state,
                mode = mode,
                settings = settings,
                colors = colors,
                style = style,
                enabled = true,
                readOnly = false,
                showFooter = false,
                onDateChange = {},
                onRangeChange = { _, _ -> },
                onMonthChange = onMonthChange,
            )
            val buttonColors = ButtonDefaults.textButtonColors(contentColor = colors.primary, disabledContentColor = colors.disabled)
            Row(Modifier.fillMaxWidth()) {
                if (settings.showTodayButton) {
                    TextButton(onClick = { selectToday(state, mode, settings) }, colors = buttonColors) {
                        Text(strings.today, fontFamily = style.fontFamily)
                    }
                }
                if (settings.showClearButton) {
                    TextButton(onClick = { clearSelection(state, mode) }, colors = buttonColors) {
                        Text(strings.clear, fontFamily = style.fontFamily)
                    }
                }
                Spacer(Modifier.weight(1f))
                TextButton(onClick = onDismissRequest, colors = buttonColors) {
                    Text(strings.cancel, fontFamily = style.fontFamily)
                }
                TextButton(
                    onClick = onConfirm,
                    enabled = mode == SelectionMode.SINGLE || state.rangeStart == null || state.rangeEnd != null,
                    colors = buttonColors,
                ) {
                    Text(strings.ok, fontFamily = style.fontFamily)
                }
            }
        }
    }
}
