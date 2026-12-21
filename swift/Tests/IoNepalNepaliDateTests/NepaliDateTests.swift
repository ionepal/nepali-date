// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).
//
// Hand-written checks of the Swift API (the shared behaviour is covered by ConformanceTests).

import Foundation
import XCTest
import IoNepalNepaliDate

final class NepaliDateTests: XCTestCase {
    // 2082-01-01 = AD 2025-04-14 = JDN 2460780, a Monday
    private let newYearJdn = 2460780
    private let utcMidnight: TimeInterval = 1_744_588_800 // AD 2025-04-14 00:00 UTC
    private let nepalMidnight: TimeInterval = 1_744_588_800 - 20_700 // AD 2025-04-14 00:00 in Nepal

    func testKnownDay() throws {
        let d = try NepaliDate(year: 2082, month: 1, day: 1)
        XCTAssertEqual(d.jdn, newYearJdn)
        XCTAssertEqual(d.ad, AdDate(year: 2025, month: 4, day: 14))
        XCTAssertEqual(d.ad.description, "2025-04-14")
        XCTAssertEqual(d.weekday, 1)
        XCTAssertEqual(d.weekdayName(), "Monday")
        XCTAssertEqual(d.weekdayName(.ne), "सोमबार")
        XCTAssertEqual(d.monthName(.hi), "वैशाख")
        XCTAssertEqual(d.description, "2082-01-01")
        XCTAssertEqual(try NepaliDate(adYear: 2025, month: 4, day: 14), d)
        XCTAssertEqual(try NepaliDate(jdn: newYearJdn), d)
        XCTAssertEqual(try d.format("d MMMM yyyy, EEEE", .ne), "१ वैशाख २०८२, सोमबार")
        XCTAssertEqual(try d.format("EEE dd/MM/yy 'o''clock'"), "Mon 01/01/82 o'clock")
        XCTAssertEqual(d.fiscalYear, 2081)
        XCTAssertEqual(d.fiscalQuarter, 4)
        XCTAssertEqual(d.fiscalYearLabel(.hi), "२०८१/८२")
    }

    func testFoundationDates() throws {
        let d = try NepaliDate(year: 2082, month: 1, day: 1)
        let utc = try XCTUnwrap(TimeZone(identifier: "UTC"))
        XCTAssertEqual(try NepaliDate(date: Date(timeIntervalSince1970: utcMidnight)), d)
        XCTAssertEqual(try NepaliDate(date: Date(timeIntervalSince1970: utcMidnight), timeZone: utc), d)
        XCTAssertEqual(try NepaliDate(date: Date(timeIntervalSince1970: nepalMidnight)), d)
        XCTAssertEqual(try NepaliDate(date: Date(timeIntervalSince1970: nepalMidnight - 1)), try d.minusDays(1))
        XCTAssertEqual(try NepaliDate(date: Date(timeIntervalSince1970: nepalMidnight - 1), timeZone: utc), d)
        XCTAssertEqual(d.toDate(), Date(timeIntervalSince1970: nepalMidnight))
        XCTAssertEqual(d.toDate(timeZone: utc), Date(timeIntervalSince1970: utcMidnight))
        XCTAssertEqual(try NepaliDate(date: d.toDate()), d)
        XCTAssertEqual(try NepaliDate(date: NepaliDate.min.toDate()), NepaliDate.min)
        XCTAssertEqual(try NepaliDate(date: NepaliDate.max.toDate()), NepaliDate.max)
        assertFails("distant future") { try NepaliDate(date: Date.distantFuture) }
        assertFails("before the range") { try NepaliDate(date: NepaliDate.min.toDate().addingTimeInterval(-1)) }

        // Foundation's Calendar numbers weekdays 1 = Sunday ... 7 = Saturday
        var calendar = Calendar(identifier: .gregorian)
        calendar.timeZone = NepaliDate.nepalTimeZone
        var day = d
        for _ in 0..<7 {
            XCTAssertEqual(calendar.component(.weekday, from: day.toDate()), day.weekday + 1, day.description)
            day = try day.plusDays(1)
        }

        let today = NepaliDate.today()
        let now = try NepaliDate(date: Date())
        XCTAssertTrue(today >= d)
        XCTAssertTrue(abs(today.daysUntil(now)) <= 1)
    }

    func testClampingAndArithmetic() throws {
        // find a 32-day Jestha followed by a 31-day Asar, as in the specification's example
        var year = 2000
        while true {
            let jestha = try BsCalendar.daysInMonth(year: year, month: 2)
            let asar = try BsCalendar.daysInMonth(year: year, month: 3)
            if jestha == 32 && asar == 31 { break }
            year += 1
        }
        let jestha32 = try NepaliDate(year: year, month: 2, day: 32)
        XCTAssertEqual(try jestha32.plusMonths(1), try NepaliDate(year: year, month: 3, day: 31))
        XCTAssertEqual(try jestha32.with(month: 3).day, 31)
        XCTAssertEqual(try jestha32.minusMonths(-1), try jestha32.plusMonths(1))
        XCTAssertEqual(try jestha32.plusYears(1), try jestha32.plusMonths(12))
        XCTAssertEqual(try jestha32.plusWeeks(2), try jestha32.plusDays(14))
        XCTAssertEqual(try jestha32.minusWeeks(2), try jestha32.minusDays(14))
        assertFails("with(day:)") { try jestha32.with(day: 33) }
        assertFails("with(month:)") { try jestha32.with(month: 13) }
        assertFails("with(year:)") { try jestha32.with(year: 5002) }

        XCTAssertEqual(jestha32.firstDayOfMonth.day, 1)
        XCTAssertEqual(jestha32.lastDayOfMonth.day, 32)
        XCTAssertEqual(jestha32.firstDayOfYear, try NepaliDate(year: year, month: 1, day: 1))
        XCTAssertEqual(try jestha32.lastDayOfYear.plusDays(1), try NepaliDate(year: year + 1, month: 1, day: 1))
        XCTAssertEqual(jestha32.lastDayOfMonth.jdn, try NepaliDate(year: year, month: 3, day: 1).jdn - 1)
        XCTAssertEqual(NepaliDate.max.firstDayOfYear.lengthOfYear, try BsCalendar.daysInYear(year: 5001))
    }

    func testOverflowAndRange() throws {
        let d = try NepaliDate(year: 2082, month: 6, day: 15)
        for n in [Int.max, Int.min, Int.max / 7 + 1, Int.min / 12 - 1] {
            assertFails("plusDays \(n)") { try d.plusDays(n) }
            assertFails("minusDays \(n)") { try d.minusDays(n) }
            assertFails("plusWeeks \(n)") { try d.plusWeeks(n) }
            assertFails("minusWeeks \(n)") { try d.minusWeeks(n) }
            assertFails("plusMonths \(n)") { try d.plusMonths(n) }
            assertFails("minusMonths \(n)") { try d.minusMonths(n) }
            assertFails("plusYears \(n)") { try d.plusYears(n) }
            assertFails("minusYears \(n)") { try d.minusYears(n) }
            assertFails("with(year:) \(n)") { try d.with(year: n) }
            assertFails("with(month:) \(n)") { try d.with(month: n) }
            assertFails("with(day:) \(n)") { try d.with(day: n) }
            assertFails("init \(n)") { try NepaliDate(year: n, month: 1, day: 1) }
            assertFails("init(jdn:) \(n)") { try NepaliDate(jdn: n) }
            assertFails("init(adYear:) \(n)") { try NepaliDate(adYear: n, month: 1, day: 1) }
            assertFails("fiscalYearStart \(n)") { try NepaliDate.fiscalYearStart(n) }
            assertFails("fiscalYearEnd \(n)") { try NepaliDate.fiscalYearEnd(n) }
            assertFails("daysInMonth \(n)") { try BsCalendar.daysInMonth(year: n, month: 1) }
            XCTAssertFalse(NepaliDate.isValid(year: n, month: n, day: n))
            let weekday = BsCalendar.weekdayOfJdn(n)
            XCTAssertTrue(weekday >= 0 && weekday <= 6, "weekdayOfJdn \(n)")
        }
        XCTAssertEqual(BsCalendar.weekdayOfJdn(newYearJdn), 1)
        XCTAssertEqual(BsCalendar.weekdayOfJdn(newYearJdn + 5), 6)
        XCTAssertEqual(BsCalendar.weekdayOfJdn(newYearJdn + 6), 0)
        XCTAssertEqual(BsCalendar.weekdayOfJdn(newYearJdn - 1 - 7 * 1_000_000), 0)
        assertFails("before MIN") { try NepaliDate.min.minusDays(1) }
        assertFails("after MAX") { try NepaliDate.max.plusDays(1) }
        assertFails("month grid") { try NepaliDate.monthGrid(year: 2082, month: 13) }
        XCTAssertEqual(try NepaliDate.fiscalYearEnd(999), try NepaliDate(year: 1000, month: 3, day: try BsCalendar.daysInMonth(year: 1000, month: 3)))
        XCTAssertEqual(try NepaliDate.min.minusDays(0), NepaliDate.min)
        XCTAssertEqual(NepaliDate.min.periodUntil(NepaliDate.max).years, 4001)
    }

    func testComparingHashingAndCodable() throws {
        let a = try NepaliDate(year: 2082, month: 1, day: 1)
        let b = try NepaliDate.parse("२०८२/०१/०२")
        XCTAssertTrue(a < b)
        XCTAssertTrue(a.isBefore(b))
        XCTAssertTrue(b.isAfter(a))
        XCTAssertEqual([b, a].sorted(), [a, b])
        let again = try NepaliDate.parse(" 2082.1.1 ")
        XCTAssertEqual(again, a)
        XCTAssertEqual(again.hashValue, a.hashValue)
        XCTAssertEqual(Set([a, b, again]).count, 2)
        XCTAssertEqual(a.periodUntil(b), NepaliPeriod(years: 0, months: 0, days: 1))
        XCTAssertEqual(b.periodUntil(a), NepaliPeriod(years: 0, months: 0, days: -1))
        XCTAssertEqual(b.daysUntil(a), -1)

        let json = try JSONEncoder().encode([a, b])
        XCTAssertEqual(String(decoding: json, as: UTF8.self), "[\"2082-01-01\",\"2082-01-02\"]")
        XCTAssertEqual(try JSONDecoder().decode([NepaliDate].self, from: json), [a, b])
        let bad = Foundation.Data("[\"2082-13-01\"]".utf8)
        XCTAssertThrowsError(try JSONDecoder().decode([NepaliDate].self, from: bad))
    }

    func testDigitsAndErrors() throws {
        XCTAssertEqual(BsCalendar.toDevanagari("2082-01-31 AD"), "२०८२-०१-३१ AD")
        XCTAssertEqual(BsCalendar.toAsciiDigits("२०८२-०१-३१ BS"), "2082-01-31 BS")
        XCTAssertThrowsError(try NepaliDate.parse("2082-1-32")) { error in
            XCTAssertEqual(error as? NepaliDateError, .invalidDate("BS 2082-1-32 does not exist"))
        }
        XCTAssertThrowsError(try NepaliDate.parse("hello")) { error in
            XCTAssertEqual(error as? NepaliDateError, .invalidText("Not a BS date: hello"))
        }
        XCTAssertThrowsError(try NepaliDate(year: 5002, month: 1, day: 1)) { error in
            XCTAssertEqual(error as? NepaliDateError, .outOfRange("BS year must be 1000-5001"))
        }
        XCTAssertThrowsError(try NepaliDate.min.format("yyyyy")) { error in
            XCTAssertEqual(error as? NepaliDateError, .invalidPattern("Unknown pattern letters \"yyyyy\""))
            XCTAssertEqual((error as? NepaliDateError)?.message, "Unknown pattern letters \"yyyyy\"")
        }
    }
}
