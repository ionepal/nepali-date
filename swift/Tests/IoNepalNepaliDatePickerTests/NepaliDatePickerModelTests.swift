// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).
//
// Tests of the picker's calendar logic (no user interface, so they run on every platform, Linux included).

import Foundation
import XCTest
import IoNepalNepaliDate
import IoNepalNepaliDatePicker

final class NepaliDatePickerModelTests: XCTestCase {
    /// A fixed "today" so that the tests do not depend on the clock: 15 Baisakh 2082 (a Monday).
    private let fixedToday = bs(2082, 1, 15)

    private func model(_ configuration: NepaliDatePickerConfiguration = NepaliDatePickerConfiguration(),
                       mode: NepaliDatePickerMode = .single,
                       value: NepaliDate? = nil,
                       rangeStart: NepaliDate? = nil,
                       rangeEnd: NepaliDate? = nil,
                       year: Int? = nil,
                       month: Int? = nil) -> NepaliDatePickerModel {
        return NepaliDatePickerModel(configuration: configuration, mode: mode, value: value,
                                     rangeStart: rangeStart, rangeEnd: rangeEnd, today: fixedToday,
                                     displayedYear: year, displayedMonth: month)
    }

    private func english() -> NepaliDatePickerConfiguration {
        return NepaliDatePickerConfiguration(language: .en)
    }

    // MARK: - Grid

    func testGridOfBaisakh2082WithEachFirstDayOfWeek() {
        let newYear = bs(2082, 1, 1)
        XCTAssertEqual(newYear.weekday, 1, "2082 Baisakh starts on Monday")
        for firstDay in 0..<7 {
            var configuration = english()
            configuration.firstDayOfWeek = firstDay
            let m = model(configuration, year: 2082, month: 1)
            let weeks = m.weeks
            XCTAssertEqual(weeks.count, 6, "always 6 weeks")
            for week in weeks { XCTAssertEqual(week.count, 7) }

            // the headers start with firstDayOfWeek
            XCTAssertEqual(m.weekdayHeaders.map { $0.weekday }, (0..<7).map { (firstDay + $0) % 7 })
            XCTAssertEqual(m.weekdayHeaders[0].shortName, BsCalendar.weekdayShortNames(.en)[firstDay])

            // 1 Baisakh is in the first week, in the Monday column
            let column = (1 - firstDay + 7) % 7
            XCTAssertEqual(weeks[0][column]?.date, newYear, "firstDayOfWeek \(firstDay)")
            XCTAssertEqual(weeks[0][column]?.isInDisplayedMonth, true)

            // every column holds one weekday, and the days run on without gaps
            var previous: NepaliDate? = nil
            var inMonth = 0
            for week in weeks {
                for (c, cell) in week.enumerated() {
                    guard let day = cell else { XCTFail("no hidden cells in 2082 with showOtherMonths"); continue }
                    XCTAssertEqual(day.date.weekday, (firstDay + c) % 7)
                    if let p = previous { XCTAssertEqual(p.daysUntil(day.date), 1) }
                    previous = day.date
                    if day.isInDisplayedMonth { inMonth += 1 }
                }
            }
            XCTAssertEqual(inMonth, 31, "Baisakh 2082 has 31 days")
        }
    }

    func testGridMatchesLibraryMonthGrid() throws {
        // with Sunday first, the days of the month sit where NepaliDate.monthGrid puts them
        for (year, month) in [(2082, 1), (2082, 9), (2082, 12), (2083, 1), (2000, 6), (1000, 1), (5001, 12)] {
            let m = model(english(), year: year, month: month)
            let library = try NepaliDate.monthGrid(year: year, month: month)
            let ours = m.weeks
            for (r, week) in library.enumerated() {
                for (c, date) in week.enumerated() {
                    guard let date = date else { continue }
                    XCTAssertEqual(ours[r][c]?.date, date, "\(year)-\(month) row \(r) column \(c)")
                }
            }
        }
    }

    func testOtherMonthsHiddenOrShown() {
        var configuration = english()
        let shown = model(configuration, year: 2082, month: 1).weeks
        XCTAssertEqual(shown[0][0]?.date, bs(2081, 12, 31))
        XCTAssertEqual(shown[0][0]?.isInDisplayedMonth, false)

        configuration.showOtherMonths = false
        let hidden = model(configuration, year: 2082, month: 1).weeks
        XCTAssertNil(hidden[0][0])
        XCTAssertEqual(hidden[0][1]?.date, bs(2082, 1, 1))
        XCTAssertEqual(hidden.joined().compactMap { $0 }.count, 31)
    }

    func testGridAtTheLibraryLimits() {
        // 1 Baisakh 1000 is a Thursday: the four cells before it are outside the library and stay empty
        let first = model(english(), year: 1000, month: 1)
        XCTAssertEqual(first.weeks[0].prefix(4).compactMap { $0 }.count, 0)
        XCTAssertEqual(first.weeks[0][4]?.date, NepaliDate.min)
        XCTAssertFalse(first.canShowPreviousMonth)
        XCTAssertFalse(first.canShowPreviousYear)

        let last = model(english(), year: 5001, month: 12)
        XCTAssertFalse(last.canShowNextMonth)
        XCTAssertFalse(last.canShowNextYear)
        let cells = last.weeks.joined().compactMap { $0 }
        XCTAssertEqual(cells.last?.date, NepaliDate.max)
        var moved = last
        XCTAssertFalse(moved.showNextMonth())
        XCTAssertEqual(moved.displayedYear, 5001)
        XCTAssertEqual(moved.displayedMonth, 12)
    }

    func testFirstDayOfWeekIsNormalised() {
        var configuration = english()
        configuration.firstDayOfWeek = -1
        XCTAssertEqual(model(configuration).firstWeekday, 6)
        configuration.firstDayOfWeek = 8
        XCTAssertEqual(model(configuration).firstWeekday, 1)
    }

    // MARK: - Navigation

    func testNavigationAcrossYearEnds() {
        var m = model(english(), year: 2082, month: 12)
        XCTAssertEqual(m.title, "Chaitra 2082")
        XCTAssertTrue(m.showNextMonth())
        XCTAssertEqual(m.displayedYear, 2083)
        XCTAssertEqual(m.displayedMonth, 1)
        XCTAssertEqual(m.title, "Baisakh 2083")
        XCTAssertTrue(m.showPreviousMonth())
        XCTAssertEqual(m.title, "Chaitra 2082")
        XCTAssertTrue(m.showNextYear())
        XCTAssertEqual(m.title, "Chaitra 2083")
        XCTAssertTrue(m.showPreviousYear())
        XCTAssertTrue(m.showPreviousYear())
        XCTAssertEqual(m.title, "Chaitra 2081")
        XCTAssertTrue(m.showMonth(year: 2090, month: 6))
        XCTAssertEqual(m.title, "Asoj 2090")
        XCTAssertFalse(m.showMonth(year: 2090, month: 6), "same month: nothing changes")
    }

    func testOpeningMonth() {
        XCTAssertEqual(model().displayedMonthIndex, 2082 * 12, "today's month when there is no value")
        let withValue = model(value: bs(2079, 7, 3))
        XCTAssertEqual(withValue.displayedYear, 2079)
        XCTAssertEqual(withValue.displayedMonth, 7)
        let withRange = model(mode: .range, rangeStart: bs(2080, 2, 1), rangeEnd: bs(2080, 4, 1))
        XCTAssertEqual(withRange.displayedYear, 2080)
        XCTAssertEqual(withRange.displayedMonth, 2)
    }

    // MARK: - Limits

    func testMinMaxLimits() {
        var configuration = english()
        configuration.minDate = bs(2082, 1, 10)
        configuration.maxDate = bs(2082, 3, 20)
        // today (15 Baisakh) is inside: the calendar opens on Baisakh
        var m = model(configuration)
        XCTAssertEqual(m.displayedMonth, 1)
        XCTAssertFalse(m.canShowPreviousMonth)
        XCTAssertTrue(m.canShowNextMonth)
        XCTAssertFalse(m.canShowPreviousYear)
        XCTAssertFalse(m.canShowNextYear)
        XCTAssertEqual(m.availableYears, 2082...2082)

        // navigation stops at the limits
        XCTAssertFalse(m.showPreviousMonth())
        m.showMonth(year: 2090, month: 1)
        XCTAssertEqual(m.displayedMonthIndex, 2082 * 12 + 2)
        XCTAssertFalse(m.canShowNextMonth)
        m.showMonth(year: 2070, month: 1)
        XCTAssertEqual(m.displayedMonthIndex, 2082 * 12)
        XCTAssertTrue(m.isMonthAvailable(year: 2082, month: 3))
        XCTAssertFalse(m.isMonthAvailable(year: 2082, month: 4))
        XCTAssertFalse(m.isMonthAvailable(year: 2081, month: 12))

        // days outside cannot be chosen
        XCTAssertTrue(m.day(for: bs(2082, 1, 9)).isDisabled)
        XCTAssertFalse(m.select(bs(2082, 1, 9)))
        XCTAssertNil(m.value)
        XCTAssertTrue(m.select(bs(2082, 1, 10)))
        XCTAssertEqual(m.value, bs(2082, 1, 10))
        XCTAssertFalse(m.select(bs(2082, 3, 21)))
        XCTAssertTrue(m.select(bs(2082, 3, 20)))
        XCTAssertEqual(m.displayedMonth, 3, "choosing a day shows its month")

        // a today outside the limits opens on the nearest allowed month
        configuration.minDate = bs(2085, 5, 5)
        configuration.maxDate = bs(2086, 1, 1)
        let later = model(configuration)
        XCTAssertEqual(later.displayedYear, 2085)
        XCTAssertEqual(later.displayedMonth, 5)
        XCTAssertEqual(later.openingDate, bs(2085, 5, 5))

        // limits given the wrong way round are swapped
        configuration.minDate = bs(2082, 3, 20)
        configuration.maxDate = bs(2082, 1, 10)
        let swapped = model(configuration)
        XCTAssertEqual(swapped.minimumDate, bs(2082, 1, 10))
        XCTAssertEqual(swapped.maximumDate, bs(2082, 3, 20))

        // no limits: the library's range
        XCTAssertEqual(model().minimumDate, NepaliDate.min)
        XCTAssertEqual(model().maximumDate, NepaliDate.max)
    }

    func testDisabledDays() {
        var configuration = english()
        configuration.isDateDisabled = { $0.weekday == 6 } // no Saturdays
        var m = model(configuration, year: 2082, month: 1)
        let saturday = bs(2082, 1, 6)
        XCTAssertEqual(saturday.weekday, 6)
        XCTAssertTrue(m.isDisabled(saturday))
        XCTAssertFalse(m.isSelectable(saturday))
        XCTAssertFalse(m.select(saturday))
        XCTAssertNil(m.value)
        let cell = m.day(for: saturday)
        XCTAssertTrue(cell.isDisabled)
        XCTAssertEqual(cell.accessibilityLabel, "Saturday, 6 Baisakh 2082, unavailable")
        XCTAssertTrue(m.select(bs(2082, 1, 7)))
        XCTAssertEqual(m.value, bs(2082, 1, 7))
    }

    func testDisabledAndReadOnlyPickers() {
        var configuration = english()
        configuration.readOnly = true
        var readOnly = model(configuration, value: bs(2082, 1, 3))
        XCTAssertFalse(readOnly.select(bs(2082, 1, 4)))
        XCTAssertFalse(readOnly.clear())
        XCTAssertEqual(readOnly.value, bs(2082, 1, 3))
        XCTAssertTrue(readOnly.showNextMonth(), "a read-only picker can still be browsed")
        XCTAssertEqual(readOnly.commitInput("2082-02-02"), .date(bs(2082, 2, 2)))
        XCTAssertEqual(readOnly.value, bs(2082, 1, 3), "typed text does not change a read-only picker")

        configuration.readOnly = false
        configuration.disabled = true
        var disabled = model(configuration)
        XCTAssertFalse(disabled.select(bs(2082, 1, 4)))
        XCTAssertFalse(disabled.selectToday())
        XCTAssertNil(disabled.value)
    }

    // MARK: - Selection

    func testSingleSelectionAndOtherMonthDays() {
        var m = model(english(), year: 2082, month: 1)
        XCTAssertTrue(m.select(bs(2082, 1, 5)))
        XCTAssertEqual(m.value, bs(2082, 1, 5))
        XCTAssertTrue(m.day(for: bs(2082, 1, 5)).isSelected)
        XCTAssertFalse(m.day(for: bs(2082, 1, 6)).isSelected)
        // a day of the previous month shown in the grid: selected, and its month is shown
        XCTAssertTrue(m.select(bs(2081, 12, 31)))
        XCTAssertEqual(m.displayedYear, 2081)
        XCTAssertEqual(m.displayedMonth, 12)
        XCTAssertEqual(m.displayText, "31 Chaitra 2081")
    }

    func testRangeSelectionOrder() {
        var m = model(english(), mode: .range, year: 2082, month: 1)
        XCTAssertNil(m.displayText)
        XCTAssertEqual(m.placeholder, "Select dates")

        // first tap: the start
        XCTAssertTrue(m.select(bs(2082, 1, 10)))
        XCTAssertEqual(m.rangeStart, bs(2082, 1, 10))
        XCTAssertNil(m.rangeEnd)
        XCTAssertEqual(m.displayText, "10 Baisakh 2082 – ")

        // second tap earlier than the start: the two swap
        XCTAssertTrue(m.select(bs(2082, 1, 5)))
        XCTAssertEqual(m.rangeStart, bs(2082, 1, 5))
        XCTAssertEqual(m.rangeEnd, bs(2082, 1, 10))
        XCTAssertEqual(m.displayText, "5 Baisakh 2082 – 10 Baisakh 2082")

        let start = m.day(for: bs(2082, 1, 5))
        XCTAssertTrue(start.isRangeStart)
        XCTAssertTrue(start.isSelected)
        XCTAssertFalse(start.isInRange)
        let inside = m.day(for: bs(2082, 1, 7))
        XCTAssertTrue(inside.isInRange)
        XCTAssertFalse(inside.isSelected)
        XCTAssertEqual(inside.accessibilityLabel, "Sunday, 7 Baisakh 2082, in range")
        let end = m.day(for: bs(2082, 1, 10))
        XCTAssertTrue(end.isRangeEnd)
        XCTAssertEqual(end.accessibilityLabel, "Wednesday, 10 Baisakh 2082, end of range")
        XCTAssertFalse(m.day(for: bs(2082, 1, 11)).isInRange)

        // third tap: a new range
        XCTAssertTrue(m.select(bs(2082, 1, 20)))
        XCTAssertEqual(m.rangeStart, bs(2082, 1, 20))
        XCTAssertNil(m.rangeEnd)
        XCTAssertFalse(m.day(for: bs(2082, 1, 7)).isInRange)

        // second tap later than the start: the end
        XCTAssertTrue(m.select(bs(2082, 2, 3)))
        XCTAssertEqual(m.rangeStart, bs(2082, 1, 20))
        XCTAssertEqual(m.rangeEnd, bs(2082, 2, 3))

        // the same day twice: a one-day range
        XCTAssertTrue(m.select(bs(2082, 3, 1)))
        XCTAssertTrue(m.select(bs(2082, 3, 1)))
        XCTAssertEqual(m.rangeStart, bs(2082, 3, 1))
        XCTAssertEqual(m.rangeEnd, bs(2082, 3, 1))

        // a range given the wrong way round is put in order
        let given = model(mode: .range, rangeStart: bs(2082, 5, 9), rangeEnd: bs(2082, 5, 2))
        XCTAssertEqual(given.rangeStart, bs(2082, 5, 2))
        XCTAssertEqual(given.rangeEnd, bs(2082, 5, 9))

        // a disabled day is refused in range mode too
        var limited = english()
        limited.maxDate = bs(2082, 1, 31)
        var r = model(limited, mode: .range, year: 2082, month: 1)
        XCTAssertTrue(r.select(bs(2082, 1, 10)))
        XCTAssertFalse(r.select(bs(2082, 2, 1)))
        XCTAssertNil(r.rangeEnd)
    }

    func testTodayAndClear() {
        var configuration = english()
        configuration.showClearButton = true
        var m = model(configuration, year: 2082, month: 6)
        XCTAssertTrue(m.selectToday())
        XCTAssertEqual(m.value, fixedToday)
        XCTAssertEqual(m.displayedMonth, 1)
        XCTAssertTrue(m.day(for: fixedToday).isToday)
        XCTAssertEqual(m.day(for: fixedToday).accessibilityLabel, "Monday, 15 Baisakh 2082, today, selected")
        XCTAssertTrue(m.clear())
        XCTAssertNil(m.value)
        XCTAssertFalse(m.clear(), "nothing left to clear")

        // today outside the limits: only its nearest month is shown
        configuration.minDate = bs(2083, 1, 1)
        var later = model(configuration, year: 2083, month: 8)
        XCTAssertFalse(later.selectToday())
        XCTAssertNil(later.value)
        XCTAssertEqual(later.displayedMonthIndex, 2083 * 12)
    }

    // MARK: - Typed input

    func testTypedInputParsing() {
        let m = model(english())
        XCTAssertEqual(m.parseInput("2082-01-15"), .date(bs(2082, 1, 15)))
        XCTAssertEqual(m.parseInput("2082/01/15"), .date(bs(2082, 1, 15)))
        XCTAssertEqual(m.parseInput("2082.1.5"), .date(bs(2082, 1, 5)))
        XCTAssertEqual(m.parseInput("  2082-1-5 "), .date(bs(2082, 1, 5)))
        XCTAssertEqual(m.parseInput("२०८२-०१-१५"), .date(bs(2082, 1, 15)))
        XCTAssertEqual(m.parseInput("२०८२/१/५"), .date(bs(2082, 1, 5)))
        XCTAssertEqual(m.parseInput(""), .empty)
        XCTAssertEqual(m.parseInput("   "), .empty)
        XCTAssertEqual(m.parseInput("2082-13-01"), .invalid)
        XCTAssertEqual(m.parseInput("2082-01-32"), .invalid, "Baisakh 2082 has 31 days")
        XCTAssertEqual(m.parseInput("2082-01/15"), .invalid, "mixed separators")
        XCTAssertEqual(m.parseInput("15-01-2082"), .invalid)
        XCTAssertEqual(m.parseInput("1 Baisakh 2082"), .invalid)
        XCTAssertEqual(m.parseInput("abc"), .invalid)

        var configuration = english()
        configuration.minDate = bs(2082, 1, 1)
        configuration.maxDate = bs(2082, 12, 30)
        configuration.isDateDisabled = { $0.day == 13 }
        let limited = model(configuration)
        XCTAssertEqual(limited.parseInput("2081-12-30"), .outOfLimits(bs(2081, 12, 30)))
        XCTAssertEqual(limited.parseInput("2083-01-01"), .outOfLimits(bs(2083, 1, 1)))
        XCTAssertEqual(limited.parseInput("2082-04-13"), .unavailable(bs(2082, 4, 13)))
        XCTAssertEqual(limited.parseInput("2082-04-14"), .date(bs(2082, 4, 14)))
    }

    func testCommitInput() {
        var m = model(english(), value: bs(2082, 1, 1))
        XCTAssertEqual(m.commitInput("2082-07-09"), .date(bs(2082, 7, 9)))
        XCTAssertEqual(m.value, bs(2082, 7, 9))
        XCTAssertEqual(m.displayedMonth, 7, "the typed date's month is shown")
        XCTAssertEqual(m.commitInput("nonsense"), .invalid)
        XCTAssertEqual(m.value, bs(2082, 7, 9), "invalid text changes nothing")
        XCTAssertEqual(m.commitInput(""), .empty)
        XCTAssertNil(m.value, "empty text clears the value")

        var range = model(english(), mode: .range)
        XCTAssertEqual(range.commitInput("2082-07-09"), .date(bs(2082, 7, 9)))
        XCTAssertNil(range.rangeStart, "typed input applies to single mode only")
    }

    // MARK: - Language and digits

    func testLanguageAndDigits() {
        let ne = model(year: 2082, month: 1) // default language: Nepali, Devanagari digits
        XCTAssertEqual(ne.configuration.language, .ne)
        XCTAssertTrue(ne.usesDevanagariDigits)
        XCTAssertEqual(ne.title, "वैशाख २०८२")
        XCTAssertEqual(ne.weekdayHeaders[0].shortName, "आइत")
        XCTAssertEqual(ne.weekdayHeaders[0].name, "आइतबार")
        XCTAssertEqual(ne.day(for: bs(2082, 1, 1)).text, "१")
        XCTAssertEqual(ne.accessibilityLabel(for: bs(2082, 1, 1)), "सोमबार, १ वैशाख २०८२")
        XCTAssertEqual(ne.number(2082), "२०८२")
        XCTAssertEqual(ne.strings.today, "आज")
        XCTAssertEqual(ne.placeholder, "मिति छान्नुहोस्")

        let en = model(english(), year: 2082, month: 1)
        XCTAssertFalse(en.usesDevanagariDigits)
        XCTAssertEqual(en.title, "Baisakh 2082")
        XCTAssertEqual(en.weekdayHeaders[1].shortName, "Mon")
        XCTAssertEqual(en.day(for: bs(2082, 1, 1)).text, "1")
        XCTAssertEqual(en.accessibilityLabel(for: bs(2082, 1, 1)), "Monday, 1 Baisakh 2082")
        XCTAssertEqual(en.strings.today, "Today")
        XCTAssertEqual(en.strings.clear, "Clear")
        XCTAssertEqual(en.placeholder, "Select date")

        let hi = model(NepaliDatePickerConfiguration(language: .hi), year: 2082, month: 7)
        XCTAssertEqual(hi.title, "कार्तिक २०८२")
        XCTAssertEqual(hi.weekdayHeaders[0].shortName, "रवि")
        XCTAssertEqual(hi.accessibilityLabel(for: bs(2082, 1, 1)), "सोमवार, १ वैशाख २०८२")
        XCTAssertEqual(hi.strings.ok, "ठीक है")
        XCTAssertEqual(hi.placeholder, "तिथि चुनें")

        // digits chosen apart from the language
        let neAscii = model(NepaliDatePickerConfiguration(language: .ne, devanagariDigits: false), year: 2082, month: 1)
        XCTAssertEqual(neAscii.title, "वैशाख 2082")
        XCTAssertEqual(neAscii.accessibilityLabel(for: bs(2082, 1, 1)), "सोमबार, 1 वैशाख 2082")
        let enDevanagari = model(NepaliDatePickerConfiguration(language: .en, devanagariDigits: true), year: 2082, month: 1)
        XCTAssertEqual(enDevanagari.title, "Baisakh २०८२")
        XCTAssertEqual(enDevanagari.day(for: bs(2082, 1, 12)).text, "१२")
    }

    func testDisplayFormatAndPlaceholder() {
        let value = bs(2082, 1, 1)
        XCTAssertEqual(model(value: value).displayText, "१ वैशाख २०८२")
        XCTAssertEqual(model(english(), value: value).displayText, "1 Baisakh 2082")
        XCTAssertEqual(model(NepaliDatePickerConfiguration(displayFormat: "yyyy-MM-dd"), value: value).displayText,
                       "२०८२-०१-०१")
        XCTAssertEqual(model(NepaliDatePickerConfiguration(language: .en, displayFormat: "EEE, d MMM"),
                             value: value).displayText,
                       "1 Baisakh 2082", "an invalid pattern falls back to d MMMM yyyy")
        XCTAssertEqual(model(NepaliDatePickerConfiguration(placeholder: "Date of birth")).placeholder, "Date of birth")
        XCTAssertNil(model().displayText)

        var strings = NepaliDatePickerStrings.forLanguage(.en)
        strings.today = "Now"
        XCTAssertEqual(model(NepaliDatePickerConfiguration(language: .en, strings: strings)).strings.today, "Now")
    }

    func testAdDates() {
        var configuration = english()
        XCTAssertNil(model(configuration, year: 2082, month: 1).adTitle)
        XCTAssertNil(model(configuration, year: 2082, month: 1).day(for: bs(2082, 1, 1)).adText)

        configuration.showAdDates = true
        let baisakh = model(configuration, year: 2082, month: 1)
        XCTAssertEqual(baisakh.adTitle, "Apr–May 2025")
        XCTAssertEqual(baisakh.day(for: bs(2082, 1, 1)).adText, "14")
        XCTAssertEqual(model(configuration, year: 2082, month: 9).adTitle, "Dec 2025–Jan 2026")
        XCTAssertEqual(model(configuration, year: 5001, month: 12).adTitle, "May 4945")

        let ne = model(NepaliDatePickerConfiguration(showAdDates: true), year: 2082, month: 1)
        XCTAssertEqual(ne.adTitle, "अप्रिल–मे २०२५")
        XCTAssertEqual(ne.day(for: bs(2082, 1, 1)).adText, "१४")
        let hi = model(NepaliDatePickerConfiguration(language: .hi, showAdDates: true), year: 2082, month: 1)
        XCTAssertEqual(hi.adTitle, "अप्रैल–मई २०२५")
    }

    // MARK: - Weekends and decorations

    func testWeekendsAndDecorations() {
        var configuration = english()
        configuration.weekendDays = [0, 6]
        configuration.dayDecorator = { date in
            if date == bs(2082, 1, 1) {
                return NepaliDayDecoration(label: "New Year", dotColor: .red, tooltip: "Nepali New Year",
                                           isHoliday: true)
            }
            return nil
        }
        let m = model(configuration, year: 2082, month: 1)
        XCTAssertEqual(m.weekdayHeaders.filter { $0.isWeekend }.map { $0.weekday }, [0, 6])
        let saturday = m.day(for: bs(2082, 1, 6))
        XCTAssertTrue(saturday.isWeekend)
        XCTAssertTrue(saturday.isHoliday)
        XCTAssertTrue(m.day(for: bs(2082, 1, 7)).isWeekend, "Sunday is a weekend day here")
        XCTAssertFalse(m.day(for: bs(2082, 1, 2)).isWeekend)

        let newYear = m.day(for: bs(2082, 1, 1))
        XCTAssertFalse(newYear.isWeekend)
        XCTAssertTrue(newYear.isHoliday, "the decorator marks it as a holiday")
        XCTAssertEqual(newYear.decoration?.label, "New Year")
        XCTAssertEqual(newYear.decoration?.dotColor, NepaliDecorationColor.red)
        XCTAssertEqual(newYear.accessibilityLabel, "Monday, 1 Baisakh 2082, New Year, Nepali New Year")
    }

    func testDecorationColours() {
        XCTAssertEqual(NepaliDecorationColor(hex: "#FF0000"), NepaliDecorationColor(red: 1, green: 0, blue: 0))
        XCTAssertEqual(NepaliDecorationColor(hex: "00ff0080")?.alpha ?? 0, 128.0 / 255, accuracy: 1e-9)
        XCTAssertNil(NepaliDecorationColor(hex: "#12345"))
        XCTAssertNil(NepaliDecorationColor(hex: "#GG0000"))
        XCTAssertNil(NepaliDecorationColor(hex: "+FFFFF"))
    }

    // MARK: - Chainable settings

    func testChainableSettings() {
        let m = model()
            .pickerLanguage(.en)
            .firstDayOfWeek(1)
            .weekendDays([0])
            .devanagariDigits(true)
            .dateLimits(min: bs(2082, 1, 1), max: bs(2082, 12, 30))
            .isDateDisabled { $0.day == 1 }
            .showAdDates()
            .showOtherMonths(false)
            .footerButtons(today: false, clear: true)
            .displayFormat("yyyy-MM-dd")
            .pickerPlaceholder("When?")
            .readOnly()
            .pickerDisabled(false)
        XCTAssertEqual(m.configuration.language, .en)
        XCTAssertEqual(m.firstWeekday, 1)
        XCTAssertEqual(m.configuration.weekendDays, [0])
        XCTAssertTrue(m.usesDevanagariDigits)
        XCTAssertEqual(m.minimumDate, bs(2082, 1, 1))
        XCTAssertTrue(m.isDisabled(bs(2082, 2, 1)))
        XCTAssertTrue(m.configuration.showAdDates)
        XCTAssertFalse(m.configuration.showOtherMonths)
        XCTAssertFalse(m.configuration.showTodayButton)
        XCTAssertTrue(m.configuration.showClearButton)
        XCTAssertEqual(m.configuration.displayFormat, "yyyy-MM-dd")
        XCTAssertEqual(m.placeholder, "When?")
        XCTAssertTrue(m.configuration.readOnly)
        XCTAssertFalse(m.configuration.disabled)
    }
}

/// A BS date that is known to exist.
private func bs(_ year: Int, _ month: Int, _ day: Int) -> NepaliDate {
    guard let date = try? NepaliDate(year: year, month: month, day: day) else {
        preconditionFailure("BS \(year)-\(month)-\(day) does not exist")
    }
    return date
}
