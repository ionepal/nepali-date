// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).
package com.ionepal.nepalidatepicker.sample

import android.os.Bundle
import androidx.activity.ComponentActivity
import androidx.activity.compose.setContent
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.safeDrawingPadding
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.verticalScroll
import androidx.compose.material3.Button
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.Surface
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.setValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.unit.dp
import com.ionepal.nepalidate.NepaliDate
import com.ionepal.nepalidatepicker.DayDecoration
import com.ionepal.nepalidatepicker.NepaliDatePickerSettings
import com.ionepal.nepalidatepicker.compose.NepaliDateField
import com.ionepal.nepalidatepicker.compose.NepaliDatePicker
import com.ionepal.nepalidatepicker.compose.NepaliDatePickerDefaults
import com.ionepal.nepalidatepicker.compose.NepaliDatePickerDialog
import com.ionepal.nepalidatepicker.compose.NepaliDateRangePicker
import com.ionepal.nepalidatepicker.compose.rememberNepaliDatePickerState
import com.ionepal.nepalidatepicker.compose.rememberNepaliDateRangePickerState

/** Jetpack Compose: inline picker, range picker, text field and dialog. */
class ComposeSampleActivity : ComponentActivity() {
    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        setContent {
            MaterialTheme {
                Surface(Modifier.fillMaxSize()) {
                    Samples()
                }
            }
        }
    }
}

@Composable
private fun Samples() {
    var message by remember { mutableStateOf("") }
    Column(
        modifier = Modifier
            .safeDrawingPadding()
            .verticalScroll(rememberScrollState())
            .padding(16.dp),
        horizontalAlignment = Alignment.CenterHorizontally,
        verticalArrangement = Arrangement.spacedBy(16.dp),
    ) {
        Text(message)

        // 1. Inline, Nepali, AD dates, decorated holidays.
        val state = rememberNepaliDatePickerState()
        NepaliDatePicker(
            state = state,
            settings = NepaliDatePickerSettings(
                showAdDates = true,
                dayDecorator = { if (it.day == 1) DayDecoration(label = "बिदा", dotColor = 0xFFC62828.toInt()) else null },
            ),
            onDateChange = { message = it?.format("EEEE, d MMMM yyyy", "ne") ?: "" },
        )

        // 2. Range, English, week from Monday, custom primary colour.
        val rangeState = rememberNepaliDateRangePickerState()
        NepaliDateRangePicker(
            state = rangeState,
            settings = NepaliDatePickerSettings(language = "en", firstDayOfWeek = 1, weekendDays = setOf(0, 6)),
            colors = NepaliDatePickerDefaults.colors(primary = Color(0xFF00695C)),
            onRangeChange = { s, e -> message = "$s – ${e ?: "…"}" },
        )

        // 3. Text field (typing + dialog), Hindi.
        var date by remember { mutableStateOf<NepaliDate?>(null) }
        NepaliDateField(
            value = date,
            onValueChange = { date = it },
            modifier = Modifier.fillMaxWidth(),
            settings = NepaliDatePickerSettings(language = "hi", showClearButton = true),
            label = "तिथि",
        )

        // 4. Dialog, dark preset, no past dates.
        var open by remember { mutableStateOf(false) }
        Button(onClick = { open = true }) { Text("Dialog") }
        if (open) {
            val dialogState = rememberNepaliDatePickerState(minDate = NepaliDate.today())
            NepaliDatePickerDialog(
                state = dialogState,
                onDismissRequest = { open = false },
                onConfirm = {
                    message = dialogState.selectedDate.toString()
                    open = false
                },
                settings = NepaliDatePickerSettings(minDate = NepaliDate.today()),
                colors = NepaliDatePickerDefaults.darkColors(),
            )
        }
    }
}
