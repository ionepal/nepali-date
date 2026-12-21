// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).
//
// The calendar logic of the picker, with no user interface: the 6-week grid, limits, range selection,
// typed input, labels and accessibility names. It uses only Foundation, so it works (and is tested) on every
// platform, Linux included. The SwiftUI and UIKit views draw what this model computes.

import Foundation
import IoNepalNepaliDate

// MARK: - Settings

/// Whether the picker chooses one date or a range (start and end, end ≥ start).
public enum NepaliDatePickerMode: String, CaseIterable, Sendable {
    /// One date.
    case single
    /// A start date and an end date.
    case range
}

/// A colour of a day decoration (a dot or the day number), as red, green, blue and alpha from 0 to 1.
///
/// The model has no user interface, so it has its own colour type; the SwiftUI layer turns it into a `Color`.
public struct NepaliDecorationColor: Hashable, Sendable {
    public var red: Double
    public var green: Double
    public var blue: Double
    public var alpha: Double

    /// A colour from components between 0 and 1.
    public init(red: Double, green: Double, blue: Double, alpha: Double = 1) {
        self.red = red
        self.green = green
        self.blue = blue
        self.alpha = alpha
    }

    /// A colour from `#RRGGBB` or `#RRGGBBAA` (the `#` is optional); `nil` for any other text.
    public init?(hex: String) {
        var text = hex.trimmingCharacters(in: .whitespacesAndNewlines)
        if text.hasPrefix("#") { text.removeFirst() }
        guard text.count == 6 || text.count == 8, text.allSatisfy({ $0.isHexDigit }),
              let raw = UInt64(text, radix: 16) else { return nil }
        let value: UInt64 = text.count == 6 ? ((raw << 8) | 0xFF) : raw
        self.init(red: Double((value >> 24) & 0xFF) / 255,
                  green: Double((value >> 16) & 0xFF) / 255,
                  blue: Double((value >> 8) & 0xFF) / 255,
                  alpha: Double(value & 0xFF) / 255)
    }

    /// Red, for holidays.
    public static let red = NepaliDecorationColor(red: 0.86, green: 0.15, blue: 0.15)
    /// Orange.
    public static let orange = NepaliDecorationColor(red: 0.95, green: 0.55, blue: 0.10)
    /// Green.
    public static let green = NepaliDecorationColor(red: 0.13, green: 0.60, blue: 0.30)
    /// Blue.
    public static let blue = NepaliDecorationColor(red: 0.15, green: 0.40, blue: 0.85)
    /// Purple.
    public static let purple = NepaliDecorationColor(red: 0.50, green: 0.25, blue: 0.75)
}

/// What `dayDecorator` returns for a day: a small label, a dot, a tooltip, and whether it is a holiday.
public struct NepaliDayDecoration: Equatable {
    /// A short text drawn under the day number (e.g. a festival name); keep it to a word.
    public var label: String?
    /// The colour of a small dot under the day number.
    public var dotColor: NepaliDecorationColor?
    /// A longer text: a tooltip on macOS and iPad pointers, and part of the accessibility name.
    public var tooltip: String?
    /// `true` to colour the day like a weekend day (a public holiday).
    public var isHoliday: Bool
    /// A colour for the day number, used instead of the theme colour (not for the selected day).
    public var textColor: NepaliDecorationColor?

    public init(label: String? = nil, dotColor: NepaliDecorationColor? = nil, tooltip: String? = nil,
                isHoliday: Bool = false, textColor: NepaliDecorationColor? = nil) {
        self.label = label
        self.dotColor = dotColor
        self.tooltip = tooltip
        self.isHoliday = isHoliday
        self.textColor = textColor
    }
}

/// The texts of the picker's buttons, placeholders and accessibility names in one language.
///
/// Built in for English, Nepali and Hindi (`forLanguage(_:)`). To change a text, copy one and set it:
/// `var s = NepaliDatePickerStrings.forLanguage(.en); s.today = "Now"`, then pass it in the configuration.
public struct NepaliDatePickerStrings: Equatable, Sendable {
    public var today: String
    public var clear: String
    public var cancel: String
    public var ok: String
    /// The field placeholder in single mode.
    public var placeholder: String
    /// The field placeholder in range mode.
    public var rangePlaceholder: String
    public var previousMonth: String
    public var nextMonth: String
    public var previousYear: String
    public var nextYear: String
    public var chooseMonth: String
    public var chooseYear: String
    public var openCalendar: String
    /// Added to the accessibility name of today.
    public var todayMarker: String
    /// Added to the accessibility name of the selected day.
    public var selected: String
    public var rangeStart: String
    public var rangeEnd: String
    public var inRange: String
    /// Added to the accessibility name of a day that cannot be chosen.
    public var unavailable: String
    /// Shown when typed text is not a date.
    public var invalidInput: String
    /// Shown when a typed date is outside the limits or disabled.
    public var unavailableInput: String

    /// The built-in texts of a language.
    public static func forLanguage(_ language: NepaliLanguage) -> NepaliDatePickerStrings {
        switch language {
        case .en: return english
        case .ne: return nepali
        case .hi: return hindi
        }
    }

    static let english = NepaliDatePickerStrings(
        today: "Today", clear: "Clear", cancel: "Cancel", ok: "OK",
        placeholder: "Select date", rangePlaceholder: "Select dates",
        previousMonth: "Previous month", nextMonth: "Next month",
        previousYear: "Previous year", nextYear: "Next year",
        chooseMonth: "Choose month", chooseYear: "Choose year", openCalendar: "Open calendar",
        todayMarker: "today", selected: "selected", rangeStart: "start of range", rangeEnd: "end of range",
        inRange: "in range", unavailable: "unavailable",
        invalidInput: "Enter a date as year-month-day, e.g. 2082-01-15",
        unavailableInput: "This date cannot be chosen")

    static let nepali = NepaliDatePickerStrings(
        today: "आज", clear: "हटाउनुहोस्", cancel: "रद्द गर्नुहोस्", ok: "ठीक छ",
        placeholder: "मिति छान्नुहोस्", rangePlaceholder: "मितिहरू छान्नुहोस्",
        previousMonth: "अघिल्लो महिना", nextMonth: "अर्को महिना",
        previousYear: "अघिल्लो वर्ष", nextYear: "अर्को वर्ष",
        chooseMonth: "महिना छान्नुहोस्", chooseYear: "वर्ष छान्नुहोस्", openCalendar: "पात्रो खोल्नुहोस्",
        todayMarker: "आज", selected: "छानिएको", rangeStart: "सुरु मिति", rangeEnd: "अन्तिम मिति",
        inRange: "अवधिभित्र", unavailable: "छान्न मिल्दैन",
        invalidInput: "मिति वर्ष-महिना-गते रूपमा लेख्नुहोस्, जस्तै २०८२-०१-१५",
        unavailableInput: "यो मिति छान्न मिल्दैन")

    static let hindi = NepaliDatePickerStrings(
        today: "आज", clear: "साफ़ करें", cancel: "रद्द करें", ok: "ठीक है",
        placeholder: "तिथि चुनें", rangePlaceholder: "तिथियाँ चुनें",
        previousMonth: "पिछला महीना", nextMonth: "अगला महीना",
        previousYear: "पिछला वर्ष", nextYear: "अगला वर्ष",
        chooseMonth: "महीना चुनें", chooseYear: "वर्ष चुनें", openCalendar: "कैलेंडर खोलें",
        todayMarker: "आज", selected: "चयनित", rangeStart: "अवधि का आरंभ", rangeEnd: "अवधि का अंत",
        inRange: "अवधि में", unavailable: "चुना नहीं जा सकता",
        invalidInput: "तिथि वर्ष-महीना-दिन रूप में लिखें, जैसे २०८२-०१-१५",
        unavailableInput: "यह तिथि चुनी नहीं जा सकती")
}

/// Every setting of the picker. All are optional; the defaults follow the picker specification.
///
/// The mode (single date or range) is chosen by the initializer of the view (`selection:` or
/// `rangeStart:rangeEnd:`), or by `NepaliDatePickerModel(mode:)`.
public struct NepaliDatePickerConfiguration {
    /// Month and weekday names, buttons and accessibility names. Default `.ne`.
    public var language: NepaliLanguage
    /// Devanagari digits in the grid, title and field; `nil` = `true` for `.ne` and `.hi`, `false` for `.en`.
    public var devanagariDigits: Bool?
    /// The first column of the grid: 0 = Sunday … 6 = Saturday. Default 0.
    public var firstDayOfWeek: Int
    /// Weekdays coloured as holidays (0 = Sunday … 6 = Saturday). Default `[6]` (Saturday).
    public var weekendDays: Set<Int>
    /// The earliest date that can be chosen; `nil` = the library's first date. Navigation stops there.
    public var minDate: NepaliDate?
    /// The latest date that can be chosen; `nil` = the library's last date. Navigation stops there.
    public var maxDate: NepaliDate?
    /// Return `true` for a day that cannot be chosen.
    public var isDateDisabled: ((NepaliDate) -> Bool)?
    /// Return a label, dot, tooltip or holiday flag for a day (holidays and events), or `nil`.
    public var dayDecorator: ((NepaliDate) -> NepaliDayDecoration?)?
    /// AD day numbers in the cells and the AD months in the title. Default `false`.
    public var showAdDates: Bool
    /// Show (and allow choosing) the leading and trailing days of the neighbouring months. Default `true`.
    public var showOtherMonths: Bool
    /// The Today footer button. Default `true`.
    public var showTodayButton: Bool
    /// The Clear footer button. Default `false`.
    public var showClearButton: Bool
    /// The library format pattern of the field. Default `d MMMM yyyy`.
    public var displayFormat: String
    /// The field placeholder; `nil` = the built-in text of the language.
    public var placeholder: String?
    /// Nothing can be changed and the picker is dimmed.
    public var disabled: Bool
    /// The value is shown and the months can be browsed, but nothing can be chosen.
    public var readOnly: Bool
    /// Other texts for buttons and accessibility names; `nil` = the built-in texts of the language.
    public var strings: NepaliDatePickerStrings?

    public init(language: NepaliLanguage = .ne,
                devanagariDigits: Bool? = nil,
                firstDayOfWeek: Int = 0,
                weekendDays: Set<Int> = [6],
                minDate: NepaliDate? = nil,
                maxDate: NepaliDate? = nil,
                isDateDisabled: ((NepaliDate) -> Bool)? = nil,
                dayDecorator: ((NepaliDate) -> NepaliDayDecoration?)? = nil,
                showAdDates: Bool = false,
                showOtherMonths: Bool = true,
                showTodayButton: Bool = true,
                showClearButton: Bool = false,
                displayFormat: String = "d MMMM yyyy",
                placeholder: String? = nil,
                disabled: Bool = false,
                readOnly: Bool = false,
                strings: NepaliDatePickerStrings? = nil) {
        self.language = language
        self.devanagariDigits = devanagariDigits
        self.firstDayOfWeek = firstDayOfWeek
        self.weekendDays = weekendDays
        self.minDate = minDate
        self.maxDate = maxDate
        self.isDateDisabled = isDateDisabled
        self.dayDecorator = dayDecorator
        self.showAdDates = showAdDates
        self.showOtherMonths = showOtherMonths
        self.showTodayButton = showTodayButton
        self.showClearButton = showClearButton
        self.displayFormat = displayFormat
        self.placeholder = placeholder
        self.disabled = disabled
        self.readOnly = readOnly
        self.strings = strings
    }
}

/// Anything that has a picker configuration, such as the model. Gives chainable setters, e.g.
/// `NepaliDatePickerModel(mode: .range).pickerLanguage(.en).firstDayOfWeek(1)`.
/// The SwiftUI views have the same setters as methods of their own.
public protocol NepaliDatePickerConfigurable {
    var configuration: NepaliDatePickerConfiguration { get set }
}

extension NepaliDatePickerConfigurable {
    private func changing(_ change: (inout NepaliDatePickerConfiguration) -> Void) -> Self {
        var copy = self
        change(&copy.configuration)
        return copy
    }

    /// `en`, `ne` or `hi`.
    public func pickerLanguage(_ language: NepaliLanguage) -> Self { return changing { $0.language = language } }
    /// Devanagari digits on or off (`nil` = the language default).
    public func devanagariDigits(_ on: Bool?) -> Self { return changing { $0.devanagariDigits = on } }
    /// 0 = Sunday … 6 = Saturday.
    public func firstDayOfWeek(_ weekday: Int) -> Self { return changing { $0.firstDayOfWeek = weekday } }
    /// Weekdays coloured as holidays.
    public func weekendDays(_ weekdays: Set<Int>) -> Self { return changing { $0.weekendDays = weekdays } }
    /// The earliest and latest dates that can be chosen (`nil` = the library limits).
    public func dateLimits(min: NepaliDate?, max: NepaliDate?) -> Self {
        return changing { $0.minDate = min; $0.maxDate = max }
    }
    /// Days for which `predicate` returns `true` cannot be chosen.
    public func isDateDisabled(_ predicate: @escaping (NepaliDate) -> Bool) -> Self {
        return changing { $0.isDateDisabled = predicate }
    }
    /// Labels, dots, tooltips and holidays for days.
    public func dayDecorator(_ decorator: @escaping (NepaliDate) -> NepaliDayDecoration?) -> Self {
        return changing { $0.dayDecorator = decorator }
    }
    /// AD day numbers in the cells and AD months in the title.
    public func showAdDates(_ on: Bool = true) -> Self { return changing { $0.showAdDates = on } }
    /// Days of the neighbouring months.
    public func showOtherMonths(_ on: Bool = true) -> Self { return changing { $0.showOtherMonths = on } }
    /// The Today and Clear footer buttons.
    public func footerButtons(today: Bool, clear: Bool) -> Self {
        return changing { $0.showTodayButton = today; $0.showClearButton = clear }
    }
    /// The library format pattern of the field, e.g. `"yyyy-MM-dd"`.
    public func displayFormat(_ pattern: String) -> Self { return changing { $0.displayFormat = pattern } }
    /// The field placeholder.
    public func pickerPlaceholder(_ text: String?) -> Self { return changing { $0.placeholder = text } }
    /// Dimmed; nothing can be changed.
    public func pickerDisabled(_ on: Bool = true) -> Self { return changing { $0.disabled = on } }
    /// Browsable, but nothing can be chosen.
    public func readOnly(_ on: Bool = true) -> Self { return changing { $0.readOnly = on } }
    /// Other button and accessibility texts.
    public func pickerStrings(_ strings: NepaliDatePickerStrings?) -> Self { return changing { $0.strings = strings } }
}

// MARK: - What the model computes

/// One day cell of the grid.
public struct NepaliCalendarDay: Equatable {
    /// The date of the cell.
    public let date: NepaliDate
    /// `false` for a leading or trailing day of a neighbouring month.
    public let isInDisplayedMonth: Bool
    public let isToday: Bool
    /// The selected date (single mode), or the start or end of the range.
    public let isSelected: Bool
    public let isRangeStart: Bool
    public let isRangeEnd: Bool
    /// Strictly between the start and the end of a complete range.
    public let isInRange: Bool
    /// One of `weekendDays`.
    public let isWeekend: Bool
    /// A weekend day or a day the decorator marks as a holiday.
    public let isHoliday: Bool
    /// Outside the limits or refused by `isDateDisabled`: shown faded, cannot be chosen.
    public let isDisabled: Bool
    /// The day number in the chosen digits.
    public let text: String
    /// The AD day number when `showAdDates` is on.
    public let adText: String?
    /// What `dayDecorator` returned.
    public let decoration: NepaliDayDecoration?
    /// E.g. "Monday, 1 Baisakh 2082" (plus "today", "selected", the decoration label, …).
    public let accessibilityLabel: String
}

/// One weekday column header.
public struct NepaliWeekdayHeader: Equatable {
    /// 0 = Sunday … 6 = Saturday.
    public let weekday: Int
    /// E.g. "Mon", "सोम".
    public let shortName: String
    /// E.g. "Monday", "सोमबार" (the accessibility name).
    public let name: String
    public let isWeekend: Bool
}

/// The result of reading typed text.
public enum NepaliDateInputResult: Equatable {
    /// Nothing typed (clears the value).
    case empty
    /// A date that can be chosen.
    case date(NepaliDate)
    /// Not a date in a form the library reads (`yyyy-MM-dd`, `yyyy/MM/dd`, `yyyy.MM.dd`, ASCII or Devanagari
    /// digits), or a date that does not exist.
    case invalid
    /// A real date outside `minDate` … `maxDate`.
    case outOfLimits(NepaliDate)
    /// A real date that `isDateDisabled` refuses.
    case unavailable(NepaliDate)
}

// MARK: - The model

/// The picker's state and rules, free of any user interface.
///
/// The SwiftUI views build one from their settings and bindings on every update; UIKit and custom UIs can
/// use it directly.
///
/// ```swift
/// var model = NepaliDatePickerModel(configuration: .init(language: .en), mode: .range)
/// model.select(try NepaliDate(year: 2082, month: 1, day: 10))
/// model.select(try NepaliDate(year: 2082, month: 1, day: 5))    // earlier: the two swap
/// model.rangeStart  // 2082-01-05
/// model.weeks       // 6 weeks of 7 cells, `nil` for hidden cells
/// ```
public struct NepaliDatePickerModel: NepaliDatePickerConfigurable {
    /// The pattern used when `displayFormat` is not a valid pattern.
    public static let defaultDisplayFormat = "d MMMM yyyy"
    /// The pattern of the accessibility name of a day.
    public static let accessibilityFormat = "EEEE, d MMMM yyyy"

    public var configuration: NepaliDatePickerConfiguration
    public let mode: NepaliDatePickerMode
    /// The selected date (single mode).
    public private(set) var value: NepaliDate?
    /// The start of the range (range mode).
    public private(set) var rangeStart: NepaliDate?
    /// The end of the range (range mode); `nil` while only the start is chosen.
    public private(set) var rangeEnd: NepaliDate?
    /// The day marked as today.
    public let today: NepaliDate
    /// The year of the month on screen.
    public private(set) var displayedYear: Int
    /// The month on screen (1 = Baisakh … 12 = Chaitra).
    public private(set) var displayedMonth: Int

    /// - Parameters:
    ///   - displayedYear, displayedMonth: the month to show; `nil` = the month of the value (or range start),
    ///     else of `today` clamped to the limits.
    ///   - today: the day marked as today (for tests); default `NepaliDate.today()`.
    public init(configuration: NepaliDatePickerConfiguration = NepaliDatePickerConfiguration(),
                mode: NepaliDatePickerMode = .single,
                value: NepaliDate? = nil,
                rangeStart: NepaliDate? = nil,
                rangeEnd: NepaliDate? = nil,
                today: NepaliDate = NepaliDate.today(),
                displayedYear: Int? = nil,
                displayedMonth: Int? = nil) {
        self.configuration = configuration
        self.mode = mode
        self.value = value
        if let start = rangeStart, let end = rangeEnd, end < start {
            self.rangeStart = end
            self.rangeEnd = start
        } else {
            self.rangeStart = rangeStart
            self.rangeEnd = rangeEnd
        }
        self.today = today
        self.displayedYear = today.year
        self.displayedMonth = today.month
        if let year = displayedYear, let month = displayedMonth, month >= 1, month <= 12 {
            setDisplayedIndex(NepaliDatePickerModel.monthIndex(NepaliDatePickerModel.clampYear(year), month))
        } else {
            let open = openingDate
            setDisplayedIndex(NepaliDatePickerModel.monthIndex(open.year, open.month))
        }
    }

    // MARK: Limits

    /// The earliest date that can be chosen (`minDate`, or the library's first date).
    public var minimumDate: NepaliDate {
        let low = configuration.minDate ?? NepaliDate.min
        let high = configuration.maxDate ?? NepaliDate.max
        return Swift.min(low, high)
    }

    /// The latest date that can be chosen (`maxDate`, or the library's last date).
    public var maximumDate: NepaliDate {
        let low = configuration.minDate ?? NepaliDate.min
        let high = configuration.maxDate ?? NepaliDate.max
        return Swift.max(low, high)
    }

    /// `date` moved into `minimumDate … maximumDate`.
    public func clamped(_ date: NepaliDate) -> NepaliDate {
        return Swift.min(Swift.max(date, minimumDate), maximumDate)
    }

    /// The date whose month is shown first: the value (or range start), else today clamped to the limits.
    public var openingDate: NepaliDate {
        let anchor: NepaliDate?
        switch mode {
        case .single: anchor = value
        case .range: anchor = rangeStart ?? rangeEnd
        }
        return anchor ?? clamped(today)
    }

    /// `true` if the date is outside the limits or refused by `isDateDisabled`.
    public func isDisabled(_ date: NepaliDate) -> Bool {
        if date < minimumDate || date > maximumDate { return true }
        if let check = configuration.isDateDisabled, check(date) { return true }
        return false
    }

    /// `true` if a tap on the date selects it (the picker is enabled, not read-only, and the day is not disabled).
    public func isSelectable(_ date: NepaliDate) -> Bool {
        return !configuration.disabled && !configuration.readOnly && !isDisabled(date)
    }

    // MARK: Navigation

    /// `year × 12 + month − 1` of the month on screen.
    public var displayedMonthIndex: Int {
        return NepaliDatePickerModel.monthIndex(displayedYear, displayedMonth)
    }

    private var minimumMonthIndex: Int {
        let d = minimumDate
        return NepaliDatePickerModel.monthIndex(d.year, d.month)
    }

    private var maximumMonthIndex: Int {
        let d = maximumDate
        return NepaliDatePickerModel.monthIndex(d.year, d.month)
    }

    public var canShowPreviousMonth: Bool { return displayedMonthIndex > minimumMonthIndex }
    public var canShowNextMonth: Bool { return displayedMonthIndex < maximumMonthIndex }
    public var canShowPreviousYear: Bool { return displayedYear > minimumDate.year }
    public var canShowNextYear: Bool { return displayedYear < maximumDate.year }

    /// Shows a month, clamped to the limits. Returns `true` if the month on screen changed.
    @discardableResult
    public mutating func showMonth(year: Int, month: Int) -> Bool {
        let before = displayedMonthIndex
        let m = Swift.min(Swift.max(month, 1), 12)
        setDisplayedIndex(NepaliDatePickerModel.monthIndex(NepaliDatePickerModel.clampYear(year), m))
        return displayedMonthIndex != before
    }

    @discardableResult
    public mutating func showPreviousMonth() -> Bool { return moveDisplayed(by: -1) }
    @discardableResult
    public mutating func showNextMonth() -> Bool { return moveDisplayed(by: 1) }
    /// The same month a year earlier (or the first allowed month of that year).
    @discardableResult
    public mutating func showPreviousYear() -> Bool { return moveDisplayed(by: -12) }
    /// The same month a year later (or the last allowed month of that year).
    @discardableResult
    public mutating func showNextYear() -> Bool { return moveDisplayed(by: 12) }

    /// `true` if any day of the month lies within the limits.
    public func isMonthAvailable(year: Int, month: Int) -> Bool {
        guard month >= 1 && month <= 12 else { return false }
        let index = NepaliDatePickerModel.monthIndex(NepaliDatePickerModel.clampYear(year), month)
        return year >= BsCalendar.firstYear && year <= BsCalendar.lastYear
            && index >= minimumMonthIndex && index <= maximumMonthIndex
    }

    /// The years of the year chooser.
    public var availableYears: ClosedRange<Int> {
        return minimumDate.year...maximumDate.year
    }

    private mutating func moveDisplayed(by months: Int) -> Bool {
        let before = displayedMonthIndex
        setDisplayedIndex(before + months)
        return displayedMonthIndex != before
    }

    private mutating func setDisplayedIndex(_ index: Int) {
        let clampedIndex = Swift.min(Swift.max(index, minimumMonthIndex), maximumMonthIndex)
        displayedYear = clampedIndex / 12
        displayedMonth = clampedIndex % 12 + 1
    }

    static func monthIndex(_ year: Int, _ month: Int) -> Int {
        return year * 12 + month - 1
    }

    static func clampYear(_ year: Int) -> Int {
        return Swift.min(Swift.max(year, BsCalendar.firstYear), BsCalendar.lastYear)
    }

    // MARK: Selection

    /// Selects a day. Single mode: it becomes the value. Range mode: the first tap sets the start, the second
    /// the end (if earlier than the start, the two swap), a third tap starts a new range.
    /// A day of another month also shows its month.
    /// - Returns: `false` (and nothing changes) if the day cannot be chosen.
    @discardableResult
    public mutating func select(_ date: NepaliDate) -> Bool {
        guard isSelectable(date) else { return false }
        switch mode {
        case .single:
            value = date
        case .range:
            if let start = rangeStart, rangeEnd == nil {
                if date < start {
                    rangeStart = date
                    rangeEnd = start
                } else {
                    rangeEnd = date
                }
            } else {
                rangeStart = date
                rangeEnd = nil
            }
        }
        if date.year != displayedYear || date.month != displayedMonth {
            showMonth(year: date.year, month: date.month)
        }
        return true
    }

    /// The Today button: selects today if it can be chosen, otherwise only shows its month (clamped).
    /// - Returns: `true` if today was selected.
    @discardableResult
    public mutating func selectToday() -> Bool {
        if select(today) {
            showMonth(year: today.year, month: today.month)
            return true
        }
        let target = clamped(today)
        showMonth(year: target.year, month: target.month)
        return false
    }

    /// The Clear button: removes the value or range. Returns `true` if something was removed.
    @discardableResult
    public mutating func clear() -> Bool {
        guard !configuration.disabled && !configuration.readOnly else { return false }
        let hadSelection = value != nil || rangeStart != nil || rangeEnd != nil
        value = nil
        rangeStart = nil
        rangeEnd = nil
        return hadSelection
    }

    // MARK: Typed input

    /// Reads typed text: `yyyy-MM-dd`, `yyyy/MM/dd` or `yyyy.MM.dd`, ASCII or Devanagari digits, and checks
    /// the limits and `isDateDisabled`.
    public func parseInput(_ text: String) -> NepaliDateInputResult {
        if text.trimmingCharacters(in: .whitespacesAndNewlines).isEmpty { return .empty }
        guard let date = try? NepaliDate.parse(text) else { return .invalid }
        if date < minimumDate || date > maximumDate { return .outOfLimits(date) }
        if let check = configuration.isDateDisabled, check(date) { return .unavailable(date) }
        return .date(date)
    }

    /// Reads typed text and, in single mode, applies it: a date becomes the value (and its month is shown),
    /// empty text clears the value; anything else changes nothing.
    @discardableResult
    public mutating func commitInput(_ text: String) -> NepaliDateInputResult {
        let result = parseInput(text)
        guard mode == .single, !configuration.disabled, !configuration.readOnly else { return result }
        switch result {
        case .empty:
            value = nil
        case .date(let date):
            value = date
            showMonth(year: date.year, month: date.month)
        case .invalid, .outOfLimits, .unavailable:
            break
        }
        return result
    }

    // MARK: Texts

    /// The texts of buttons and accessibility names (`configuration.strings` or the built-in ones).
    public var strings: NepaliDatePickerStrings {
        return configuration.strings ?? NepaliDatePickerStrings.forLanguage(configuration.language)
    }

    /// `true` if numbers are written in Devanagari digits.
    public var usesDevanagariDigits: Bool {
        return configuration.devanagariDigits ?? (configuration.language != .en)
    }

    /// `text` with its digits in the chosen script.
    public func localizeDigits(_ text: String) -> String {
        return usesDevanagariDigits ? BsCalendar.toDevanagari(text) : BsCalendar.toAsciiDigits(text)
    }

    /// A number in the chosen digits.
    public func number(_ n: Int) -> String {
        return localizeDigits(String(n))
    }

    /// The name of a month (1 = Baisakh) in the chosen language.
    public func monthName(_ month: Int) -> String {
        let names = BsCalendar.monthNames(configuration.language)
        return names[Swift.min(Swift.max(month, 1), 12) - 1]
    }

    /// The title of the month on screen, e.g. "Baisakh 2082", "वैशाख २०८२".
    public var title: String {
        return monthName(displayedMonth) + " " + number(displayedYear)
    }

    /// The AD months of the month on screen when `showAdDates` is on, e.g. "Apr–May 2025",
    /// "Dec 2025–Jan 2026"; otherwise `nil`.
    public var adTitle: String? {
        guard configuration.showAdDates,
              let first = try? NepaliDate(year: displayedYear, month: displayedMonth, day: 1) else { return nil }
        let a = first.ad
        let b = first.lastDayOfMonth.ad
        let names = AdMonthNames.names(configuration.language)
        let text: String
        if a.year == b.year && a.month == b.month {
            text = "\(names[a.month - 1]) \(a.year)"
        } else if a.year == b.year {
            text = "\(names[a.month - 1])–\(names[b.month - 1]) \(a.year)"
        } else {
            text = "\(names[a.month - 1]) \(a.year)–\(names[b.month - 1]) \(b.year)"
        }
        return localizeDigits(text)
    }

    /// The first column of the grid (0 = Sunday … 6 = Saturday).
    public var firstWeekday: Int {
        return ((configuration.firstDayOfWeek % 7) + 7) % 7
    }

    /// The 7 column headers, starting with `firstDayOfWeek`.
    public var weekdayHeaders: [NepaliWeekdayHeader] {
        let lang = configuration.language
        let short = BsCalendar.weekdayShortNames(lang)
        let full = BsCalendar.weekdayNames(lang)
        let first = firstWeekday
        return (0..<7).map { (offset: Int) -> NepaliWeekdayHeader in
            let weekday = (first + offset) % 7
            return NepaliWeekdayHeader(weekday: weekday, shortName: short[weekday], name: full[weekday],
                                       isWeekend: configuration.weekendDays.contains(weekday))
        }
    }

    /// A date written with a pattern (default `displayFormat`) in the chosen language and digits.
    /// An invalid pattern falls back to `d MMMM yyyy`.
    public func format(_ date: NepaliDate, pattern: String? = nil) -> String {
        let lang = configuration.language
        let text = (try? date.format(pattern ?? configuration.displayFormat, lang))
            ?? (try? date.format(NepaliDatePickerModel.defaultDisplayFormat, lang))
            ?? date.description
        return localizeDigits(text)
    }

    /// The field text: the value, or "start – end" in range mode; `nil` if nothing is selected.
    public var displayText: String? {
        switch mode {
        case .single:
            guard let date = value else { return nil }
            return format(date)
        case .range:
            guard let start = rangeStart else { return nil }
            guard let end = rangeEnd else { return format(start) + " – " }
            return format(start) + " – " + format(end)
        }
    }

    /// The field placeholder (`configuration.placeholder` or the built-in text).
    public var placeholder: String {
        if let text = configuration.placeholder { return text }
        return mode == .range ? strings.rangePlaceholder : strings.placeholder
    }

    // MARK: Grid

    /// The month on screen as 6 weeks of 7 cells, starting with `firstDayOfWeek`. A cell is `nil` when it is
    /// hidden: a day of another month while `showOtherMonths` is off, or a day outside the library's range.
    public var weeks: [[NepaliCalendarDay?]] {
        guard let first = try? NepaliDate(year: displayedYear, month: displayedMonth, day: 1) else { return [] }
        let lead = (first.weekday - firstWeekday + 7) % 7
        let startJdn = first.jdn - lead
        var rows: [[NepaliCalendarDay?]] = []
        rows.reserveCapacity(6)
        for row in 0..<6 {
            var cells: [NepaliCalendarDay?] = []
            cells.reserveCapacity(7)
            for column in 0..<7 {
                guard let date = try? NepaliDate(jdn: startJdn + row * 7 + column) else {
                    cells.append(nil)
                    continue
                }
                let inMonth = date.year == displayedYear && date.month == displayedMonth
                if !inMonth && !configuration.showOtherMonths {
                    cells.append(nil)
                } else {
                    cells.append(day(for: date, inDisplayedMonth: inMonth))
                }
            }
            rows.append(cells)
        }
        return rows
    }

    /// The cell of any date (its state, texts and accessibility name).
    public func day(for date: NepaliDate, inDisplayedMonth: Bool? = nil) -> NepaliCalendarDay {
        let inMonth = inDisplayedMonth ?? (date.year == displayedYear && date.month == displayedMonth)
        let decoration = configuration.dayDecorator?(date)
        var isSelected = false
        var isRangeStart = false
        var isRangeEnd = false
        var isInRange = false
        switch mode {
        case .single:
            isSelected = value == date
        case .range:
            isRangeStart = rangeStart == date
            isRangeEnd = rangeEnd == date
            isSelected = isRangeStart || isRangeEnd
            if let start = rangeStart, let end = rangeEnd {
                isInRange = date > start && date < end
            }
        }
        let isToday = date == today
        let isWeekend = configuration.weekendDays.contains(date.weekday)
        let isDisabled = self.isDisabled(date)

        let s = strings
        var parts = [format(date, pattern: NepaliDatePickerModel.accessibilityFormat)]
        if isToday { parts.append(s.todayMarker) }
        if isRangeStart {
            parts.append(s.rangeStart)
        } else if isRangeEnd {
            parts.append(s.rangeEnd)
        } else if isSelected {
            parts.append(s.selected)
        }
        if isInRange { parts.append(s.inRange) }
        if let label = decoration?.label, !label.isEmpty { parts.append(label) }
        if let tooltip = decoration?.tooltip, !tooltip.isEmpty, tooltip != decoration?.label { parts.append(tooltip) }
        if isDisabled { parts.append(s.unavailable) }

        return NepaliCalendarDay(
            date: date,
            isInDisplayedMonth: inMonth,
            isToday: isToday,
            isSelected: isSelected,
            isRangeStart: isRangeStart,
            isRangeEnd: isRangeEnd,
            isInRange: isInRange,
            isWeekend: isWeekend,
            isHoliday: isWeekend || (decoration?.isHoliday ?? false),
            isDisabled: isDisabled,
            text: number(date.day),
            adText: configuration.showAdDates ? number(date.ad.day) : nil,
            decoration: decoration,
            accessibilityLabel: parts.joined(separator: ", "))
    }

    /// The accessibility name of a date, e.g. "Monday, 1 Baisakh 2082".
    public func accessibilityLabel(for date: NepaliDate) -> String {
        return day(for: date).accessibilityLabel
    }
}

/// AD month names for the title when `showAdDates` is on.
enum AdMonthNames {
    static let en = ["Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec"]
    static let ne = ["जनवरी", "फेब्रुअरी", "मार्च", "अप्रिल", "मे", "जुन", "जुलाई", "अगस्ट", "सेप्टेम्बर", "अक्टोबर", "नोभेम्बर", "डिसेम्बर"]
    static let hi = ["जनवरी", "फ़रवरी", "मार्च", "अप्रैल", "मई", "जून", "जुलाई", "अगस्त", "सितंबर", "अक्टूबर", "नवंबर", "दिसंबर"]

    static func names(_ language: NepaliLanguage) -> [String] {
        switch language {
        case .en: return en
        case .ne: return ne
        case .hi: return hi
        }
    }
}
