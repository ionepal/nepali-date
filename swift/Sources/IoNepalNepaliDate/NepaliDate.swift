// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).

import Foundation

/// A Bikram Sambat (BS) date: an immutable value from BS 1000-01-01 to the last day of BS 5001.
///
/// Every date follows Surya-Dhruva 1.0 (`BsCalendar.calendarRule`), the fixed Jyotis Patro calendar standard
/// built on the Surya Siddhanta.
///
/// ```swift
/// let date = try NepaliDate(year: 2082, month: 1, day: 1)
/// date.ad.description                          // "2025-04-14"
/// try date.format("d MMMM yyyy, EEEE", .ne)    // "१ वैशाख २०८२, सोमबार"
/// ```
///
/// Equality, hashing and ordering are by day. `Codable` uses the ISO text `yyyy-MM-dd`.
/// Any operation whose result would fall outside the range throws `NepaliDateError`.
public struct NepaliDate: Hashable, Comparable, Codable, CustomStringConvertible, Sendable {
    /// The BS year (1000–5001).
    public let year: Int
    /// The month: 1 = Baisakh … 12 = Chaitra.
    public let month: Int
    /// The day of the month (1 … `lengthOfMonth`).
    public let day: Int
    /// The Julian Day Number of this date (JDN 2460780 = BS 2082-01-01 = AD 2025-04-14).
    public let jdn: Int

    // MARK: - Creating

    /// Nepal Standard Time, UTC + 5:45 (fixed since 1986). The default time zone of `init(date:)` and `toDate()`.
    public static let nepalTimeZone: TimeZone = TimeZone(secondsFromGMT: (5 * 60 + 45) * 60)!

    /// The first date of the table, BS 1000-01-01.
    public static let min = NepaliDate(uncheckedJdn: Table.minJdn)

    /// The last date of the table, the last day of BS 5001.
    public static let max = NepaliDate(uncheckedJdn: Table.maxJdn)

    /// All fields already checked.
    init(unchecked year: Int, _ month: Int, _ day: Int, jdn: Int) {
        self.year = year
        self.month = month
        self.day = day
        self.jdn = jdn
    }

    /// A valid BS date; computes the JDN.
    init(validYear year: Int, _ month: Int, _ day: Int) {
        self.init(unchecked: year, month, day, jdn: Table.jdnOf(year, month, day))
    }

    /// A JDN already known to be in range.
    init(uncheckedJdn jdn: Int) {
        let parts = Table.ymdOf(jdn)
        self.init(unchecked: parts.year, parts.month, parts.day, jdn: jdn)
    }

    /// Creates a BS date.
    /// - Parameters:
    ///   - year: 1000–5001.
    ///   - month: 1 = Baisakh … 12 = Chaitra.
    ///   - day: 1 … the number of days of that month.
    /// - Throws: `NepaliDateError` if the date does not exist (e.g. 32 Baisakh in a 31-day year).
    public init(year: Int, month: Int, day: Int) throws {
        try Table.checkYear(year)
        guard Table.isValidBs(year, month, day) else {
            throw NepaliDateError.invalidDate("BS \(year)-\(month)-\(day) does not exist")
        }
        self.init(validYear: year, month, day)
    }

    /// `true` if the BS date exists. Never throws.
    public static func isValid(year: Int, month: Int, day: Int) -> Bool {
        return Table.isValidBs(year, month, day)
    }

    /// Creates the BS date of a Julian Day Number.
    /// - Throws: `NepaliDateError` if the JDN is outside the BS range.
    public init(jdn: Int) throws {
        guard jdn >= Table.minJdn && jdn <= Table.maxJdn else { throw Table.outside() }
        self.init(uncheckedJdn: jdn)
    }

    /// Creates the BS date of an AD date given as three integers: Gregorian from 1582-10-15, Julian before it.
    /// - Throws: `NepaliDateError` if the AD date does not exist or is outside the BS range.
    public init(adYear: Int, month: Int, day: Int) throws {
        guard adYear >= -1_000_000 && adYear <= 1_000_000 else { throw Table.outside() }
        guard Table.isValidAd(adYear, month, day) else {
            throw NepaliDateError.invalidDate("AD \(adYear)-\(month)-\(day) does not exist")
        }
        try self.init(jdn: Table.jdnFromAd(adYear, month, day))
    }

    /// Creates the BS date of the calendar day that `date` falls on in `timeZone` (Nepal by default).
    ///
    /// Converted by day count, so the same physical day is kept. (`Calendar(identifier: .gregorian)` counts
    /// days in the proleptic Gregorian calendar, so before 1582 its labels differ from `ad`; the day is the same.)
    /// - Throws: `NepaliDateError` if the day is outside the BS range.
    public init(date: Date, timeZone: TimeZone = NepaliDate.nepalTimeZone) throws {
        let offset = Double(timeZone.secondsFromGMT(for: date))
        let days = ((date.timeIntervalSince1970 + offset) / 86400).rounded(.down)
        let low = Double(Table.minJdn - Table.unixEpochJdn)
        let high = Double(Table.maxJdn - Table.unixEpochJdn)
        // NaN fails both comparisons, so it is rejected too
        guard days >= low && days <= high else { throw Table.outside() }
        try self.init(jdn: Int(days) + Table.unixEpochJdn)
    }

    /// Today in Nepal: the current system time + 5 h 45 min (Nepal Standard Time).
    public static func today() -> NepaliDate {
        let seconds = Date().timeIntervalSince1970 + Double((5 * 60 + 45) * 60)
        let days = (seconds / 86400).rounded(.down)
        let low = Double(Table.minJdn - Table.unixEpochJdn)
        let high = Double(Table.maxJdn - Table.unixEpochJdn)
        let clamped = Swift.min(Swift.max(days, low), high) // only matters for an absurd system clock
        return NepaliDate(uncheckedJdn: Int(clamped) + Table.unixEpochJdn)
    }

    /// Reads `yyyy-MM-dd`, `yyyy/MM/dd` or `yyyy.MM.dd`. Month and day may have 1 or 2 digits; ASCII or
    /// Devanagari digits (०–९); surrounding spaces are ignored.
    /// - Throws: `NepaliDateError` for any other text, or a date that does not exist.
    public static func parse(_ text: String) throws -> NepaliDate {
        let scalars = Array(BsCalendar.toAsciiDigits(text).unicodeScalars)
        guard let parts = NepaliDate.parseParts(scalars) else {
            throw NepaliDateError.invalidText("Not a BS date: \(text)")
        }
        return try NepaliDate(year: parts.year, month: parts.month, day: parts.day)
    }

    // MARK: - Reading

    /// The weekday: 0 = Sunday (आइतबार) … 6 = Saturday (शनिबार).
    ///
    /// Note: Foundation's `Calendar` numbers weekdays 1 = Sunday … 7 = Saturday, i.e. `weekday + 1`.
    public var weekday: Int {
        return BsCalendar.weekdayOfJdn(jdn)
    }

    /// The day of the year, 1 = 1 Baisakh.
    public var dayOfYear: Int {
        return jdn - (Data.anchorJdn + Table.yearStart[year - Data.firstYear]) + 1
    }

    /// The number of days of this date's month (29–32).
    public var lengthOfMonth: Int {
        return Table.monthLength(year, month)
    }

    /// The number of days of this date's year.
    public var lengthOfYear: Int {
        return Table.yearLength(year)
    }

    /// The same day in AD as three integers: Gregorian from 1582-10-15, Julian before it.
    public var ad: AdDate {
        return Table.adFromJdn(jdn)
    }

    /// The start (00:00) of this day in `timeZone` (Nepal by default), converted by day count.
    public func toDate(timeZone: TimeZone = NepaliDate.nepalTimeZone) -> Date {
        let utcMidnight = Date(timeIntervalSince1970: Double(jdn - Table.unixEpochJdn) * 86400)
        let firstGuess = utcMidnight.addingTimeInterval(-Double(timeZone.secondsFromGMT(for: utcMidnight)))
        // a second pass gets the offset that is in force at local midnight (daylight saving time zones)
        return utcMidnight.addingTimeInterval(-Double(timeZone.secondsFromGMT(for: firstGuess)))
    }

    /// ISO form `yyyy-MM-dd` with ASCII digits.
    public var description: String {
        return "\(pad(year, 4))-\(pad(month, 2))-\(pad(day, 2))"
    }

    // MARK: - Arithmetic

    /// Adds `n` days (negative to go back).
    /// - Throws: `NepaliDateError` if the result is outside the BS range.
    public func plusDays(_ n: Int) throws -> NepaliDate {
        let sum = jdn.addingReportingOverflow(n)
        guard !sum.overflow, sum.partialValue >= Table.minJdn, sum.partialValue <= Table.maxJdn else {
            throw Table.outside()
        }
        return NepaliDate(uncheckedJdn: sum.partialValue)
    }

    /// Subtracts `n` days.
    /// - Throws: `NepaliDateError` if the result is outside the BS range.
    public func minusDays(_ n: Int) throws -> NepaliDate {
        return try plusDays(NepaliDate.negated(n))
    }

    /// Adds `7 × n` days.
    /// - Throws: `NepaliDateError` if the result is outside the BS range.
    public func plusWeeks(_ n: Int) throws -> NepaliDate {
        let product = n.multipliedReportingOverflow(by: 7)
        guard !product.overflow else { throw Table.outside() }
        return try plusDays(product.partialValue)
    }

    /// Subtracts `7 × n` days.
    /// - Throws: `NepaliDateError` if the result is outside the BS range.
    public func minusWeeks(_ n: Int) throws -> NepaliDate {
        return try plusWeeks(NepaliDate.negated(n))
    }

    /// Moves `n` months. If the day does not exist in the new month, it becomes that month's last day
    /// (32 Jestha + 1 month = 31 Asar when Asar has 31 days).
    /// - Throws: `NepaliDateError` if the result is outside the BS range.
    public func plusMonths(_ n: Int) throws -> NepaliDate {
        let sum = (year * 12 + (month - 1)).addingReportingOverflow(n)
        guard !sum.overflow, let result = NepaliDate.atMonthIndex(sum.partialValue, day: day) else {
            throw Table.outside()
        }
        return result
    }

    /// Moves `n` months back, with the same last-day rule as `plusMonths`.
    /// - Throws: `NepaliDateError` if the result is outside the BS range.
    public func minusMonths(_ n: Int) throws -> NepaliDate {
        return try plusMonths(NepaliDate.negated(n))
    }

    /// Same as `plusMonths(12 × n)`.
    /// - Throws: `NepaliDateError` if the result is outside the BS range.
    public func plusYears(_ n: Int) throws -> NepaliDate {
        let product = n.multipliedReportingOverflow(by: 12)
        guard !product.overflow else { throw Table.outside() }
        return try plusMonths(product.partialValue)
    }

    /// Same as `minusMonths(12 × n)`.
    /// - Throws: `NepaliDateError` if the result is outside the BS range.
    public func minusYears(_ n: Int) throws -> NepaliDate {
        return try plusYears(NepaliDate.negated(n))
    }

    /// The same year and month with another day.
    /// - Throws: `NepaliDateError` if that day does not exist in this month.
    public func with(day: Int) throws -> NepaliDate {
        return try NepaliDate(year: year, month: month, day: day)
    }

    /// The same year with another month; the day is clamped to the last day of the new month.
    /// - Throws: `NepaliDateError` if `month` is not 1–12.
    public func with(month: Int) throws -> NepaliDate {
        try Table.checkMonth(month)
        return NepaliDate(validYear: year, month, Swift.min(day, Table.monthLength(year, month)))
    }

    /// The same month with another year; the day is clamped to the last day of the new month.
    /// - Throws: `NepaliDateError` if `year` is outside 1000–5001.
    public func with(year: Int) throws -> NepaliDate {
        try Table.checkYear(year)
        return NepaliDate(validYear: year, month, Swift.min(day, Table.monthLength(year, month)))
    }

    /// The 1st of this month.
    public var firstDayOfMonth: NepaliDate {
        return NepaliDate(unchecked: year, month, 1, jdn: jdn - day + 1)
    }

    /// The last day of this month.
    public var lastDayOfMonth: NepaliDate {
        let length = lengthOfMonth
        return NepaliDate(unchecked: year, month, length, jdn: jdn - day + length)
    }

    /// 1 Baisakh of this year.
    public var firstDayOfYear: NepaliDate {
        return NepaliDate(validYear: year, 1, 1)
    }

    /// The last day of Chaitra of this year.
    public var lastDayOfYear: NepaliDate {
        return NepaliDate(validYear: year, 12, Table.monthLength(year, 12))
    }

    // MARK: - Comparing and differences

    /// Equal if they are the same day.
    public static func == (lhs: NepaliDate, rhs: NepaliDate) -> Bool {
        return lhs.jdn == rhs.jdn
    }

    /// Hashes the day.
    public func hash(into hasher: inout Hasher) {
        hasher.combine(jdn)
    }

    /// Earlier days come first.
    public static func < (lhs: NepaliDate, rhs: NepaliDate) -> Bool {
        return lhs.jdn < rhs.jdn
    }

    /// `true` if this date is earlier than `other`.
    public func isBefore(_ other: NepaliDate) -> Bool {
        return jdn < other.jdn
    }

    /// `true` if this date is later than `other`.
    public func isAfter(_ other: NepaliDate) -> Bool {
        return jdn > other.jdn
    }

    /// The number of days from this date to `end` (negative if `end` is earlier).
    public func daysUntil(_ end: NepaliDate) -> Int {
        return end.jdn - jdn
    }

    /// Years, months and days from this date to `end`, counted the way an age is counted.
    /// If `end` is earlier, all three parts are negative.
    public func periodUntil(_ end: NepaliDate) -> NepaliPeriod {
        if end.jdn < jdn {
            let p = end.periodUntil(self)
            return NepaliPeriod(years: -p.years, months: -p.months, days: -p.days)
        }
        var total = (end.year * 12 + end.month) - (year * 12 + month)
        if end.day < day { total -= 1 }
        // always in range: the result lies between this date and end
        let anchor = NepaliDate.atMonthIndex(year * 12 + (month - 1) + total, day: day)!
        return NepaliPeriod(years: floorDiv(total, 12), months: floorMod(total, 12), days: end.jdn - anchor.jdn)
    }

    /// Whole months from this date to `end` (`years × 12 + months` of `periodUntil`).
    public func monthsUntil(_ end: NepaliDate) -> Int {
        let p = periodUntil(end)
        return p.years * 12 + p.months
    }

    /// Whole years from this date to `end` (the `years` of `periodUntil`).
    public func yearsUntil(_ end: NepaliDate) -> Int {
        return periodUntil(end).years
    }

    // MARK: - Nepal fiscal year (आर्थिक वर्ष, 1 Shrawan – last day of Asar)

    /// The fiscal year: `year` from Shrawan (month 4) on, otherwise `year − 1`.
    public var fiscalYear: Int {
        return month >= 4 ? year : year - 1
    }

    /// The fiscal quarter: Shrawan–Asoj = 1, Kartik–Poush = 2, Magh–Chaitra = 3, Baisakh–Asar = 4.
    public var fiscalQuarter: Int {
        return month >= 4 ? (month - 4) / 3 + 1 : 4
    }

    /// The fiscal year as text, e.g. `"2082/83"`; Devanagari digits for `.ne` and `.hi` (`"२०८२/८३"`).
    public func fiscalYearLabel(_ lang: NepaliLanguage = .en) -> String {
        let fy = fiscalYear
        let text = "\(fy)/\(pad((fy + 1) % 100, 2))"
        return lang == .en ? text : BsCalendar.toDevanagari(text)
    }

    /// 1 Shrawan of fiscal year `fiscalYear`.
    /// - Throws: `NepaliDateError` if the year is outside the BS range.
    public static func fiscalYearStart(_ fiscalYear: Int) throws -> NepaliDate {
        return try NepaliDate(year: fiscalYear, month: 4, day: 1)
    }

    /// The last day of Asar of `fiscalYear + 1`, the last day of fiscal year `fiscalYear`.
    /// - Throws: `NepaliDateError` if the year is outside the BS range.
    public static func fiscalYearEnd(_ fiscalYear: Int) throws -> NepaliDate {
        guard fiscalYear >= Data.firstYear - 1 && fiscalYear < Data.lastYear else { throw Table.badYear() }
        let y = fiscalYear + 1
        return NepaliDate(validYear: y, 3, Table.monthLength(y, 3))
    }

    // MARK: - Month calendar

    /// The weeks of a month for calendar screens and pickers: each week has 7 entries, Sunday first; the
    /// days of the month in order, `nil` before the 1st and after the last day. 5 or 6 weeks.
    /// - Throws: `NepaliDateError` if the year or month is invalid.
    public static func monthGrid(year: Int, month: Int) throws -> [[NepaliDate?]] {
        let first = try NepaliDate(year: year, month: month, day: 1)
        let length = first.lengthOfMonth
        var weeks: [[NepaliDate?]] = []
        var week: [NepaliDate?] = Array(repeating: nil, count: first.weekday)
        for d in 1...length {
            week.append(NepaliDate(unchecked: year, month, d, jdn: first.jdn + d - 1))
            if week.count == 7 {
                weeks.append(week)
                week = []
            }
        }
        if !week.isEmpty {
            while week.count < 7 { week.append(nil) }
            weeks.append(week)
        }
        return weeks
    }

    // MARK: - Names and formatting

    /// The month name, e.g. `"Baisakh"`, `"वैशाख"`.
    public func monthName(_ lang: NepaliLanguage = .en) -> String {
        return BsCalendar.monthNames(lang)[month - 1]
    }

    /// The weekday name, e.g. `"Monday"`, `"सोमबार"`.
    public func weekdayName(_ lang: NepaliLanguage = .en) -> String {
        return BsCalendar.weekdayNames(lang)[weekday]
    }

    /// The short weekday name, e.g. `"Mon"`, `"सोम"`.
    public func weekdayShortName(_ lang: NepaliLanguage = .en) -> String {
        return BsCalendar.weekdayShortNames(lang)[weekday]
    }

    /// Formats the date with a pattern.
    ///
    /// Tokens: `yyyy` year, `yy` last two digits of the year, `MMMM` month name, `MM` month (2 digits),
    /// `M` month, `dd` day (2 digits), `d` day, `EEEE` weekday name, `EEE` short weekday name.
    /// Text in single quotes is copied as it is (`''` is one quote). Any other ASCII letter is an error;
    /// every other character is copied. For `.ne` and `.hi` the numbers are written in Devanagari digits.
    ///
    /// `try date.format("d MMMM yyyy, EEEE", .ne)` of 2082-01-01 → `"१ वैशाख २०८२, सोमबार"`.
    /// - Throws: `NepaliDateError.invalidPattern` for unknown letters or an unclosed quote.
    public func format(_ pattern: String, _ lang: NepaliLanguage = .en) throws -> String {
        let p = Array(pattern.unicodeScalars)
        let count = p.count
        let quote: Unicode.Scalar = "'"
        var out = String.UnicodeScalarView()
        func number(_ text: String) {
            if lang == .en {
                out.append(contentsOf: text.unicodeScalars)
            } else {
                out.append(contentsOf: BsCalendar.toDevanagari(text).unicodeScalars)
            }
        }
        var i = 0
        while i < count {
            let c = p[i]
            if c == quote {
                var j = i + 1
                var literal = String.UnicodeScalarView()
                while true {
                    if j >= count { throw NepaliDateError.invalidPattern("Unclosed quote in pattern") }
                    if p[j] == quote {
                        if j + 1 < count && p[j + 1] == quote {
                            literal.append(quote)
                            j += 2
                            continue
                        }
                        break
                    }
                    literal.append(p[j])
                    j += 1
                }
                if j == i + 1 {
                    out.append(quote) // '' outside quoted text is one quote
                } else {
                    out.append(contentsOf: literal)
                }
                i = j + 1
                continue
            }
            let v = c.value
            if (v >= 65 && v <= 90) || (v >= 97 && v <= 122) {
                var j = i
                while j < count && p[j] == c { j += 1 }
                let run = j - i
                if c == "y" && run == 4 {
                    number(pad(year, 4))
                } else if c == "y" && run == 2 {
                    number(pad(year % 100, 2))
                } else if c == "M" && run == 4 {
                    out.append(contentsOf: monthName(lang).unicodeScalars)
                } else if c == "M" && run == 2 {
                    number(pad(month, 2))
                } else if c == "M" && run == 1 {
                    number(String(month))
                } else if c == "d" && run == 2 {
                    number(pad(day, 2))
                } else if c == "d" && run == 1 {
                    number(String(day))
                } else if c == "E" && run == 4 {
                    out.append(contentsOf: weekdayName(lang).unicodeScalars)
                } else if c == "E" && run == 3 {
                    out.append(contentsOf: weekdayShortName(lang).unicodeScalars)
                } else {
                    var letters = String.UnicodeScalarView()
                    letters.append(contentsOf: p[i..<j])
                    throw NepaliDateError.invalidPattern("Unknown pattern letters \"\(String(letters))\"")
                }
                i = j
                continue
            }
            out.append(c)
            i += 1
        }
        return String(out)
    }

    // MARK: - Codable

    /// Reads the ISO text `yyyy-MM-dd` (any form `parse` accepts).
    public init(from decoder: Decoder) throws {
        let container = try decoder.singleValueContainer()
        let text = try container.decode(String.self)
        do {
            self = try NepaliDate.parse(text)
        } catch {
            throw DecodingError.dataCorruptedError(in: container, debugDescription: "Not a BS date: \(text)")
        }
    }

    /// Writes the ISO text `yyyy-MM-dd`.
    public func encode(to encoder: Encoder) throws {
        var container = encoder.singleValueContainer()
        try container.encode(description)
    }

    // MARK: - Private helpers

    /// `-n`, or an out-of-range error for `Int.min` (whose negation overflows).
    private static func negated(_ n: Int) throws -> Int {
        guard n != Int.min else { throw Table.outside() }
        return -n
    }

    /// The date in month number `index` (`year × 12 + month − 1`) with `day` clamped to that month's
    /// last day, or `nil` if outside the BS range.
    private static func atMonthIndex(_ index: Int, day: Int) -> NepaliDate? {
        let y = floorDiv(index, 12)
        let m = floorMod(index, 12) + 1
        guard y >= Data.firstYear && y <= Data.lastYear else { return nil }
        return NepaliDate(validYear: y, m, Swift.min(day, Table.monthLength(y, m)))
    }

    /// `true` for the characters JavaScript's `\s` matches (the reference implementation's rule).
    private static func isSpace(_ scalar: Unicode.Scalar) -> Bool {
        switch scalar.value {
        case 0x09...0x0D, 0x20, 0xA0, 0x1680, 0x2000...0x200A, 0x2028, 0x2029, 0x202F, 0x205F, 0x3000, 0xFEFF:
            return true
        default:
            return false
        }
    }

    private static func digitValue(_ scalar: Unicode.Scalar) -> Int? {
        let v = scalar.value
        if v >= 48 && v <= 57 { return Int(v - 48) }
        return nil
    }

    /// Splits `yyyy-M-d` (with `-`, `/` or `.`, the same twice; 1 or 2 digits for month and day; spaces
    /// around) into numbers, or `nil` if the text has another form. Digits must already be ASCII.
    private static func parseParts(_ s: [Unicode.Scalar]) -> (year: Int, month: Int, day: Int)? {
        var start = 0
        var end = s.count
        while start < end && isSpace(s[start]) { start += 1 }
        while end > start && isSpace(s[end - 1]) { end -= 1 }
        var i = start
        var year = 0
        for _ in 0..<4 {
            guard i < end, let v = digitValue(s[i]) else { return nil }
            year = year * 10 + v
            i += 1
        }
        guard i < end else { return nil }
        let separator = s[i]
        guard separator == "-" || separator == "/" || separator == "." else { return nil }
        i += 1
        var month = 0
        var monthDigits = 0
        while i < end, monthDigits < 2, let v = digitValue(s[i]) {
            month = month * 10 + v
            monthDigits += 1
            i += 1
        }
        guard monthDigits >= 1, i < end, s[i] == separator else { return nil }
        i += 1
        var day = 0
        var dayDigits = 0
        while i < end, dayDigits < 2, let v = digitValue(s[i]) {
            day = day * 10 + v
            dayDigits += 1
            i += 1
        }
        guard dayDigits >= 1, i == end else { return nil }
        return (year, month, day)
    }
}
