// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).

import Foundation

/// Short functions and constants of the Bikram Sambat calendar (kept for users of the earlier SDK),
/// plus names and digit helpers. Most code should use `NepaliDate` directly.
public enum BsCalendar {
    /// The version of the month table, e.g. `"2026-12-21"`.
    public static let dataVersion: String = Data.version
    /// The calendar standard every date follows: `"Surya-Dhruva 1.0"` (सूर्य-ध्रुव नियम १.०).
    public static let calendarRule: String = "Surya-Dhruva 1.0"
    /// The first BS year of the table (1000).
    public static let firstYear: Int = Data.firstYear
    /// The last BS year of the table (5001).
    public static let lastYear: Int = Data.lastYear

    /// The number of days of a BS month (`month` 1 = Baisakh … 12 = Chaitra).
    /// - Throws: `NepaliDateError` if the year is outside 1000–5001 or the month is not 1–12.
    public static func daysInMonth(year: Int, month: Int) throws -> Int {
        try Table.checkYear(year)
        try Table.checkMonth(month)
        return Table.monthLength(year, month)
    }

    /// The number of days of a BS year.
    /// - Throws: `NepaliDateError` if the year is outside 1000–5001.
    public static func daysInYear(year: Int) throws -> Int {
        try Table.checkYear(year)
        return Table.yearLength(year)
    }

    /// `true` if the BS date exists; never throws.
    public static func isValidBs(year: Int, month: Int, day: Int) -> Bool {
        return Table.isValidBs(year, month, day)
    }

    /// Converts an AD date (Gregorian from 1582-10-15, Julian before) to BS.
    /// - Throws: `NepaliDateError` if the AD date does not exist or is outside the BS range.
    public static func adToBs(year: Int, month: Int, day: Int) throws -> (year: Int, month: Int, day: Int) {
        let date = try NepaliDate(adYear: year, month: month, day: day)
        return (date.year, date.month, date.day)
    }

    /// Converts a BS date to AD (Gregorian from 1582-10-15, Julian before).
    /// - Throws: `NepaliDateError` if the BS date does not exist.
    public static func bsToAd(year: Int, month: Int, day: Int) throws -> AdDate {
        return try NepaliDate(year: year, month: month, day: day).ad
    }

    /// The weekday of a Julian Day Number: 0 = Sunday … 6 = Saturday.
    public static func weekdayOfJdn(_ jdn: Int) -> Int {
        let r = floorMod(jdn, 7) // (jdn + 1) mod 7, written so that it cannot overflow
        return r == 6 ? 0 : r + 1
    }

    /// Replaces the ASCII digits 0–9 in `text` with Devanagari digits ०–९.
    public static func toDevanagari(_ text: String) -> String {
        var out = String.UnicodeScalarView()
        for scalar in text.unicodeScalars {
            let value = scalar.value
            if value >= 0x30 && value <= 0x39 {
                out.append(Names.devanagariDigits[Int(value - 0x30)])
            } else {
                out.append(scalar)
            }
        }
        return String(out)
    }

    /// Replaces the Devanagari digits ०–९ in `text` with ASCII digits 0–9.
    public static func toAsciiDigits(_ text: String) -> String {
        var out = String.UnicodeScalarView()
        for scalar in text.unicodeScalars {
            let value = scalar.value
            if value >= 0x966 && value <= 0x96F {
                out.append(Unicode.Scalar(UInt8(value - 0x966 + 0x30)))
            } else {
                out.append(scalar)
            }
        }
        return String(out)
    }

    /// The 12 month names, Baisakh first.
    public static func monthNames(_ lang: NepaliLanguage = .en) -> [String] {
        switch lang {
        case .en: return Names.monthsEn
        case .ne: return Names.monthsNe
        case .hi: return Names.monthsHi
        }
    }

    /// The 7 weekday names, Sunday first.
    public static func weekdayNames(_ lang: NepaliLanguage = .en) -> [String] {
        switch lang {
        case .en: return Names.weekdaysEn
        case .ne: return Names.weekdaysNe
        case .hi: return Names.weekdaysHi
        }
    }

    /// The 7 short weekday names, Sunday first.
    public static func weekdayShortNames(_ lang: NepaliLanguage = .en) -> [String] {
        switch lang {
        case .en: return Names.weekdaysShortEn
        case .ne: return Names.weekdaysShortNe
        case .hi: return Names.weekdaysShortHi
        }
    }
}

// MARK: - Internal helpers

/// Floor division (Swift's `/` truncates toward zero).
@inline(__always)
func floorDiv(_ a: Int, _ b: Int) -> Int {
    let q = a / b
    return ((a % b != 0) && ((a < 0) != (b < 0))) ? q - 1 : q
}

/// Floor modulo: the result has the sign of `b` (Swift's `%` keeps the sign of `a`).
@inline(__always)
func floorMod(_ a: Int, _ b: Int) -> Int {
    let r = a % b
    return ((r != 0) && ((r < 0) != (b < 0))) ? r + b : r
}

/// `n` in decimal, padded with zeros on the left to at least `width` characters.
func pad(_ n: Int, _ width: Int) -> String {
    let text = String(n)
    let count = text.count
    if count >= width { return text }
    return String(repeating: "0", count: width - count) + text
}

enum Names {
    static let monthsEn: [String] = ["Baisakh", "Jestha", "Asar", "Shrawan", "Bhadra", "Asoj", "Kartik", "Mangsir", "Poush", "Magh", "Falgun", "Chaitra"]
    static let monthsNe: [String] = ["वैशाख", "जेठ", "असार", "साउन", "भदौ", "असोज", "कात्तिक", "मंसिर", "पुस", "माघ", "फागुन", "चैत"]
    static let monthsHi: [String] = ["वैशाख", "जेठ", "असार", "साउन", "भदौ", "असोज", "कार्तिक", "मंसिर", "पुस", "माघ", "फागुन", "चैत"]
    static let weekdaysEn: [String] = ["Sunday", "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday"]
    static let weekdaysNe: [String] = ["आइतबार", "सोमबार", "मङ्गलबार", "बुधबार", "बिहीबार", "शुक्रबार", "शनिबार"]
    static let weekdaysHi: [String] = ["रविवार", "सोमवार", "मंगलवार", "बुधवार", "गुरुवार", "शुक्रवार", "शनिवार"]
    static let weekdaysShortEn: [String] = ["Sun", "Mon", "Tue", "Wed", "Thu", "Fri", "Sat"]
    static let weekdaysShortNe: [String] = ["आइत", "सोम", "मङ्गल", "बुध", "बिही", "शुक्र", "शनि"]
    static let weekdaysShortHi: [String] = ["रवि", "सोम", "मंगल", "बुध", "गुरु", "शुक्र", "शनि"]
    static let devanagariDigits: [Unicode.Scalar] = Array("०१२३४५६७८९".unicodeScalars)
}

/// The month table in a form that is fast to use, and the day-count arithmetic.
enum Table {
    static let gregorianStartJdn = 2299161 // AD 1582-10-15
    static let unixEpochJdn = 2440588 // AD 1970-01-01
    static let yearCount: Int = Data.lastYear - Data.firstYear + 1

    /// Day offset of 1 Baisakh of every year from 1 Baisakh of the first year, plus the end of the last year.
    static let yearStart: [Int] = {
        let months = Data.months
        precondition(months.count == Table.yearCount * 12, "ionepal Nepali Date: month table has the wrong length")
        var starts = [Int](repeating: 0, count: Table.yearCount + 1)
        var acc = 0
        for y in 0..<Table.yearCount {
            starts[y] = acc
            let base = y * 12
            for m in 0..<12 {
                acc += Int(months[base + m]) - 19 // digit (ASCII 48...51) + 29 days
            }
        }
        starts[Table.yearCount] = acc
        return starts
    }()

    static let minJdn: Int = Data.anchorJdn
    static let maxJdn: Int = Data.anchorJdn + Table.yearStart[Table.yearCount] - 1

    static func outside() -> NepaliDateError {
        return .outOfRange("Date outside BS \(Data.firstYear)-\(Data.lastYear)")
    }

    static func badYear() -> NepaliDateError {
        return .outOfRange("BS year must be \(Data.firstYear)-\(Data.lastYear)")
    }

    static func checkYear(_ year: Int) throws {
        if year < Data.firstYear || year > Data.lastYear { throw badYear() }
    }

    static func checkMonth(_ month: Int) throws {
        if month < 1 || month > 12 { throw NepaliDateError.invalidDate("BS month must be 1-12") }
    }

    /// Days of a month; the year and month must already be valid.
    @inline(__always)
    static func monthLength(_ year: Int, _ month: Int) -> Int {
        return Int(Data.months[(year - Data.firstYear) * 12 + month - 1]) - 19
    }

    /// Days of a year; the year must already be valid.
    static func yearLength(_ year: Int) -> Int {
        let i = year - Data.firstYear
        return yearStart[i + 1] - yearStart[i]
    }

    static func isValidBs(_ year: Int, _ month: Int, _ day: Int) -> Bool {
        if year < Data.firstYear || year > Data.lastYear || month < 1 || month > 12 { return false }
        return day >= 1 && day <= monthLength(year, month)
    }

    /// JDN of a BS date; the date must already be valid.
    static func jdnOf(_ year: Int, _ month: Int, _ day: Int) -> Int {
        var offset = yearStart[year - Data.firstYear]
        var m = 1
        while m < month {
            offset += monthLength(year, m)
            m += 1
        }
        return Data.anchorJdn + offset + day - 1
    }

    /// BS year, month and day of a JDN; the JDN must already be in range.
    static func ymdOf(_ jdn: Int) -> (year: Int, month: Int, day: Int) {
        let offset = jdn - Data.anchorJdn
        var lo = 0
        var hi = yearCount - 1
        while lo < hi {
            let mid = (lo + hi + 1) >> 1
            if yearStart[mid] <= offset { lo = mid } else { hi = mid - 1 }
        }
        let year = Data.firstYear + lo
        var rest = offset - yearStart[lo]
        var month = 1
        while rest >= monthLength(year, month) {
            rest -= monthLength(year, month)
            month += 1
        }
        return (year, month, rest + 1)
    }

    /// JDN of an AD date: Gregorian from 1582-10-15, Julian before. Inputs must be of a sane size.
    static func jdnFromAd(_ year: Int, _ month: Int, _ day: Int) -> Int {
        let a = floorDiv(14 - month, 12)
        let y = year + 4800 - a
        let m = month + 12 * a - 3
        let common = day + floorDiv(153 * m + 2, 5) + 365 * y
        let gregorian = common + floorDiv(y, 4) - floorDiv(y, 100) + floorDiv(y, 400) - 32045
        if gregorian >= gregorianStartJdn { return gregorian }
        return common + floorDiv(y, 4) - 32083
    }

    /// AD date of a JDN: Gregorian from 1582-10-15, Julian before.
    static func adFromJdn(_ jdn: Int) -> AdDate {
        var b = 0
        let c: Int
        if jdn >= gregorianStartJdn {
            let a = jdn + 32044
            b = floorDiv(4 * a + 3, 146097)
            c = a - floorDiv(146097 * b, 4)
        } else {
            c = jdn + 32082
        }
        let d = floorDiv(4 * c + 3, 1461)
        let e = c - floorDiv(1461 * d, 4)
        let m = floorDiv(5 * e + 2, 153)
        let m10 = floorDiv(m, 10)
        let year = 100 * b + d - 4800 + m10
        let month = m + 3 - 12 * m10
        let day = e - floorDiv(153 * m + 2, 5) + 1
        return AdDate(year: year, month: month, day: day)
    }

    static func isValidAd(_ year: Int, _ month: Int, _ day: Int) -> Bool {
        // the size limit keeps the arithmetic far from overflow; such years are outside the BS range anyway
        if year < -1_000_000 || year > 1_000_000 { return false }
        if month < 1 || month > 12 || day < 1 || day > 31 { return false }
        let back = adFromJdn(jdnFromAd(year, month, day))
        return back.year == year && back.month == month && back.day == day
    }
}
