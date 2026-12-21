// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).
package com.ionepal.nepalidatepicker.sample

import android.content.Intent
import android.os.Bundle
import android.widget.Button
import android.widget.TextView
import android.widget.Toast
import androidx.activity.ComponentActivity
import com.ionepal.nepalidate.NepaliDate
import com.ionepal.nepalidatepicker.DayDecoration
import com.ionepal.nepalidatepicker.NepaliCalendarView
import com.ionepal.nepalidatepicker.NepaliDateInputView
import com.ionepal.nepalidatepicker.NepaliDatePickerDialog
import com.ionepal.nepalidatepicker.SelectionMode

/** Classic Views: an inline calendar, an input field, a dark range calendar and a range dialog. */
class MainActivity : ComponentActivity() {
    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        setContentView(R.layout.activity_main)

        val calendar = findViewById<NepaliCalendarView>(R.id.calendar)
        val calendarValue = findViewById<TextView>(R.id.calendarValue)
        // Holidays and events: a label or a dot under the day number, read by TalkBack too.
        calendar.dayDecorator = com.ionepal.nepalidatepicker.DayDecorator { date ->
            when {
                date.month == 1 && date.day == 1 -> DayDecoration(label = "नयाँ वर्ष", dotColor = 0xFFC62828.toInt(), tooltip = "नयाँ वर्ष")
                date.day == 15 -> DayDecoration(dotColor = 0xFF2E7D32.toInt())
                else -> null
            }
        }
        calendar.setOnDateChangeListener { date ->
            calendarValue.text = date?.format("EEEE, d MMMM yyyy", "ne") ?: ""
        }

        val input = findViewById<NepaliDateInputView>(R.id.input)
        input.setOnDateChangeListener { date -> Toast.makeText(this, "Chosen: $date", Toast.LENGTH_SHORT).show() }

        val range = findViewById<NepaliCalendarView>(R.id.rangeCalendar)
        range.setOnRangeChangeListener { start, end -> calendarValue.text = "$start – ${end ?: "…"}" }

        findViewById<Button>(R.id.openRangeDialog).setOnClickListener {
            NepaliDatePickerDialog.Builder(this)
                .setLanguage("hi")
                .setMode(SelectionMode.RANGE)
                .setStyle(com.ionepal.nepalidatepicker.R.style.NepaliDatePicker_Dark)
                .setShowClearButton(true)
                .setMinDate(NepaliDate.today())
                .setDateFilter { it.weekday == 6 } // no Saturdays
                .setOnRangeChangeListener { start, end -> calendarValue.text = "$start – $end" }
                .show()
        }

        findViewById<Button>(R.id.openCompose).setOnClickListener {
            startActivity(Intent(this, ComposeSampleActivity::class.java))
        }
    }
}
