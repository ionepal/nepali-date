// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).
// Calendar logic shared by the classic Views and the Compose pickers: the 6-week grid, navigation, limits,
// range selection, keyboard moves, typed-input parsing, titles and accessibility labels.
// Pure Kotlin on the JVM (no Android classes), so it is covered by plain JUnit tests in src/test.
package com.ionepal.nepalidatepicker

import com.ionepal.nepalidate.BsCalendar
import com.ionepal.nepalidate.NepaliDate
import java.util.Locale

/** What the grid shows: the days of a month, the 12 months of a year, or a page of 12 years. */
internal enum class ViewMode { DAYS, MONTHS, YEARS }

/** A BS month. [index] counts months from year 0 so that months compare and add simply. */
internal data class YearMonth(val year: Int, val month: Int) : Comparable<YearMonth> {
    val index: Int get() = year * 12 + (month - 1)

    override fun compareTo(other: YearMonth): Int = index.compareTo(other.index)

    fun contains(date: NepaliDate): Boolean = date.year == year && date.month == month

    companion object {
        fun of(date: NepaliDate): YearMonth = YearMonth(date.year, date.month)
        fun ofIndex(index: Int): YearMonth = YearMonth(index.floorDiv(12), index.mod(12) + 1)
    }
}

/** Navigation state: the mode, the month shown, and the first year of the year page. */
internal data class NavState(val mode: ViewMode, val ym: YearMonth, val yearPage: Int)

/** One of the 42 grid positions: a date (null outside BS 1000–5001) and whether it belongs to the month shown. */
internal class GridCell(val date: NepaliDate?, val inMonth: Boolean)

/** Everything needed to draw and announce one day cell. */
internal class DayCellModel(
    val date: NepaliDate?,
    val inMonth: Boolean,
    val visible: Boolean,
    val enabled: Boolean,
    val isToday: Boolean,
    val isSelected: Boolean,
    /** Start of a complete range of two or more days (draws the band to the right). */
    val isRangeStart: Boolean,
    /** End of a complete range of two or more days (draws the band to the left). */
    val isRangeEnd: Boolean,
    /** Strictly between the start and end of a range. */
    val isInRange: Boolean,
    val isWeekend: Boolean,
    val text: String,
    val adText: String?,
    val decoration: DayDecoration?,
    /** Accessible name, e.g. "Monday, 1 Baisakh 2082". */
    val label: String,
) {
    companion object {
        val HIDDEN = DayCellModel(
            date = null, inMonth = false, visible = false, enabled = false, isToday = false, isSelected = false,
            isRangeStart = false, isRangeEnd = false, isInRange = false, isWeekend = false, text = "",
            adText = null, decoration = null, label = "",
        )
    }
}

/** A month (value 1–12) or a year in the month / year chooser. */
internal class ChoiceCellModel(
    val value: Int,
    val text: String,
    val label: String,
    val visible: Boolean,
    val enabled: Boolean,
    val isSelected: Boolean,
    val isCurrent: Boolean,
)

/** A weekday column heading. */
internal class WeekdayHeader(val weekday: Int, val short: String, val full: String, val isWeekend: Boolean)

/** Keyboard / D-pad moves of the focused day. */
internal enum class Move { PREV_DAY, NEXT_DAY, PREV_WEEK, NEXT_WEEK, PREV_MONTH, NEXT_MONTH, PREV_YEAR, NEXT_YEAR, WEEK_START, WEEK_END }

internal object PickerLogic {
    const val DAY_CELLS = 42
    const val CHOICE_CELLS = 12
    const val YEARS_PER_PAGE = 12

    val FIRST_YEAR: Int = BsCalendar.FIRST_YEAR
    val LAST_YEAR: Int = BsCalendar.LAST_YEAR
    private val MIN_JDN: Int = NepaliDate.MIN.toJdn()
    private val MAX_JDN: Int = NepaliDate.MAX.toJdn()

    // ------------------------------------------------------------------ grid

    /** The 7 weekdays in display order, starting with [firstDayOfWeek]. */
    fun weekdayOrder(firstDayOfWeek: Int): IntArray = IntArray(7) { (firstDayOfWeek + it) % 7 }

    /**
     * The 6-week grid (42 cells) of a month, starting on [firstDayOfWeek]. Days before the 1st and after the last
     * day belong to the neighbouring months (`inMonth = false`); outside BS 1000–5001 the date is null.
     */
    fun monthCells(year: Int, month: Int, firstDayOfWeek: Int): List<GridCell> {
        val first = NepaliDate.of(year, month, 1)
        val lead = (first.weekday - firstDayOfWeek + 7) % 7
        val startJdn = first.toJdn() - lead
        val length = first.lengthOfMonth()
        return List(DAY_CELLS) { i ->
            val jdn = startJdn + i
            val offset = i - lead
            val date = if (jdn < MIN_JDN || jdn > MAX_JDN) null else NepaliDate.fromJdn(jdn)
            GridCell(date, offset in 0 until length)
        }
    }

    fun weekdayHeaders(s: NepaliDatePickerSettings): List<WeekdayHeader> {
        val short = BsCalendar.weekdayShortNames(s.language)
        val full = BsCalendar.weekdayNames(s.language)
        return weekdayOrder(s.firstDayOfWeek).map { wd -> WeekdayHeader(wd, short[wd], full[wd], wd in s.weekendDays) }
    }

    // ------------------------------------------------------------------ limits

    fun isWithinLimits(date: NepaliDate, s: NepaliDatePickerSettings): Boolean =
        !date.isBefore(s.minDate) && !date.isAfter(s.maxDate)

    /** Whether a date can be chosen: inside the limits and not disabled by the filter. */
    fun isSelectable(date: NepaliDate, s: NepaliDatePickerSettings): Boolean =
        isWithinLimits(date, s) && s.isDateDisabled?.isDisabled(date) != true

    fun clamp(date: NepaliDate, min: NepaliDate, max: NepaliDate): NepaliDate = when {
        date.isBefore(min) -> min
        date.isAfter(max) -> max
        else -> date
    }

    fun clampMonth(ym: YearMonth, s: NepaliDatePickerSettings): YearMonth {
        val lo = YearMonth.of(s.minDate)
        val hi = YearMonth.of(s.maxDate)
        return if (ym < lo) lo else if (ym > hi) hi else ym
    }

    /** The month shown when the picker opens: the value's month, else today's, clamped to the limits. */
    fun initialMonth(value: NepaliDate?, today: NepaliDate, s: NepaliDatePickerSettings): YearMonth =
        YearMonth.of(value ?: clamp(today, s.minDate, s.maxDate))

    // ------------------------------------------------------------------ navigation

    fun yearPageStart(year: Int): Int = FIRST_YEAR + ((year - FIRST_YEAR) / YEARS_PER_PAGE) * YEARS_PER_PAGE

    fun initialNav(ym: YearMonth): NavState = NavState(ViewMode.DAYS, ym, yearPageStart(ym.year))

    /** Shows the days of the month containing [date]. */
    fun showDate(date: NepaliDate): NavState = initialNav(YearMonth.of(date))

    /** Tapping the title: days → months → years → days. */
    fun titleTap(nav: NavState): NavState = when (nav.mode) {
        ViewMode.DAYS -> nav.copy(mode = ViewMode.MONTHS)
        ViewMode.MONTHS -> nav.copy(mode = ViewMode.YEARS, yearPage = yearPageStart(nav.ym.year))
        ViewMode.YEARS -> nav.copy(mode = ViewMode.DAYS)
    }

    fun canPrev(nav: NavState, s: NepaliDatePickerSettings): Boolean = when (nav.mode) {
        ViewMode.DAYS -> nav.ym > YearMonth.of(s.minDate)
        ViewMode.MONTHS -> nav.ym.year > s.minDate.year
        ViewMode.YEARS -> nav.yearPage > s.minDate.year
    }

    fun canNext(nav: NavState, s: NepaliDatePickerSettings): Boolean = when (nav.mode) {
        ViewMode.DAYS -> nav.ym < YearMonth.of(s.maxDate)
        ViewMode.MONTHS -> nav.ym.year < s.maxDate.year
        ViewMode.YEARS -> nav.yearPage + YEARS_PER_PAGE <= s.maxDate.year
    }

    /** Previous month, year or year page; unchanged at the limit. */
    fun prev(nav: NavState, s: NepaliDatePickerSettings): NavState {
        if (!canPrev(nav, s)) return nav
        return when (nav.mode) {
            ViewMode.DAYS -> nav.copy(ym = YearMonth.ofIndex(nav.ym.index - 1))
            ViewMode.MONTHS -> nav.copy(ym = clampMonth(YearMonth(nav.ym.year - 1, nav.ym.month), s))
            ViewMode.YEARS -> nav.copy(yearPage = nav.yearPage - YEARS_PER_PAGE)
        }
    }

    /** Next month, year or year page; unchanged at the limit. */
    fun next(nav: NavState, s: NepaliDatePickerSettings): NavState {
        if (!canNext(nav, s)) return nav
        return when (nav.mode) {
            ViewMode.DAYS -> nav.copy(ym = YearMonth.ofIndex(nav.ym.index + 1))
            ViewMode.MONTHS -> nav.copy(ym = clampMonth(YearMonth(nav.ym.year + 1, nav.ym.month), s))
            ViewMode.YEARS -> nav.copy(yearPage = nav.yearPage + YEARS_PER_PAGE)
        }
    }

    /** A month was chosen in the month chooser: show its days. */
    fun chooseMonth(nav: NavState, month: Int, s: NepaliDatePickerSettings): NavState {
        val ym = clampMonth(YearMonth(nav.ym.year, month), s)
        return NavState(ViewMode.DAYS, ym, yearPageStart(ym.year))
    }

    /** A year was chosen in the year chooser: show its months. */
    fun chooseYear(nav: NavState, year: Int, s: NepaliDatePickerSettings): NavState {
        val ym = clampMonth(YearMonth(year, nav.ym.month), s)
        return NavState(ViewMode.MONTHS, ym, yearPageStart(ym.year))
    }

    // ------------------------------------------------------------------ selection

    /**
     * Range rule (PICKER-SPEC §5): the first tap sets the start; the second sets the end (if it is before the start
     * the two swap); a third tap starts a new range.
     */
    fun tapRange(start: NepaliDate?, end: NepaliDate?, tapped: NepaliDate): Pair<NepaliDate?, NepaliDate?> = when {
        start == null || end != null -> Pair(tapped, null)
        tapped.isBefore(start) -> Pair(tapped, start)
        else -> Pair(start, tapped)
    }

    /** Orders a range given in any order (end may be null). */
    fun normalizeRange(start: NepaliDate?, end: NepaliDate?): Pair<NepaliDate?, NepaliDate?> = when {
        start == null -> Pair(end, null)
        end != null && end.isBefore(start) -> Pair(end, start)
        else -> Pair(start, end)
    }

    // ------------------------------------------------------------------ keyboard

    /** Moves the focused day; the result is clamped to the limits and to BS 1000–5001. */
    fun move(date: NepaliDate, move: Move, s: NepaliDatePickerSettings): NepaliDate {
        val col = (date.weekday - s.firstDayOfWeek + 7) % 7
        val target = when (move) {
            Move.PREV_DAY -> plusDaysSafe(date, -1)
            Move.NEXT_DAY -> plusDaysSafe(date, 1)
            Move.PREV_WEEK -> plusDaysSafe(date, -7)
            Move.NEXT_WEEK -> plusDaysSafe(date, 7)
            Move.PREV_MONTH -> plusMonthsSafe(date, -1)
            Move.NEXT_MONTH -> plusMonthsSafe(date, 1)
            Move.PREV_YEAR -> plusMonthsSafe(date, -12)
            Move.NEXT_YEAR -> plusMonthsSafe(date, 12)
            Move.WEEK_START -> plusDaysSafe(date, -col)
            Move.WEEK_END -> plusDaysSafe(date, 6 - col)
        }
        return clamp(target, s.minDate, s.maxDate)
    }

    fun plusDaysSafe(date: NepaliDate, days: Int): NepaliDate {
        val jdn = (date.toJdn().toLong() + days).coerceIn(MIN_JDN.toLong(), MAX_JDN.toLong())
        return NepaliDate.fromJdn(jdn.toInt())
    }

    fun plusMonthsSafe(date: NepaliDate, months: Int): NepaliDate {
        val target = YearMonth.of(date).index + months
        return when {
            target < YearMonth.of(NepaliDate.MIN).index -> NepaliDate.MIN
            target > YearMonth.of(NepaliDate.MAX).index -> NepaliDate.MAX
            else -> date.plusMonths(months)
        }
    }

    // ------------------------------------------------------------------ text

    /** Writes the digits of [text] as the settings ask (Devanagari or ASCII). */
    fun digits(text: String, s: NepaliDatePickerSettings): String =
        if (s.useDevanagariDigits) BsCalendar.toDevanagari(text) else BsCalendar.toAsciiDigits(text)

    fun number(n: Int, s: NepaliDatePickerSettings): String = digits(n.toString(), s)

    /** Formats with the library pattern in the settings' language and digits. */
    fun format(date: NepaliDate, pattern: String, s: NepaliDatePickerSettings): String =
        digits(date.format(pattern, s.language), s)

    fun formatValue(date: NepaliDate?, s: NepaliDatePickerSettings): String =
        if (date == null) "" else format(date, s.displayFormat, s)

    /** A range as "start – end", or "start –" while the end is missing, or "". */
    fun formatRange(start: NepaliDate?, end: NepaliDate?, s: NepaliDatePickerSettings): String = when {
        start == null -> ""
        end == null -> format(start, s.displayFormat, s) + " –"
        else -> format(start, s.displayFormat, s) + " – " + format(end, s.displayFormat, s)
    }

    /** Accessible name of a day, e.g. "Monday, 1 Baisakh 2082" / "सोमबार, १ वैशाख २०८२". */
    fun dayLabel(date: NepaliDate, s: NepaliDatePickerSettings): String = format(date, "EEEE, d MMMM yyyy", s)

    fun monthTitle(ym: YearMonth, s: NepaliDatePickerSettings): String =
        BsCalendar.monthNames(s.language)[ym.month - 1] + " " + number(ym.year, s)

    /** The title for the current mode: "Baisakh 2082", "2082" or "2080–2091". */
    fun title(nav: NavState, s: NepaliDatePickerSettings): String = when (nav.mode) {
        ViewMode.DAYS -> monthTitle(nav.ym, s)
        ViewMode.MONTHS -> number(nav.ym.year, s)
        ViewMode.YEARS -> number(nav.yearPage, s) + "–" + number(minOf(nav.yearPage + YEARS_PER_PAGE - 1, LAST_YEAR), s)
    }

    private val AD_MONTHS = arrayOf(
        arrayOf("Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec"),
        arrayOf("जनवरी", "फेब्रुअरी", "मार्च", "अप्रिल", "मे", "जुन", "जुलाई", "अगस्ट", "सेप्टेम्बर", "अक्टोबर", "नोभेम्बर", "डिसेम्बर"),
        arrayOf("जनवरी", "फ़रवरी", "मार्च", "अप्रैल", "मई", "जून", "जुलाई", "अगस्त", "सितंबर", "अक्टूबर", "नवंबर", "दिसंबर"),
    )

    private fun langIndex(language: String): Int = when (language) {
        "en" -> 0
        "ne" -> 1
        else -> 2
    }

    /** The AD months a BS month spans, e.g. "Apr–May 2025", or "Dec 2025–Jan 2026" across a year end. */
    fun adSubtitle(ym: YearMonth, s: NepaliDatePickerSettings): String {
        val first = NepaliDate.of(ym.year, ym.month, 1)
        val a = first.toAd()
        val b = first.lastDayOfMonth().toAd()
        val names = AD_MONTHS[langIndex(s.language)]
        val text = when {
            a.year != b.year -> "${names[a.month - 1]} ${a.year}–${names[b.month - 1]} ${b.year}"
            a.month != b.month -> "${names[a.month - 1]}–${names[b.month - 1]} ${a.year}"
            else -> "${names[a.month - 1]} ${a.year}"
        }
        return digits(text, s)
    }

    // ------------------------------------------------------------------ models

    /** The 42 day cells of a month with everything needed to draw and announce them. */
    fun dayCells(
        ym: YearMonth,
        s: NepaliDatePickerSettings,
        mode: SelectionMode,
        value: NepaliDate?,
        start: NepaliDate?,
        end: NepaliDate?,
        today: NepaliDate,
        strings: PickerStrings,
    ): List<DayCellModel> {
        val complete = mode == SelectionMode.RANGE && start != null && end != null && start != end
        return monthCells(ym.year, ym.month, s.firstDayOfWeek).map { cell ->
            val d = cell.date
            if (d == null || (!cell.inMonth && !s.showOtherMonths)) {
                DayCellModel.HIDDEN
            } else {
                val isStart = mode == SelectionMode.RANGE && d == start
                val isEnd = mode == SelectionMode.RANGE && end != null && d == end
                val selected = if (mode == SelectionMode.SINGLE) d == value else (isStart || isEnd)
                val inRange = complete && d.isAfter(start!!) && d.isBefore(end!!)
                val isToday = d == today
                val deco = s.dayDecorator?.decorate(d)
                val label = StringBuilder(dayLabel(d, s))
                if (isToday) label.append(", ").append(strings.todayMarker)
                if (isStart) label.append(", ").append(strings.rangeStart)
                if (isEnd) label.append(", ").append(strings.rangeEnd)
                deco?.label?.let { label.append(", ").append(it) }
                deco?.tooltip?.let { label.append(", ").append(it) }
                DayCellModel(
                    date = d,
                    inMonth = cell.inMonth,
                    visible = true,
                    enabled = isSelectable(d, s),
                    isToday = isToday,
                    isSelected = selected,
                    isRangeStart = complete && isStart,
                    isRangeEnd = complete && isEnd,
                    isInRange = inRange,
                    isWeekend = d.weekday in s.weekendDays,
                    text = number(d.day, s),
                    adText = if (s.showAdDates) number(d.toAd().day, s) else null,
                    decoration = deco,
                    label = label.toString(),
                )
            }
        }
    }

    /** The 12 months of [year] for the month chooser. */
    fun monthChoices(year: Int, s: NepaliDatePickerSettings, selected: NepaliDate?, today: NepaliDate): List<ChoiceCellModel> {
        val names = BsCalendar.monthNames(s.language)
        val lo = YearMonth.of(s.minDate)
        val hi = YearMonth.of(s.maxDate)
        return List(CHOICE_CELLS) { i ->
            val ym = YearMonth(year, i + 1)
            ChoiceCellModel(
                value = i + 1,
                text = names[i],
                label = names[i] + " " + number(year, s),
                visible = true,
                enabled = ym >= lo && ym <= hi,
                isSelected = selected != null && ym.contains(selected),
                isCurrent = ym.contains(today),
            )
        }
    }

    /** The 12 years of the page starting at [pageStart] for the year chooser (years after 5001 are hidden). */
    fun yearChoices(pageStart: Int, s: NepaliDatePickerSettings, selected: NepaliDate?, today: NepaliDate): List<ChoiceCellModel> =
        List(CHOICE_CELLS) { i ->
            val y = pageStart + i
            val visible = y in FIRST_YEAR..LAST_YEAR
            ChoiceCellModel(
                value = y,
                text = number(y, s),
                label = number(y, s),
                visible = visible,
                enabled = visible && y >= s.minDate.year && y <= s.maxDate.year,
                isSelected = selected != null && selected.year == y,
                isCurrent = today.year == y,
            )
        }

    // ------------------------------------------------------------------ typed input

    /**
     * Reads a typed date: `yyyy-MM-dd`, `yyyy/MM/dd`, `yyyy.MM.dd` (1- or 2-digit month and day, ASCII or
     * Devanagari digits), or a day, a month name and a year in any order in English, Nepali or Hindi
     * ("15 Baisakh 2082", "Baisakh 15, 2082", "१५ वैशाख २०८२, मङ्गलबार"). Returns null for blank or invalid text.
     */
    fun parseInput(text: String): NepaliDate? {
        val t = text.trim()
        if (t.isEmpty()) return null
        try {
            return NepaliDate.parse(t)
        } catch (e: IllegalArgumentException) {
            // not ISO: try a month name below
        }
        return parseWithMonthName(t)
    }

    private val RANGE_SEPARATORS = listOf("–", "—", " - ", " to ", " देखि ", " से ", "~")

    /**
     * Reads a typed range "start – end" (also "-", "to", "~", "देखि", "से" between two dates). A missing end
     * ("2082-01-01 –" or a single date) gives a null end; an end before the start is swapped.
     */
    fun parseRangeInput(text: String): Pair<NepaliDate, NepaliDate?>? {
        val t = text.trim()
        if (t.isEmpty()) return null
        for (sep in RANGE_SEPARATORS) {
            val idx = t.indexOf(sep)
            if (idx > 0) {
                val a = parseInput(t.substring(0, idx)) ?: return null
                val rest = t.substring(idx + sep.length)
                if (rest.isBlank()) return Pair(a, null)
                val b = parseInput(rest) ?: return null
                return if (b.isBefore(a)) Pair(b, a) else Pair(a, b)
            }
        }
        val single = parseInput(t) ?: return null
        return Pair(single, null)
    }

    private val MONTH_ALIASES: Array<Array<String>> = arrayOf(
        arrayOf("baishakh", "baisakh", "vaisakh", "vaishakh", "baisak", "बैशाख", "वैशाख"),
        arrayOf("jestha", "jeth", "jyeshtha", "jeshtha", "जेष्ठ", "ज्येष्ठ"),
        arrayOf("asar", "ashar", "asadh", "ashadh", "aasar", "आषाढ", "असाढ"),
        arrayOf("shrawan", "shravan", "srawan", "saun", "sawan", "श्रावण", "सावन"),
        arrayOf("bhadra", "bhadau", "bhadrapad", "भाद्र", "भाद्रपद"),
        arrayOf("asoj", "ashoj", "ashwin", "aswin", "आश्विन", "असौज"),
        arrayOf("kartik", "kattik", "kartika", "कार्तिक", "कात्तिक"),
        arrayOf("mangsir", "mangshir", "marga", "मङ्सिर", "मार्गशीर्ष"),
        arrayOf("poush", "paush", "push", "pus", "pausha", "पौष", "पूस"),
        arrayOf("magh", "magha"),
        arrayOf("falgun", "phalgun", "fagun", "phagun", "फाल्गुन"),
        arrayOf("chaitra", "chait", "chaita", "चैत्र"),
    )

    private val FILLER_WORDS = setOf("bs", "b", "s", "vs", "v", "गते", "साल", "वि", "सं")

    private val MONTH_LOOKUP: Map<String, Int> by lazy {
        val map = HashMap<String, Int>()
        for (lang in arrayOf("en", "ne", "hi")) {
            BsCalendar.monthNames(lang).forEachIndexed { i, name -> map[name.lowercase(Locale.ROOT)] = i + 1 }
        }
        MONTH_ALIASES.forEachIndexed { i, names -> names.forEach { map[it.lowercase(Locale.ROOT)] = i + 1 } }
        map
    }

    private val WEEKDAY_WORDS: Set<String> by lazy {
        val set = HashSet<String>()
        for (lang in arrayOf("en", "ne", "hi")) {
            BsCalendar.weekdayNames(lang).forEach { set.add(it.lowercase(Locale.ROOT)) }
            BsCalendar.weekdayShortNames(lang).forEach { set.add(it.lowercase(Locale.ROOT)) }
        }
        set
    }

    private fun isWordChar(c: Char): Boolean =
        c.isLetter() || c.category == CharCategory.NON_SPACING_MARK ||
            c.category == CharCategory.COMBINING_SPACING_MARK || c == '‌' || c == '‍'

    private fun parseWithMonthName(text: String): NepaliDate? {
        val s = BsCalendar.toAsciiDigits(text)
        var month = 0
        val numbers = ArrayList<String>()
        var i = 0
        while (i < s.length) {
            val c = s[i]
            if (c in '0'..'9') {
                val st = i
                while (i < s.length && s[i] in '0'..'9') i++
                numbers.add(s.substring(st, i))
            } else if (isWordChar(c)) {
                val st = i
                while (i < s.length && isWordChar(s[i])) i++
                val word = s.substring(st, i).filter { it != '‌' && it != '‍' }.lowercase(Locale.ROOT)
                val m = MONTH_LOOKUP[word] ?: 0
                if (m != 0) {
                    if (month != 0 && month != m) return null
                    month = m
                } else if (word !in WEEKDAY_WORDS && word !in FILLER_WORDS) {
                    return null
                }
            } else {
                i++
            }
        }
        if (month == 0 || numbers.size != 2) return null
        val years = numbers.filter { it.length == 4 }
        val days = numbers.filter { it.length in 1..2 }
        if (years.size != 1 || days.size != 1) return null
        val y = years[0].toInt()
        val d = days[0].toInt()
        return if (NepaliDate.isValid(y, month, d)) NepaliDate.of(y, month, d) else null
    }
}
