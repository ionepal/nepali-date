// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).
// Plain JUnit 4 tests of the shared calendar logic (PICKER-SPEC §6). Run with: gradle :lib:testDebugUnitTest
package com.ionepal.nepalidatepicker

import com.ionepal.nepalidate.BsCalendar
import com.ionepal.nepalidate.NepaliDate
import org.junit.Assert.assertEquals
import org.junit.Assert.assertFalse
import org.junit.Assert.assertNull
import org.junit.Assert.assertTrue
import org.junit.Test

class PickerLogicTest {
    private val en = NepaliDatePickerSettings(language = "en")
    private val strings = PickerStrings.builtIn("en")
    private fun d(y: Int, m: Int, day: Int) = NepaliDate.of(y, m, day)

    // ------------------------------------------------------------------ grid

    @Test
    fun baisakh2082StartsOnMondayForEveryFirstDayOfWeek() {
        assertEquals(1, d(2082, 1, 1).weekday)
        for (fdw in 0..6) {
            val cells = PickerLogic.monthCells(2082, 1, fdw)
            assertEquals(42, cells.size)
            val lead = (1 - fdw + 7) % 7
            assertEquals("fdw $fdw", d(2082, 1, 1), cells[lead].date)
            assertTrue(cells[lead].inMonth)
            if (lead > 0) {
                assertEquals(d(2082, 1, 1).minusDays(1), cells[lead - 1].date)
                assertFalse(cells[lead - 1].inMonth)
            }
            // every column has one weekday
            for (i in cells.indices) assertEquals((fdw + i % 7) % 7, cells[i].date!!.weekday)
            // consecutive days
            for (i in 1 until cells.size) assertEquals(cells[i - 1].date!!.toJdn() + 1, cells[i].date!!.toJdn())
            assertEquals(31, cells.count { it.inMonth })
        }
    }

    @Test
    fun sundayGridMatchesTheLibraryMonthGrid() {
        for (y in intArrayOf(1000, 2000, 2081, 2082, 2083, 5001)) for (m in 1..12) {
            val cells = PickerLogic.monthCells(y, m, 0)
            val weeks = NepaliDate.monthGrid(y, m)
            for (w in weeks.indices) for (c in 0..6) {
                val expected = weeks[w][c]
                val cell = cells[w * 7 + c]
                if (expected == null) assertFalse(cell.inMonth) else {
                    assertTrue(cell.inMonth)
                    assertEquals(expected, cell.date)
                }
            }
        }
    }

    @Test
    fun gridAtTheEndsOfTheSupportedRangeHasNullDates() {
        val first = PickerLogic.monthCells(1000, 1, 0)
        val lead = NepaliDate.MIN.weekday
        for (i in 0 until lead) assertNull(first[i].date)
        assertEquals(NepaliDate.MIN, first[lead].date)
        val last = PickerLogic.monthCells(5001, 12, 0)
        val maxIndex = last.indexOfFirst { it.date == NepaliDate.MAX }
        for (i in maxIndex + 1 until 42) assertNull(last[i].date)
    }

    @Test
    fun weekdayHeadersFollowFirstDayOfWeek() {
        val h = PickerLogic.weekdayHeaders(en.copy(firstDayOfWeek = 1, weekendDays = setOf(0, 6)))
        assertEquals(listOf(1, 2, 3, 4, 5, 6, 0), h.map { it.weekday })
        assertEquals("Mon", h[0].short)
        assertTrue(h[5].isWeekend && h[6].isWeekend && !h[0].isWeekend)
        assertEquals("आइत", PickerLogic.weekdayHeaders(NepaliDatePickerSettings())[0].short)
    }

    // ------------------------------------------------------------------ navigation

    @Test
    fun navigationCrossesYearEnds() {
        val chaitra = PickerLogic.initialNav(YearMonth(2081, 12))
        val next = PickerLogic.next(chaitra, en)
        assertEquals(YearMonth(2082, 1), next.ym)
        assertEquals(YearMonth(2081, 12), PickerLogic.prev(next, en).ym)
        assertEquals(YearMonth(2080, 12), YearMonth.ofIndex(YearMonth(2081, 1).index - 1))
    }

    @Test
    fun titleTapCyclesThroughMonthsAndYears() {
        var nav = PickerLogic.initialNav(YearMonth(2082, 5))
        nav = PickerLogic.titleTap(nav)
        assertEquals(ViewMode.MONTHS, nav.mode)
        assertEquals("2082", PickerLogic.title(nav, en))
        nav = PickerLogic.next(nav, en)
        assertEquals(YearMonth(2083, 5), nav.ym)
        nav = PickerLogic.titleTap(nav)
        assertEquals(ViewMode.YEARS, nav.mode)
        assertEquals(PickerLogic.yearPageStart(2083), nav.yearPage)
        assertTrue(nav.yearPage <= 2083 && 2083 < nav.yearPage + 12)
        nav = PickerLogic.chooseYear(nav, 2090, en)
        assertEquals(ViewMode.MONTHS, nav.mode)
        assertEquals(YearMonth(2090, 5), nav.ym)
        nav = PickerLogic.chooseMonth(nav, 9, en)
        assertEquals(ViewMode.DAYS, nav.mode)
        assertEquals(YearMonth(2090, 9), nav.ym)
        assertEquals("Poush 2090", PickerLogic.title(nav, en))
    }

    @Test
    fun yearPagesAreAlignedAndStopAt5001() {
        assertEquals(1000, PickerLogic.yearPageStart(1000))
        assertEquals(1000, PickerLogic.yearPageStart(1011))
        assertEquals(1012, PickerLogic.yearPageStart(1012))
        val lastPage = PickerLogic.yearPageStart(5001)
        val years = PickerLogic.yearChoices(lastPage, en, null, d(2082, 1, 1))
        assertTrue(years.any { it.value == 5001 && it.visible })
        assertTrue(years.filter { it.value > 5001 }.none { it.visible })
        val nav = NavState(ViewMode.YEARS, YearMonth(5001, 1), lastPage)
        assertFalse(PickerLogic.canNext(nav, en))
    }

    // ------------------------------------------------------------------ limits

    @Test
    fun minAndMaxLimitNavigationAndSelection() {
        val s = en.copy(minDate = d(2082, 1, 10), maxDate = d(2082, 3, 5))
        val first = PickerLogic.initialNav(YearMonth(2082, 1))
        assertFalse(PickerLogic.canPrev(first, s))
        assertEquals(first, PickerLogic.prev(first, s))
        val last = PickerLogic.initialNav(YearMonth(2082, 3))
        assertFalse(PickerLogic.canNext(last, s))
        assertTrue(PickerLogic.canNext(first, s))
        assertFalse(PickerLogic.isSelectable(d(2082, 1, 9), s))
        assertTrue(PickerLogic.isSelectable(d(2082, 1, 10), s))
        assertTrue(PickerLogic.isSelectable(d(2082, 3, 5), s))
        assertFalse(PickerLogic.isSelectable(d(2082, 3, 6), s))
        val cells = PickerLogic.dayCells(YearMonth(2082, 1), s, SelectionMode.SINGLE, null, null, null, d(2082, 1, 1), strings)
        assertFalse(cells.first { it.date == d(2082, 1, 9) }.enabled)
        assertTrue(cells.first { it.date == d(2082, 1, 10) }.enabled)
        // opening: today clamped into the limits
        assertEquals(YearMonth(2082, 3), PickerLogic.initialMonth(null, d(2090, 1, 1), s))
        assertEquals(YearMonth(2082, 1), PickerLogic.initialMonth(null, d(2070, 1, 1), s))
        assertEquals(YearMonth(2085, 2), PickerLogic.initialMonth(d(2085, 2, 2), d(2090, 1, 1), s))
        // keyboard moves stop at the limits
        assertEquals(d(2082, 1, 10), PickerLogic.move(d(2082, 1, 12), Move.PREV_WEEK, s))
        assertEquals(d(2082, 3, 5), PickerLogic.move(d(2082, 3, 1), Move.NEXT_MONTH, s))
        // month chooser
        val months = PickerLogic.monthChoices(2082, s, null, d(2082, 1, 1))
        assertEquals(listOf(true, true, true, false), months.take(4).map { it.enabled })
    }

    @Test
    fun keyboardMovesAndSafeArithmeticAtTheRangeEnds() {
        val s = en.copy(firstDayOfWeek = 1)
        val wed = d(2082, 1, 3) // Wednesday
        assertEquals(3, wed.weekday)
        assertEquals(d(2082, 1, 1), PickerLogic.move(wed, Move.WEEK_START, s))
        assertEquals(d(2082, 1, 7), PickerLogic.move(wed, Move.WEEK_END, s))
        assertEquals(d(2082, 1, 4), PickerLogic.move(wed, Move.NEXT_DAY, s))
        assertEquals(d(2083, 1, 3), PickerLogic.move(wed, Move.NEXT_YEAR, s))
        assertEquals(NepaliDate.MIN, PickerLogic.move(NepaliDate.MIN, Move.PREV_DAY, s))
        assertEquals(NepaliDate.MIN, PickerLogic.move(NepaliDate.MIN, Move.PREV_YEAR, s))
        assertEquals(NepaliDate.MAX, PickerLogic.move(NepaliDate.MAX, Move.NEXT_WEEK, s))
        assertEquals(NepaliDate.MAX, PickerLogic.move(NepaliDate.MAX, Move.NEXT_MONTH, s))
    }

    // ------------------------------------------------------------------ disabled days and selection

    @Test
    fun disabledDaysCannotBeChosen() {
        val s = en.copy(isDateDisabled = DateFilter { it.weekday == 6 })
        val cells = PickerLogic.dayCells(YearMonth(2082, 1), s, SelectionMode.SINGLE, null, null, null, d(2082, 1, 1), strings)
        for (c in cells.filter { it.visible }) assertEquals(c.date!!.weekday != 6, c.enabled)
        assertFalse(PickerLogic.isSelectable(d(2082, 1, 6), s)) // Saturday
    }

    @Test
    fun otherMonthDaysAreHiddenWhenShowOtherMonthsIsOff() {
        val shown = PickerLogic.dayCells(YearMonth(2082, 1), en, SelectionMode.SINGLE, null, null, null, d(2082, 1, 1), strings)
        assertTrue(shown[0].visible && !shown[0].inMonth && shown[0].enabled)
        val hidden = PickerLogic.dayCells(YearMonth(2082, 1), en.copy(showOtherMonths = false), SelectionMode.SINGLE, null, null, null, d(2082, 1, 1), strings)
        assertFalse(hidden[0].visible)
        assertEquals(31, hidden.count { it.visible })
    }

    @Test
    fun rangeSelectionOrder() {
        val a = d(2082, 1, 10)
        val b = d(2082, 1, 5)
        val c = d(2082, 2, 1)
        var r = PickerLogic.tapRange(null, null, a)
        assertEquals(Pair<NepaliDate?, NepaliDate?>(a, null), r)
        r = PickerLogic.tapRange(r.first, r.second, b) // before the start: swapped
        assertEquals(Pair<NepaliDate?, NepaliDate?>(b, a), r)
        r = PickerLogic.tapRange(r.first, r.second, c) // third tap: new range
        assertEquals(Pair<NepaliDate?, NepaliDate?>(c, null), r)
        r = PickerLogic.tapRange(r.first, r.second, c) // same day: one-day range
        assertEquals(Pair<NepaliDate?, NepaliDate?>(c, c), r)

        val cells = PickerLogic.dayCells(YearMonth(2082, 1), en, SelectionMode.RANGE, null, b, a, d(2070, 1, 1), strings)
        val byDay = cells.filter { it.inMonth }.associateBy { it.date!!.day }
        assertTrue(byDay[5]!!.isRangeStart && byDay[5]!!.isSelected)
        assertTrue(byDay[10]!!.isRangeEnd && byDay[10]!!.isSelected)
        for (day in 6..9) assertTrue(byDay[day]!!.isInRange)
        assertFalse(byDay[4]!!.isInRange || byDay[11]!!.isInRange)
        assertEquals("Monday, 5 Baisakh 2082, start of range".replace("Monday", d(2082, 1, 5).weekdayName()), byDay[5]!!.label)
        assertEquals(Pair<NepaliDate?, NepaliDate?>(b, a), PickerLogic.normalizeRange(a, b))
    }

    // ------------------------------------------------------------------ typed input

    @Test
    fun typedInputParsing() {
        val expected = d(2082, 1, 15)
        for (t in listOf(
            "2082-01-15", "2082/1/15", "2082.01.15", " 2082-1-15 ", "२०८२-०१-१५", "२०८२/१/१५",
            "15 Baisakh 2082", "Baisakh 15, 2082", "15 baishakh 2082", "१५ वैशाख २०८२", "१५ बैशाख २०८२",
            "Tuesday, 15 Baisakh 2082", "वि.सं. २०८२ वैशाख १५ गते", "15 Baisakh 2082 BS",
        )) {
            assertEquals(t, expected, PickerLogic.parseInput(t))
        }
        assertEquals(d(2082, 7, 1), PickerLogic.parseInput("१ कात्तिक २०८२"))
        assertEquals(d(2082, 7, 1), PickerLogic.parseInput("१ कार्तिक २०८२"))
        for (t in listOf("", "  ", "2082-13-01", "2082-01-32", "32 Baisakh 2082", "hello", "15 May 2082",
            "15 Baisakh Jestha 2082", "2082", "15 Baisakh", "1 2 Baisakh 2082", "0999-01-01")) {
            assertNull(t, PickerLogic.parseInput(t))
        }
    }

    @Test
    fun typedRangeParsing() {
        val a = d(2082, 1, 1)
        val b = d(2082, 1, 10)
        assertEquals(Pair<NepaliDate, NepaliDate?>(a, b), PickerLogic.parseRangeInput("2082-01-01 – 2082-01-10"))
        assertEquals(Pair<NepaliDate, NepaliDate?>(a, b), PickerLogic.parseRangeInput("2082-01-10 - 2082-01-01"))
        assertEquals(Pair<NepaliDate, NepaliDate?>(a, b), PickerLogic.parseRangeInput("1 Baisakh 2082 to 10 Baisakh 2082"))
        assertEquals(Pair<NepaliDate, NepaliDate?>(a, null), PickerLogic.parseRangeInput("1 Baisakh 2082 –"))
        assertEquals(Pair<NepaliDate, NepaliDate?>(a, null), PickerLogic.parseRangeInput("2082-01-01"))
        assertNull(PickerLogic.parseRangeInput("2082-01-01 – nonsense"))
        // what the field shows can be read back
        val shown = PickerLogic.formatRange(a, b, NepaliDatePickerSettings())
        assertEquals(Pair<NepaliDate, NepaliDate?>(a, b), PickerLogic.parseRangeInput(shown))
        assertEquals(a, PickerLogic.parseInput(PickerLogic.formatValue(a, NepaliDatePickerSettings(language = "hi"))))
    }

    // ------------------------------------------------------------------ language and digits

    @Test
    fun languageAndDigits() {
        val day = d(2082, 1, 1)
        assertEquals("Monday, 1 Baisakh 2082", PickerLogic.dayLabel(day, en))
        assertEquals("सोमबार, १ वैशाख २०८२", PickerLogic.dayLabel(day, NepaliDatePickerSettings()))
        assertEquals("सोमवार, १ वैशाख २०८२", PickerLogic.dayLabel(day, NepaliDatePickerSettings(language = "hi")))
        assertEquals("सोमबार, 1 वैशाख 2082", PickerLogic.dayLabel(day, NepaliDatePickerSettings(devanagariDigits = false)))
        assertEquals("Monday, १ Baisakh २०८२", PickerLogic.dayLabel(day, en.copy(devanagariDigits = true)))
        assertEquals("वैशाख २०८२", PickerLogic.monthTitle(YearMonth(2082, 1), NepaliDatePickerSettings()))
        assertEquals("१ वैशाख २०८२", PickerLogic.formatValue(day, NepaliDatePickerSettings()))
        val cells = PickerLogic.dayCells(YearMonth(2082, 1), NepaliDatePickerSettings(), SelectionMode.SINGLE, null, null, null, day, PickerStrings.builtIn("ne"))
        val first = cells.first { it.date == day }
        assertEquals("१", first.text)
        assertEquals("सोमबार, १ वैशाख २०८२, आज", first.label)
        assertTrue(first.isToday)
    }

    @Test
    fun adDatesAndTitles() {
        val s = en.copy(showAdDates = true)
        assertEquals("Apr–May 2025", PickerLogic.adSubtitle(YearMonth(2082, 1), s))
        val poush = NepaliDate.of(2082, 9, 1)
        val a = poush.toAd()
        val b = poush.lastDayOfMonth().toAd()
        assertTrue(a.year != b.year) // Poush spans the AD new year
        assertEquals("Dec ${a.year}–Jan ${b.year}", PickerLogic.adSubtitle(YearMonth(2082, 9), s))
        assertEquals("अप्रिल–मे २०२५", PickerLogic.adSubtitle(YearMonth(2082, 1), NepaliDatePickerSettings()))
        val cells = PickerLogic.dayCells(YearMonth(2082, 1), s, SelectionMode.SINGLE, null, null, null, d(2070, 1, 1), strings)
        assertEquals("14", cells.first { it.date == d(2082, 1, 1) }.adText)
    }

    @Test
    fun decorationsReachTheModel() {
        val s = en.copy(dayDecorator = DayDecorator { if (it.day == 1) DayDecoration(label = "Holiday", dotColor = 0xFFFF0000.toInt(), tooltip = "New Year") else null })
        val cells = PickerLogic.dayCells(YearMonth(2082, 1), s, SelectionMode.SINGLE, null, null, null, d(2070, 1, 1), strings)
        val first = cells.first { it.date == d(2082, 1, 1) }
        assertEquals("Holiday", first.decoration?.label)
        assertEquals("Monday, 1 Baisakh 2082, Holiday, New Year", first.label)
    }

    @Test(expected = IllegalArgumentException::class)
    fun settingsRejectUnknownLanguage() {
        NepaliDatePickerSettings(language = "fr")
    }

    @Test(expected = IllegalArgumentException::class)
    fun settingsRejectMinAfterMax() {
        NepaliDatePickerSettings(minDate = d(2083, 1, 1), maxDate = d(2082, 1, 1))
    }

    @Test(expected = IllegalArgumentException::class)
    fun settingsRejectBadPattern() {
        NepaliDatePickerSettings(displayFormat = "d MMMM yyyy QQ")
    }

    @Test
    fun calendarRuleIsSuryaDhruva() {
        assertEquals("Surya-Dhruva 1.0", BsCalendar.CALENDAR_RULE)
    }
}
