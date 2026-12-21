// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).

import Foundation

/// The language of month names, weekday names and labels.
///
/// `.ne` (Nepali) and `.hi` (Hindi) also write numbers in Devanagari digits (०–९).
public enum NepaliLanguage: String, CaseIterable, Codable, Sendable {
    /// English names, ASCII digits.
    case en
    /// Nepali names (नेपाली), Devanagari digits.
    case ne
    /// Hindi names (हिन्दी), Devanagari digits.
    case hi
}

/// The error thrown by every function of this library.
public enum NepaliDateError: Error, Equatable, Sendable, CustomStringConvertible, LocalizedError {
    /// The date (or month or day) does not exist, for example 32 Baisakh in a 31-day year.
    case invalidDate(String)
    /// The date or year falls outside BS 1000-01-01 … the last day of BS 5001.
    case outOfRange(String)
    /// The format pattern has unknown letters or an unclosed quote.
    case invalidPattern(String)
    /// The text is not a BS date in a form `parse` accepts.
    case invalidText(String)

    /// The message of the error, in English.
    public var message: String {
        switch self {
        case .invalidDate(let text), .outOfRange(let text), .invalidPattern(let text), .invalidText(let text):
            return text
        }
    }

    /// The message of the error.
    public var description: String { return message }

    /// The message of the error (for `localizedDescription`).
    public var errorDescription: String? { return message }
}

/// A date in the AD calendar as three integers: Gregorian from 1582-10-15, Julian before it
/// (the historical convention).
public struct AdDate: Hashable, Sendable, CustomStringConvertible {
    /// The AD year.
    public let year: Int
    /// The month, 1 = January … 12 = December.
    public let month: Int
    /// The day of the month.
    public let day: Int

    /// Creates a value from three integers. It is not checked; use `NepaliDate(adYear:month:day:)` to convert.
    public init(year: Int, month: Int, day: Int) {
        self.year = year
        self.month = month
        self.day = day
    }

    /// ISO form `yyyy-MM-dd` (year padded to 4 digits).
    public var description: String {
        return "\(pad(year, 4))-\(pad(month, 2))-\(pad(day, 2))"
    }
}

/// A difference between two dates in years, months and days, counted the way an age is counted.
/// All three parts are negative when the end date is earlier than the start date.
public struct NepaliPeriod: Hashable, Sendable, CustomStringConvertible {
    /// Whole years.
    public let years: Int
    /// Whole months after the years (−11 … 11).
    public let months: Int
    /// Days after the years and months.
    public let days: Int

    /// Creates a period.
    public init(years: Int, months: Int, days: Int) {
        self.years = years
        self.months = months
        self.days = days
    }

    /// ISO 8601 style, e.g. `P1Y2M3D`.
    public var description: String {
        return "P\(years)Y\(months)M\(days)D"
    }
}
