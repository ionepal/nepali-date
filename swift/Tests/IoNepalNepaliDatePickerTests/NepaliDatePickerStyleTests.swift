// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).
//
// Theme settings reach what the calendar draws (SwiftUI platforms only).

#if canImport(SwiftUI) && (os(iOS) || os(macOS))
import Foundation
import SwiftUI
import XCTest
import IoNepalNepaliDate
import IoNepalNepaliDatePicker

final class NepaliDatePickerStyleTests: XCTestCase {
    private func bs(_ year: Int, _ month: Int, _ day: Int) throws -> NepaliDate {
        return try NepaliDate(year: year, month: month, day: day)
    }

    func testThemeReachesTheDayCells() throws {
        guard #available(iOS 14.0, macOS 11.0, *) else {
            throw XCTSkip("the SwiftUI picker needs iOS 14 or macOS 11")
        }
        let style = NepaliDatePickerStyle(primaryColor: .red,
                                          onPrimaryColor: .yellow,
                                          textColor: .black,
                                          mutedTextColor: .gray,
                                          weekendColor: .orange,
                                          disabledColor: .purple,
                                          rangeColor: .green,
                                          todayBorderColor: .blue)
        var configuration = NepaliDatePickerConfiguration(language: .en)
        configuration.maxDate = try bs(2082, 1, 25)
        configuration.dayDecorator = { date in
            date.day == 2 ? NepaliDayDecoration(label: "Event", dotColor: .green, textColor: .blue) : nil
        }
        var model = NepaliDatePickerModel(configuration: configuration, mode: .range, today: try bs(2082, 1, 15),
                                          displayedYear: 2082, displayedMonth: 1)
        XCTAssertTrue(model.select(try bs(2082, 1, 10)))
        XCTAssertTrue(model.select(try bs(2082, 1, 20)))

        let start = style.dayAppearance(for: model.day(for: try bs(2082, 1, 10)))
        XCTAssertEqual(start.background, Color.red)
        XCTAssertEqual(start.foreground, Color.yellow)
        XCTAssertNil(start.border)

        let inside = style.dayAppearance(for: model.day(for: try bs(2082, 1, 12)))
        XCTAssertEqual(inside.background, Color.green)
        XCTAssertEqual(inside.foreground, Color.black)

        let today = style.dayAppearance(for: model.day(for: try bs(2082, 1, 15)))
        XCTAssertEqual(today.border, Color.blue)
        XCTAssertEqual(today.background, Color.green, "today lies inside the range")

        let saturday = style.dayAppearance(for: model.day(for: try bs(2082, 1, 6)))
        XCTAssertEqual(saturday.foreground, Color.orange)
        XCTAssertEqual(saturday.background, Color.clear)

        let disabled = style.dayAppearance(for: model.day(for: try bs(2082, 1, 26)))
        XCTAssertEqual(disabled.foreground, Color.purple)

        let otherMonth = style.dayAppearance(for: model.day(for: try bs(2081, 12, 31)))
        XCTAssertEqual(otherMonth.foreground, Color.gray)

        let decorated = style.dayAppearance(for: model.day(for: try bs(2082, 1, 2)))
        XCTAssertEqual(decorated.foreground, NepaliDecorationColor.blue.color)
        XCTAssertEqual(decorated.dot, NepaliDecorationColor.green.color)
    }

    func testStyleDefaultsAndPresets() throws {
        guard #available(iOS 14.0, macOS 11.0, *) else {
            throw XCTSkip("the SwiftUI picker needs iOS 14 or macOS 11")
        }
        let automatic = NepaliDatePickerStyle.automatic
        XCTAssertEqual(automatic.primaryColor, Color.accentColor)
        XCTAssertEqual(automatic.todayBorderColor, Color.accentColor)
        XCTAssertEqual(automatic.cellSize, 44, "44 pt touch targets by default")
        XCTAssertNil(automatic.fontFamily)

        let accent = NepaliDatePickerStyle(accentColor: .pink)
        XCTAssertEqual(accent.primaryColor, Color.pink)
        XCTAssertEqual(accent.todayBorderColor, Color.pink)

        let light = NepaliDatePickerStyle.light()
        let dark = NepaliDatePickerStyle.dark()
        XCTAssertEqual(light.backgroundColor, Color.white)
        XCTAssertNotEqual(light.backgroundColor, dark.backgroundColor)
        XCTAssertNotEqual(light.textColor, dark.textColor)

        var custom = NepaliDatePickerStyle(borderRadius: 4, cellSize: 52, fontFamily: "Mukta", fontSize: 18)
        XCTAssertEqual(custom.borderRadius, 4)
        XCTAssertEqual(custom.cellSize, 52)
        XCTAssertEqual(custom.fontFamily, "Mukta")
        XCTAssertEqual(custom.fontSize, 18)
        custom.elevation = 6
        XCTAssertEqual(custom.elevation, 6)
    }
}
#endif
