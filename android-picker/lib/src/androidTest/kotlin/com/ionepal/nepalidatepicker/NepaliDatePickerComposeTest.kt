// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).
// Compose UI tests (emulator). Run with: gradle :lib:connectedDebugAndroidTest
package com.ionepal.nepalidatepicker

import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.setValue
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.graphics.toPixelMap
import androidx.compose.ui.test.assertIsDisplayed
import androidx.compose.ui.test.assertIsEnabled
import androidx.compose.ui.test.assertIsNotEnabled
import androidx.compose.ui.test.assertIsSelected
import androidx.compose.ui.test.captureToImage
import androidx.compose.ui.test.hasSetTextAction
import androidx.compose.ui.test.junit4.createComposeRule
import androidx.compose.ui.test.onNodeWithContentDescription
import androidx.compose.ui.test.onNodeWithText
import androidx.compose.ui.test.onRoot
import androidx.compose.ui.test.performClick
import androidx.compose.ui.test.performImeAction
import androidx.compose.ui.test.performTextReplacement
import androidx.test.ext.junit.runners.AndroidJUnit4
import androidx.test.filters.SdkSuppress
import com.ionepal.nepalidate.NepaliDate
import com.ionepal.nepalidatepicker.compose.NepaliDateField
import com.ionepal.nepalidatepicker.compose.NepaliDatePicker
import com.ionepal.nepalidatepicker.compose.NepaliDatePickerDefaults
import com.ionepal.nepalidatepicker.compose.NepaliDatePickerState
import com.ionepal.nepalidatepicker.compose.NepaliDateRangePicker
import com.ionepal.nepalidatepicker.compose.rememberNepaliDatePickerState
import com.ionepal.nepalidatepicker.compose.rememberNepaliDateRangePickerState
import org.junit.Assert.assertEquals
import org.junit.Assert.assertNull
import org.junit.Assert.assertTrue
import org.junit.Rule
import org.junit.Test
import org.junit.runner.RunWith

@RunWith(AndroidJUnit4::class)
class NepaliDatePickerComposeTest {
    @get:Rule
    val rule = createComposeRule()

    private val baisakh1 = NepaliDate.of(2082, 1, 1)
    private val en = NepaliDatePickerSettings(language = "en")

    @Test
    fun selectsADayByItsAccessibleName() {
        lateinit var state: NepaliDatePickerState
        var changed: NepaliDate? = null
        rule.setContent {
            state = rememberNepaliDatePickerState(initialDisplayedMonth = baisakh1)
            NepaliDatePicker(state = state, settings = en, onDateChange = { changed = it })
        }
        rule.onNodeWithContentDescription("Monday, 1 Baisakh 2082").assertIsDisplayed().performClick()
        rule.runOnIdle {
            assertEquals(baisakh1, state.selectedDate)
            assertEquals(baisakh1, changed)
        }
        rule.onNodeWithContentDescription("Monday, 1 Baisakh 2082").assertIsSelected()
    }

    @Test
    fun navigatesAcrossTheYearEndAndThroughTheChoosers() {
        lateinit var state: NepaliDatePickerState
        var months = 0
        rule.setContent {
            state = rememberNepaliDatePickerState(initialDisplayedMonth = NepaliDate.of(2081, 12, 1))
            NepaliDatePicker(state = state, settings = en, onMonthChange = { _, _ -> months++ })
        }
        rule.onNodeWithText("Chaitra 2081").assertIsDisplayed()
        rule.onNodeWithContentDescription("Next month").performClick()
        rule.onNodeWithText("Baisakh 2082").assertIsDisplayed()
        rule.runOnIdle {
            assertEquals(2082, state.displayedYear)
            assertEquals(1, state.displayedMonth)
            assertEquals(1, months)
        }
        rule.onNodeWithText("Baisakh 2082").performClick() // months
        rule.onNodeWithContentDescription("Jestha 2082").performClick()
        rule.onNodeWithText("Jestha 2082").assertIsDisplayed()
    }

    @Test
    fun limitsAndDisabledDays() {
        rule.setContent {
            val state = rememberNepaliDatePickerState(initialDisplayedMonth = baisakh1)
            NepaliDatePicker(
                state = state,
                settings = en.copy(minDate = NepaliDate.of(2082, 1, 2), isDateDisabled = DateFilter { it.day == 3 }),
            )
        }
        rule.onNodeWithContentDescription("Previous month").assertIsNotEnabled()
        rule.onNodeWithContentDescription("Monday, 1 Baisakh 2082").assertIsNotEnabled()
        rule.onNodeWithContentDescription("Tuesday, 2 Baisakh 2082").assertIsEnabled()
        rule.onNodeWithContentDescription("Wednesday, 3 Baisakh 2082").assertIsNotEnabled()
    }

    @Test
    fun rangeSelectionSwapsAnEndBeforeTheStart() {
        lateinit var state: NepaliDatePickerState
        rule.setContent {
            state = rememberNepaliDateRangePickerState(initialDisplayedMonth = baisakh1)
            NepaliDateRangePicker(state = state, settings = en)
        }
        rule.onNodeWithContentDescription(NepaliDate.of(2082, 1, 10).format("EEEE, d MMMM yyyy")).performClick()
        // the 10th is now the start ("…, start of range"); the 5th is tapped by its plain name
        rule.onNodeWithContentDescription(NepaliDate.of(2082, 1, 5).format("EEEE, d MMMM yyyy")).performClick()
        rule.runOnIdle {
            assertEquals(NepaliDate.of(2082, 1, 5), state.rangeStart)
            assertEquals(NepaliDate.of(2082, 1, 10), state.rangeEnd)
        }
        rule.onNodeWithContentDescription(NepaliDate.of(2082, 1, 7).format("EEEE, d MMMM yyyy")).assertIsDisplayed()
    }

    @Test
    fun nepaliLanguageAndDigits() {
        rule.setContent {
            val state = rememberNepaliDatePickerState(initialDisplayedMonth = baisakh1)
            NepaliDatePicker(state = state)
        }
        rule.onNodeWithContentDescription("सोमबार, १ वैशाख २०८२").assertIsDisplayed()
        rule.onNodeWithText("वैशाख २०८२").assertIsDisplayed()
    }

    @Test
    @SdkSuppress(minSdkVersion = 26)
    fun themeColoursReachTheScreen() {
        val red = Color(0xFFFF0000)
        rule.setContent {
            val state = rememberNepaliDatePickerState(initialSelectedDate = NepaliDate.of(2082, 1, 10))
            NepaliDatePicker(state = state, settings = en, colors = NepaliDatePickerDefaults.colors(primary = red))
        }
        val pixels = rule.onRoot().captureToImage().toPixelMap()
        var found = false
        loop@ for (x in 0 until pixels.width) for (y in 0 until pixels.height) {
            if (pixels[x, y] == red) {
                found = true
                break@loop
            }
        }
        assertTrue("the primary colour is drawn", found)
    }

    @Test
    fun fieldAcceptsTypedDates() {
        var value: NepaliDate? = null
        rule.setContent {
            var v by remember { mutableStateOf<NepaliDate?>(null) }
            NepaliDateField(value = v, onValueChange = { v = it; value = it }, settings = en)
        }
        rule.onNode(hasSetTextAction()).performTextReplacement("2082-01-15")
        rule.onNode(hasSetTextAction()).performImeAction()
        rule.runOnIdle { assertEquals(NepaliDate.of(2082, 1, 15), value) }
        rule.onNodeWithText("15 Baisakh 2082").assertIsDisplayed()

        rule.onNode(hasSetTextAction()).performTextReplacement("2082-13-01")
        rule.onNode(hasSetTextAction()).performImeAction()
        rule.onNodeWithText("Not a valid date").assertIsDisplayed()
        rule.runOnIdle { assertEquals(NepaliDate.of(2082, 1, 15), value) }

        rule.onNode(hasSetTextAction()).performTextReplacement("")
        rule.onNode(hasSetTextAction()).performImeAction()
        rule.runOnIdle { assertNull(value) }
    }
}
