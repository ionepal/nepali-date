// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).
//
// Runs the shared conformance vectors (libraries/conformance/vectors.json) that every ionepal library must pass.

import Foundation
import XCTest
import IoNepalNepaliDate

// MARK: - The vectors file

struct Vectors: Decodable {
    struct Names: Decodable {
        let months: [String: [String]]
        let weekdays: [String: [String]]
        let weekdaysShort: [String: [String]]
    }
    struct Conversion: Decodable {
        let bs: String
        let ad: String
        let jdn: Int
        let weekday: Int
        let dayOfYear: Int
        let lengthOfMonth: Int
        let lengthOfYear: Int
    }
    struct Arithmetic: Decodable {
        let date: String
        let n: Int
        let result: String?
        let error: Bool?
    }
    struct Period: Decodable {
        let from: String
        let to: String
        let years: Int
        let months: Int
        let days: Int
        let daysUntil: Int
        let monthsUntil: Int
        let yearsUntil: Int
    }
    struct Fiscal: Decodable {
        let date: String?
        let fiscalYear: Int?
        let fiscalQuarter: Int?
        let labelEn: String?
        let labelNe: String?
        let fiscalYearStart: Int?
        let start: String?
        let end: String?
    }
    struct Format: Decodable {
        let date: String
        let pattern: String
        let lang: String
        let result: String?
        let error: Bool?
    }
    struct Parse: Decodable {
        let text: String
        let result: String?
        let error: Bool?
    }
    struct Grid: Decodable {
        let year: Int
        let month: Int
        let weeks: [[Int]]
    }

    let version: String
    let firstYear: Int
    let lastYear: Int
    let rule: String?
    let min: String
    let max: String
    let names: Names
    let yearStartJdn: [Int]
    let conversions: [Conversion]
    let invalidBs: [[Int]]
    let invalidAd: [[Int]]
    let plusDays: [Arithmetic]
    let plusMonths: [Arithmetic]
    let plusYears: [Arithmetic]
    let withMonth: [Arithmetic]
    let withYear: [Arithmetic]
    let period: [Period]
    let fiscal: [Fiscal]
    let format: [Format]
    let parse: [Parse]
    let monthGrid: [Grid]
}

/// Reads ../../../conformance/vectors.json relative to this file (libraries/swift/Tests/IoNepalNepaliDateTests/).
func loadVectors() throws -> Vectors {
    let url = URL(fileURLWithPath: #filePath)
        .deletingLastPathComponent() // IoNepalNepaliDateTests
        .deletingLastPathComponent() // Tests
        .deletingLastPathComponent() // swift
        .deletingLastPathComponent() // libraries
        .appendingPathComponent("conformance")
        .appendingPathComponent("vectors.json")
    let bytes = try Foundation.Data(contentsOf: url)
    return try JSONDecoder().decode(Vectors.self, from: bytes)
}

/// Fails unless `body` throws a `NepaliDateError`.
func assertFails(_ message: String, file: StaticString = #filePath, line: UInt = #line, _ body: () throws -> Any) {
    XCTAssertThrowsError(try body(), message, file: file, line: line) { error in
        XCTAssertTrue(error is NepaliDateError, "\(message): wrong error \(error)", file: file, line: line)
    }
}

// MARK: - Tests

final class ConformanceTests: XCTestCase {
    private var v: Vectors!

    override func setUpWithError() throws {
        try super.setUpWithError()
        v = try loadVectors()
    }

    func testDataAndNames() throws {
        XCTAssertEqual(BsCalendar.dataVersion, v.version)
        XCTAssertEqual(BsCalendar.firstYear, v.firstYear)
        XCTAssertEqual(BsCalendar.lastYear, v.lastYear)
        if let rule = v.rule {
            XCTAssertEqual(BsCalendar.calendarRule, rule)
        }
        XCTAssertEqual(BsCalendar.calendarRule, "Surya-Dhruva 1.0")
        XCTAssertEqual(NepaliDate.min.description, v.min)
        XCTAssertEqual(NepaliDate.max.description, v.max)
        XCTAssertEqual(v.names.months.count, NepaliLanguage.allCases.count)
        XCTAssertEqual(v.names.weekdays.count, NepaliLanguage.allCases.count)
        XCTAssertEqual(v.names.weekdaysShort.count, NepaliLanguage.allCases.count)
        for lang in NepaliLanguage.allCases {
            XCTAssertEqual(BsCalendar.monthNames(lang), v.names.months[lang.rawValue] ?? [], lang.rawValue)
            XCTAssertEqual(BsCalendar.weekdayNames(lang), v.names.weekdays[lang.rawValue] ?? [], lang.rawValue)
            XCTAssertEqual(BsCalendar.weekdayShortNames(lang), v.names.weekdaysShort[lang.rawValue] ?? [], lang.rawValue)
        }
    }

    func testEveryYearStart() throws {
        let starts = v.yearStartJdn
        XCTAssertEqual(starts.count, v.lastYear - v.firstYear + 2)
        for (i, jdn) in starts.enumerated() {
            if i < starts.count - 1 {
                XCTAssertEqual(try NepaliDate(year: v.firstYear + i, month: 1, day: 1).jdn, jdn, "year \(v.firstYear + i)")
            } else {
                XCTAssertEqual(NepaliDate.max.jdn + 1, jdn, "end of the last year")
            }
        }
    }

    func testConversions() throws {
        for c in v.conversions {
            let d = try NepaliDate.parse(c.bs)
            let parts = c.ad.split(separator: "-").map { Int($0) ?? Int.min }
            XCTAssertEqual(parts.count, 3, c.ad)
            if parts.count != 3 { continue }
            XCTAssertEqual(d.jdn, c.jdn, c.bs)
            XCTAssertEqual(d.ad.description, c.ad, c.bs)
            XCTAssertEqual(try NepaliDate(adYear: parts[0], month: parts[1], day: parts[2]).description, c.bs, c.ad)
            XCTAssertEqual(try BsCalendar.bsToAd(year: d.year, month: d.month, day: d.day), d.ad, c.bs)
            let bs = try BsCalendar.adToBs(year: parts[0], month: parts[1], day: parts[2])
            XCTAssertEqual([bs.year, bs.month, bs.day], [d.year, d.month, d.day], c.ad)
            XCTAssertEqual(try NepaliDate(jdn: c.jdn).description, c.bs, c.bs)
            XCTAssertEqual(d.weekday, c.weekday, c.bs)
            XCTAssertEqual(d.dayOfYear, c.dayOfYear, c.bs)
            XCTAssertEqual(d.lengthOfMonth, c.lengthOfMonth, c.bs)
            XCTAssertEqual(d.lengthOfYear, c.lengthOfYear, c.bs)
            XCTAssertEqual(try BsCalendar.daysInMonth(year: d.year, month: d.month), c.lengthOfMonth, c.bs)
            XCTAssertEqual(try BsCalendar.daysInYear(year: d.year), c.lengthOfYear, c.bs)
        }
        for t in v.invalidBs {
            XCTAssertEqual(t.count, 3)
            if t.count != 3 { continue }
            let label = "BS \(t)"
            XCTAssertFalse(NepaliDate.isValid(year: t[0], month: t[1], day: t[2]), label)
            XCTAssertFalse(BsCalendar.isValidBs(year: t[0], month: t[1], day: t[2]), label)
            assertFails(label) { try NepaliDate(year: t[0], month: t[1], day: t[2]) }
        }
        for t in v.invalidAd {
            XCTAssertEqual(t.count, 3)
            if t.count != 3 { continue }
            assertFails("AD \(t)") { try NepaliDate(adYear: t[0], month: t[1], day: t[2]) }
            assertFails("AD \(t)") { try BsCalendar.adToBs(year: t[0], month: t[1], day: t[2]) }
        }
    }

    private func run(_ name: String, _ list: [Vectors.Arithmetic], _ op: (NepaliDate, Int) throws -> NepaliDate) throws {
        XCTAssertFalse(list.isEmpty, name)
        for x in list {
            let d = try NepaliDate.parse(x.date)
            let label = "\(name) \(x.date) \(x.n)"
            if x.error == true {
                assertFails(label) { try op(d, x.n) }
            } else {
                XCTAssertEqual(try op(d, x.n).description, x.result ?? "(missing result)", label)
            }
        }
    }

    func testArithmetic() throws {
        try run("plusDays", v.plusDays) { d, n in try d.plusDays(n) }
        try run("minusDays", v.plusDays) { d, n in try d.minusDays(-n) }
        try run("plusMonths", v.plusMonths) { d, n in try d.plusMonths(n) }
        try run("minusMonths", v.plusMonths) { d, n in try d.minusMonths(-n) }
        try run("plusYears", v.plusYears) { d, n in try d.plusYears(n) }
        try run("minusYears", v.plusYears) { d, n in try d.minusYears(-n) }
        try run("withMonth", v.withMonth) { d, n in try d.with(month: n) }
        try run("withYear", v.withYear) { d, n in try d.with(year: n) }
    }

    func testPeriods() throws {
        for p in v.period {
            let a = try NepaliDate.parse(p.from)
            let b = try NepaliDate.parse(p.to)
            let got = a.periodUntil(b)
            let label = "\(p.from) → \(p.to)"
            XCTAssertEqual(got.years, p.years, label)
            XCTAssertEqual(got.months, p.months, label)
            XCTAssertEqual(got.days, p.days, label)
            XCTAssertEqual(a.daysUntil(b), p.daysUntil, label)
            XCTAssertEqual(a.monthsUntil(b), p.monthsUntil, label)
            XCTAssertEqual(a.yearsUntil(b), p.yearsUntil, label)
        }
    }

    func testFiscalYear() throws {
        for f in v.fiscal {
            if let fy = f.fiscalYearStart {
                XCTAssertEqual(try NepaliDate.fiscalYearStart(fy).description, f.start ?? "", "start \(fy)")
                XCTAssertEqual(try NepaliDate.fiscalYearEnd(fy).description, f.end ?? "", "end \(fy)")
                continue
            }
            let date = try XCTUnwrap(f.date)
            let d = try NepaliDate.parse(date)
            XCTAssertEqual(d.fiscalYear, f.fiscalYear, date)
            XCTAssertEqual(d.fiscalQuarter, f.fiscalQuarter, date)
            XCTAssertEqual(d.fiscalYearLabel(.en), f.labelEn, date)
            XCTAssertEqual(d.fiscalYearLabel(), f.labelEn, date)
            XCTAssertEqual(d.fiscalYearLabel(.ne), f.labelNe, date)
        }
    }

    func testFormatAndParse() throws {
        for f in v.format {
            let lang = try XCTUnwrap(NepaliLanguage(rawValue: f.lang), f.lang)
            let d = try NepaliDate.parse(f.date)
            let label = "\(f.date) \(f.pattern) \(f.lang)"
            if f.error == true {
                assertFails(label) { try d.format(f.pattern, lang) }
            } else {
                XCTAssertEqual(try d.format(f.pattern, lang), f.result ?? "(missing result)", label)
            }
        }
        for p in v.parse {
            if p.error == true {
                assertFails("parse \(p.text)") { try NepaliDate.parse(p.text) }
            } else {
                XCTAssertEqual(try NepaliDate.parse(p.text).description, p.result ?? "(missing result)", p.text)
            }
        }
    }

    func testMonthGrid() throws {
        for g in v.monthGrid {
            let grid = try NepaliDate.monthGrid(year: g.year, month: g.month)
            let days: [[Int]] = grid.map { week in week.map { cell in cell?.day ?? 0 } }
            XCTAssertEqual(days, g.weeks, "\(g.year)-\(g.month)")
        }
    }
}
