// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).
// Espresso / instrumentation tests of the classic Views (emulator). Run with: gradle :lib:connectedDebugAndroidTest
package com.ionepal.nepalidatepicker

import android.graphics.Bitmap
import android.graphics.Canvas
import android.graphics.Color
import android.view.KeyEvent
import android.view.View
import androidx.activity.ComponentActivity
import androidx.core.view.accessibility.AccessibilityNodeInfoCompat
import androidx.core.view.accessibility.AccessibilityNodeProviderCompat
import androidx.test.core.app.ActivityScenario
import androidx.test.espresso.Espresso.onView
import androidx.test.espresso.action.ViewActions.click
import androidx.test.espresso.assertion.ViewAssertions.matches
import androidx.test.espresso.matcher.RootMatchers.isDialog
import androidx.test.espresso.matcher.ViewMatchers.isDisplayed
import androidx.test.espresso.matcher.ViewMatchers.isEnabled
import org.hamcrest.Matchers.not
import androidx.test.espresso.matcher.ViewMatchers.withContentDescription
import androidx.test.espresso.matcher.ViewMatchers.withText
import androidx.test.ext.junit.runners.AndroidJUnit4
import com.ionepal.nepalidate.NepaliDate
import org.junit.Assert.assertEquals
import org.junit.Assert.assertFalse
import org.junit.Assert.assertNotNull
import org.junit.Assert.assertNull
import org.junit.Assert.assertTrue
import org.junit.Test
import org.junit.runner.RunWith
import java.util.concurrent.atomic.AtomicReference

@RunWith(AndroidJUnit4::class)
class NepaliCalendarViewTest {
    private val baisakh1 = NepaliDate.of(2082, 1, 1)

    private fun launch(configure: (NepaliCalendarView) -> Unit = {}, test: (ActivityScenario<ComponentActivity>, NepaliCalendarView) -> Unit) {
        ActivityScenario.launch(ComponentActivity::class.java).use { scenario ->
            lateinit var view: NepaliCalendarView
            scenario.onActivity { activity ->
                view = NepaliCalendarView(activity)
                view.id = View.generateViewId()
                view.language = "en"
                configure(view)
                view.showMonth(2082, 1)
                activity.setContentView(view)
            }
            test(scenario, view)
        }
    }

    // The compat provider of the grid's ExploreByTouchHelper (the one TalkBack reaches through the platform
    // provider). ViewCompat.getAccessibilityNodeProvider() only wraps the platform object and returns null nodes.
    private fun provider(view: NepaliCalendarView): AccessibilityNodeProviderCompat? =
        view.grid.accessibilityHelper.getAccessibilityNodeProvider(view.grid)

    private fun indexOf(view: NepaliCalendarView, date: NepaliDate): Int =
        view.grid.dayCells.indexOfFirst { it.visible && it.date == date }

    @Test
    fun everyDayHasAnAccessibleNameAndCanBeClickedByTalkBack() = launch { scenario, view ->
        scenario.onActivity {
            val provider = provider(view)
            assertNotNull(provider)
            val index = indexOf(view, baisakh1)
            val node = provider!!.createAccessibilityNodeInfo(index)!!
            assertEquals("Monday, 1 Baisakh 2082", node.contentDescription.toString())
            assertTrue(node.isClickable)
            provider.performAction(index, AccessibilityNodeInfoCompat.ACTION_CLICK, null)
            assertEquals(baisakh1, view.selectedDate)
            assertTrue(provider.createAccessibilityNodeInfo(index)!!.isSelected)
        }
    }

    @Test
    fun nextMonthButton() = launch { scenario, view ->
        val months = AtomicReference<String>()
        scenario.onActivity { view.setOnMonthChangeListener { y, m -> months.set("$y-$m") } }
        onView(withContentDescription("Next month")).perform(click())
        scenario.onActivity {
            assertEquals(2, view.displayedMonth)
            assertEquals("2082-2", months.get())
        }
        onView(withText("Jestha 2082")).check(matches(isDisplayed()))
    }

    @Test
    fun keyboardMovesAndSelects() = launch { scenario, view ->
        val chosen = AtomicReference<NepaliDate>()
        scenario.onActivity {
            view.setOnDateChangeListener { chosen.set(it) }
            val grid = view.grid
            grid.dispatchKeyEvent(KeyEvent(KeyEvent.ACTION_DOWN, KeyEvent.KEYCODE_DPAD_RIGHT))
            grid.dispatchKeyEvent(KeyEvent(KeyEvent.ACTION_DOWN, KeyEvent.KEYCODE_DPAD_DOWN))
            grid.dispatchKeyEvent(KeyEvent(KeyEvent.ACTION_DOWN, KeyEvent.KEYCODE_ENTER))
            assertEquals(NepaliDate.of(2082, 1, 9), chosen.get())
            grid.dispatchKeyEvent(KeyEvent(KeyEvent.ACTION_DOWN, KeyEvent.KEYCODE_PAGE_DOWN))
            assertEquals(2, view.displayedMonth)
        }
    }

    @Test
    fun limitsDisabledDaysAndRange() = launch({
        it.mode = SelectionMode.RANGE
        it.minDate = NepaliDate.of(2082, 1, 3)
        it.dateFilter = DateFilter { d -> d.day == 20 }
    }) { scenario, view ->
        scenario.onActivity {
            val provider = provider(view)!!
            assertFalse(provider.createAccessibilityNodeInfo(indexOf(view, baisakh1))!!.isEnabled)
            assertFalse(provider.createAccessibilityNodeInfo(indexOf(view, NepaliDate.of(2082, 1, 20)))!!.isEnabled)
            provider.performAction(indexOf(view, NepaliDate.of(2082, 1, 20)), AccessibilityNodeInfoCompat.ACTION_CLICK, null)
            assertNull(view.rangeStart)
            provider.performAction(indexOf(view, NepaliDate.of(2082, 1, 12)), AccessibilityNodeInfoCompat.ACTION_CLICK, null)
            provider.performAction(indexOf(view, NepaliDate.of(2082, 1, 4)), AccessibilityNodeInfoCompat.ACTION_CLICK, null)
            assertEquals(NepaliDate.of(2082, 1, 4), view.rangeStart)
            assertEquals(NepaliDate.of(2082, 1, 12), view.rangeEnd)
            assertTrue(view.grid.dayCells[indexOf(view, NepaliDate.of(2082, 1, 8))].isInRange)
        }
        onView(withContentDescription("Previous month")).check(matches(not(isEnabled())))
    }

    @Test
    fun firstDayOfWeekAndNepaliLabels() = launch({
        it.firstDayOfWeek = 1
        it.language = "ne"
    }) { scenario, view ->
        scenario.onActivity {
            assertEquals(1, view.grid.weekdays[0].weekday)
            assertEquals(0, indexOf(view, baisakh1)) // Monday is the first column
            assertEquals("सोमबार, १ वैशाख २०८२", view.grid.dayCells[0].label)
        }
    }

    @Test
    fun themeColoursReachTheRenderedView() = launch { scenario, _ ->
        scenario.onActivity { activity ->
            val v = NepaliCalendarView(activity)
            v.pickerTheme = v.pickerTheme.toBuilder().setPrimaryColor(Color.RED).build()
            v.selectedDate = NepaliDate.of(2082, 1, 10)
            v.measure(View.MeasureSpec.makeMeasureSpec(0, View.MeasureSpec.UNSPECIFIED), View.MeasureSpec.makeMeasureSpec(0, View.MeasureSpec.UNSPECIFIED))
            v.layout(0, 0, v.measuredWidth, v.measuredHeight)
            val bitmap = Bitmap.createBitmap(v.measuredWidth, v.measuredHeight, Bitmap.Config.ARGB_8888)
            v.draw(Canvas(bitmap))
            var found = false
            for (x in 0 until bitmap.width) for (y in 0 until bitmap.height) if (bitmap.getPixel(x, y) == Color.RED) found = true
            assertTrue("the primary colour is drawn", found)
        }
    }

    @Test
    fun dialogReturnsTheDateOnOk() {
        ActivityScenario.launch(ComponentActivity::class.java).use { scenario ->
            val chosen = AtomicReference<NepaliDate>()
            val closed = AtomicReference(false)
            scenario.onActivity { activity ->
                NepaliDatePickerDialog.Builder(activity)
                    .setLanguage("en")
                    .setSelectedDate(baisakh1)
                    .setOnDateChangeListener { chosen.set(it) }
                    .setOnCloseListener { closed.set(true) }
                    .show()
            }
            onView(withText("OK")).inRoot(isDialog()).perform(click())
            scenario.onActivity {
                assertEquals(baisakh1, chosen.get())
                assertTrue(closed.get())
            }
        }
    }

    @Test
    fun inputViewParsesTypedText() {
        ActivityScenario.launch(ComponentActivity::class.java).use { scenario ->
            scenario.onActivity { activity ->
                val input = NepaliDateInputView(activity)
                input.language = "en"
                activity.setContentView(input)
                val chosen = AtomicReference<NepaliDate>()
                input.setOnDateChangeListener { chosen.set(it) }
                input.setText("२०८२/१/१५")
                input.onEditorAction(android.view.inputmethod.EditorInfo.IME_ACTION_DONE)
                assertEquals(NepaliDate.of(2082, 1, 15), chosen.get())
                assertEquals("15 Baisakh 2082", input.text.toString())
                input.setText("not a date")
                input.onEditorAction(android.view.inputmethod.EditorInfo.IME_ACTION_DONE)
                assertEquals("Not a valid date", input.error?.toString())
                assertEquals(NepaliDate.of(2082, 1, 15), input.selectedDate)
            }
        }
    }
}
