// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).

#if canImport(SwiftUI) && (os(iOS) || os(macOS))
import SwiftUI
import IoNepalNepaliDate

/// An inline Bikram Sambat calendar: a month title with previous/next buttons, weekday headers and a 6-week
/// grid. Tap the title to choose a month, tap it again to choose a year.
///
/// ```swift
/// @State private var date: NepaliDate? = nil
/// NepaliCalendarView(selection: $date, configuration: .init(language: .en, showAdDates: true))
///
/// @State private var from: NepaliDate? = nil
/// @State private var to: NepaliDate? = nil
/// NepaliCalendarView(rangeStart: $from, rangeEnd: $to)
/// ```
@available(iOS 14.0, macOS 11.0, *)
public struct NepaliCalendarView: View {
    private enum Page {
        case days
        case months
        case years
    }

    private enum Selection {
        case single(Binding<NepaliDate?>)
        case range(Binding<NepaliDate?>, Binding<NepaliDate?>)
    }

    /// Every setting except the style (see `NepaliDatePickerConfiguration`).
    public var configuration: NepaliDatePickerConfiguration
    private let selection: Selection
    private let onMonthChange: ((Int, Int) -> Void)?
    private let onCancel: (() -> Void)?
    private let onConfirm: (() -> Void)?

    @Environment(\.nepaliDatePickerStyle) private var style
    @ScaledMetric(relativeTo: .body) private var scale: CGFloat = 1
    @State private var displayedMonthIndex: Int? = nil
    @State private var page: Page = .days

    /// A calendar that chooses one date.
    /// - Parameters:
    ///   - selection: the chosen date (`nil` = none).
    ///   - onMonthChange: called with (year, month) when another month is shown.
    ///   - onCancel, onConfirm: when given, the footer shows Cancel / OK buttons that call them (for dialogs).
    public init(selection: Binding<NepaliDate?>,
                configuration: NepaliDatePickerConfiguration = NepaliDatePickerConfiguration(),
                onMonthChange: ((Int, Int) -> Void)? = nil,
                onCancel: (() -> Void)? = nil,
                onConfirm: (() -> Void)? = nil) {
        self.selection = .single(selection)
        self.configuration = configuration
        self.onMonthChange = onMonthChange
        self.onCancel = onCancel
        self.onConfirm = onConfirm
    }

    /// A calendar that chooses a range: the first tap sets the start, the second the end (an earlier day
    /// swaps them), a third tap starts a new range.
    public init(rangeStart: Binding<NepaliDate?>,
                rangeEnd: Binding<NepaliDate?>,
                configuration: NepaliDatePickerConfiguration = NepaliDatePickerConfiguration(),
                onMonthChange: ((Int, Int) -> Void)? = nil,
                onCancel: (() -> Void)? = nil,
                onConfirm: (() -> Void)? = nil) {
        self.selection = .range(rangeStart, rangeEnd)
        self.configuration = configuration
        self.onMonthChange = onMonthChange
        self.onCancel = onCancel
        self.onConfirm = onConfirm
    }

    // MARK: - Model

    private var currentModel: NepaliDatePickerModel {
        let year: Int? = displayedMonthIndex.map { $0 / 12 }
        let month: Int? = displayedMonthIndex.map { $0 % 12 + 1 }
        switch selection {
        case .single(let value):
            return NepaliDatePickerModel(configuration: configuration, mode: .single, value: value.wrappedValue,
                                         displayedYear: year, displayedMonth: month)
        case .range(let start, let end):
            return NepaliDatePickerModel(configuration: configuration, mode: .range,
                                         rangeStart: start.wrappedValue, rangeEnd: end.wrappedValue,
                                         displayedYear: year, displayedMonth: month)
        }
    }

    private var isInteractive: Bool {
        return !configuration.disabled && !configuration.readOnly
    }

    // MARK: - Sizes and fonts

    private var cellHeight: CGFloat { return style.cellSize * scale }
    private var minimumTarget: CGFloat { return Swift.max(44, style.cellSize) * scale }
    private var highlightRadius: CGFloat { return Swift.min(style.borderRadius, cellHeight / 2) }
    private var titleFont: Font {
        return style.titleFont ?? style.font(size: style.fontSize + 1, weight: .semibold, scale: scale)
    }
    private var dayFont: Font { return style.dayFont ?? style.font(size: style.fontSize, weight: .regular, scale: scale) }
    private var weekdayFont: Font {
        return style.weekdayFont ?? style.font(size: style.fontSize * 0.8, weight: .medium, scale: scale)
    }
    private var smallFont: Font {
        return style.smallFont ?? style.font(size: style.fontSize * 0.62, weight: .regular, scale: scale)
    }
    private var buttonFont: Font {
        return style.buttonFont ?? style.font(size: style.fontSize, weight: .medium, scale: scale)
    }

    // MARK: - Body

    public var body: some View {
        let model = currentModel
        return VStack(spacing: 6) {
            header(model)
            pageContent(model)
                .frame(minHeight: cellHeight * 6 + 24, alignment: .top)
            footer(model)
        }
        .padding(8)
        .background(RoundedRectangle(cornerRadius: style.borderRadius, style: .continuous).fill(style.backgroundColor))
        .overlay(RoundedRectangle(cornerRadius: style.borderRadius, style: .continuous)
            .stroke(style.borderWidth > 0 ? style.borderColor : Color.clear, lineWidth: Swift.max(style.borderWidth, 0)))
        .shadow(color: style.elevation > 0 ? style.shadowColor : Color.clear,
                radius: style.elevation, x: 0, y: style.elevation / 2)
        .opacity(configuration.disabled ? 0.55 : 1)
        .disabled(configuration.disabled)
        .accessibilityElement(children: .contain)
    }

    // MARK: - Header

    private func header(_ model: NepaliDatePickerModel) -> some View {
        let strings = model.strings
        let backEnabled: Bool
        let forwardEnabled: Bool
        let backLabel: String
        let forwardLabel: String
        let titleText: String
        let titleHint: String
        switch page {
        case .days:
            backEnabled = model.canShowPreviousMonth
            forwardEnabled = model.canShowNextMonth
            backLabel = strings.previousMonth
            forwardLabel = strings.nextMonth
            titleText = model.title
            titleHint = strings.chooseMonth
        case .months:
            backEnabled = model.canShowPreviousYear
            forwardEnabled = model.canShowNextYear
            backLabel = strings.previousYear
            forwardLabel = strings.nextYear
            titleText = model.number(model.displayedYear)
            titleHint = strings.chooseYear
        case .years:
            backEnabled = false
            forwardEnabled = false
            backLabel = strings.previousYear
            forwardLabel = strings.nextYear
            titleText = strings.chooseYear
            titleHint = model.title
        }
        let adTitle: String? = page == .days ? model.adTitle : nil
        let showArrows = page != .years

        return HStack(spacing: 0) {
            navigationButton(systemImage: "chevron.left", label: backLabel, enabled: backEnabled, visible: showArrows) {
                self.move(by: -1)
            }
            Spacer(minLength: 0)
            Button(action: { self.titleTapped() }) {
                VStack(spacing: 1) {
                    Text(titleText)
                        .font(titleFont)
                        .foregroundColor(style.textColor)
                        .lineLimit(1)
                        .minimumScaleFactor(0.7)
                    if let adTitle = adTitle {
                        Text(adTitle)
                            .font(smallFont)
                            .foregroundColor(style.mutedTextColor)
                            .lineLimit(1)
                            .minimumScaleFactor(0.7)
                    }
                }
                .padding(.horizontal, 8)
                .frame(minHeight: minimumTarget)
                .contentShape(Rectangle())
            }
            .buttonStyle(PlainButtonStyle())
            .accessibilityLabel(Text(adTitle.map { titleText + ", " + $0 } ?? titleText))
            .accessibilityHint(Text(titleHint))
            Spacer(minLength: 0)
            navigationButton(systemImage: "chevron.right", label: forwardLabel, enabled: forwardEnabled, visible: showArrows) {
                self.move(by: 1)
            }
        }
        .background(RoundedRectangle(cornerRadius: highlightRadius, style: .continuous).fill(style.surfaceColor))
    }

    private func navigationButton(systemImage: String, label: String, enabled: Bool, visible: Bool,
                                  action: @escaping () -> Void) -> some View {
        return Button(action: action) {
            Image(systemName: systemImage)
                .font(titleFont)
                .foregroundColor(enabled ? style.primaryColor : style.disabledColor)
                .frame(minWidth: minimumTarget, minHeight: minimumTarget)
                .contentShape(Rectangle())
        }
        .buttonStyle(PlainButtonStyle())
        .disabled(!enabled || !visible)
        .opacity(visible ? 1 : 0)
        .accessibilityLabel(Text(label))
        .accessibilityHidden(!visible)
    }

    // MARK: - Pages

    @ViewBuilder
    private func pageContent(_ model: NepaliDatePickerModel) -> some View {
        switch page {
        case .days:
            VStack(spacing: 2) {
                weekdayRow(model)
                dayGrid(model)
            }
        case .months:
            monthGrid(model)
        case .years:
            yearGrid(model)
        }
    }

    private func weekdayRow(_ model: NepaliDatePickerModel) -> some View {
        let headers = model.weekdayHeaders
        return HStack(spacing: 2) {
            ForEach(headers, id: \.weekday) { header in
                Text(header.shortName)
                    .font(weekdayFont)
                    .foregroundColor(header.isWeekend ? style.weekendColor : style.mutedTextColor)
                    .lineLimit(1)
                    .minimumScaleFactor(0.6)
                    .frame(maxWidth: .infinity, minHeight: 24)
                    .accessibilityLabel(Text(header.name))
            }
        }
        .accessibilityElement(children: .contain)
    }

    private func dayGrid(_ model: NepaliDatePickerModel) -> some View {
        let weeks = model.weeks
        let enabled = isInteractive
        let cellStyle = style
        let height = cellHeight
        let radius = highlightRadius
        let numberFont = dayFont
        let detailFont = smallFont
        return VStack(spacing: 2) {
            ForEach(0..<weeks.count, id: \.self) { row in
                HStack(spacing: 2) {
                    ForEach(0..<weeks[row].count, id: \.self) { column in
                        NepaliDayCell(day: weeks[row][column], style: cellStyle, height: height, radius: radius,
                                      dayFont: numberFont, smallFont: detailFont, enabled: enabled,
                                      action: { date in self.dayTapped(date) })
                    }
                }
            }
        }
    }

    private func monthGrid(_ model: NepaliDatePickerModel) -> some View {
        let columns = Array(repeating: GridItem(.flexible(), spacing: 4), count: 3)
        let year = model.displayedYear
        let current = model.displayedMonth
        return LazyVGrid(columns: columns, spacing: 4) {
            ForEach(Array(1...12), id: \.self) { month in
                self.choiceButton(text: model.monthName(month), isCurrent: month == current,
                                  enabled: model.isMonthAvailable(year: year, month: month)) {
                    self.monthChosen(month)
                }
            }
        }
    }

    private func yearGrid(_ model: NepaliDatePickerModel) -> some View {
        let columns = Array(repeating: GridItem(.flexible(), spacing: 4), count: 4)
        let years = Array(model.availableYears)
        let current = model.displayedYear
        return ScrollViewReader { proxy in
            ScrollView(.vertical, showsIndicators: true) {
                LazyVGrid(columns: columns, spacing: 4) {
                    ForEach(years, id: \.self) { year in
                        self.choiceButton(text: model.number(year), isCurrent: year == current, enabled: true) {
                            self.yearChosen(year)
                        }
                        .id(year)
                    }
                }
            }
            .frame(height: self.cellHeight * 6 + 12)
            .onAppear {
                proxy.scrollTo(current, anchor: .center)
            }
        }
    }

    private func choiceButton(text: String, isCurrent: Bool, enabled: Bool,
                              action: @escaping () -> Void) -> some View {
        return Button(action: action) {
            Text(text)
                .font(dayFont)
                .foregroundColor(isCurrent ? style.onPrimaryColor : (enabled ? style.textColor : style.disabledColor))
                .lineLimit(1)
                .minimumScaleFactor(0.6)
                .frame(maxWidth: .infinity, minHeight: minimumTarget)
                .background(RoundedRectangle(cornerRadius: highlightRadius, style: .continuous)
                    .fill(isCurrent ? style.primaryColor : Color.clear))
                .contentShape(Rectangle())
        }
        .buttonStyle(PlainButtonStyle())
        .disabled(!enabled)
        .accessibilityAddTraits(isCurrent ? .isSelected : [])
    }

    // MARK: - Footer

    @ViewBuilder
    private func footer(_ model: NepaliDatePickerModel) -> some View {
        if configuration.showTodayButton || configuration.showClearButton || onCancel != nil || onConfirm != nil {
            HStack(spacing: 4) {
                if configuration.showTodayButton {
                    footerButton(model.strings.today, prominent: false) { self.todayTapped() }
                }
                if configuration.showClearButton {
                    footerButton(model.strings.clear, prominent: false) { self.clearTapped() }
                        .disabled(!isInteractive)
                }
                Spacer(minLength: 0)
                if let cancel = onCancel {
                    footerButton(model.strings.cancel, prominent: false, action: cancel)
                }
                if let confirm = onConfirm {
                    footerButton(model.strings.ok, prominent: true, action: confirm)
                        .disabled(!isInteractive)
                }
            }
        }
    }

    private func footerButton(_ title: String, prominent: Bool, action: @escaping () -> Void) -> some View {
        return Button(action: action) {
            Text(title)
                .font(prominent ? buttonFont.weight(.semibold) : buttonFont)
                .foregroundColor(prominent ? style.onPrimaryColor : style.primaryColor)
                .lineLimit(1)
                .padding(.horizontal, 12)
                .frame(minWidth: minimumTarget, minHeight: minimumTarget)
                .background(RoundedRectangle(cornerRadius: highlightRadius, style: .continuous)
                    .fill(prominent ? style.primaryColor : Color.clear))
                .contentShape(Rectangle())
        }
        .buttonStyle(PlainButtonStyle())
    }

    // MARK: - Actions

    private func show(_ updated: NepaliDatePickerModel, previous: NepaliDatePickerModel) {
        displayedMonthIndex = updated.displayedMonthIndex
        if updated.displayedMonthIndex != previous.displayedMonthIndex {
            onMonthChange?(updated.displayedYear, updated.displayedMonth)
        }
    }

    private func write(_ updated: NepaliDatePickerModel) {
        switch selection {
        case .single(let value):
            value.wrappedValue = updated.value
        case .range(let start, let end):
            start.wrappedValue = updated.rangeStart
            end.wrappedValue = updated.rangeEnd
        }
    }

    private func move(by step: Int) {
        let model = currentModel
        var updated = model
        switch page {
        case .days:
            if step < 0 { updated.showPreviousMonth() } else { updated.showNextMonth() }
        case .months:
            if step < 0 { updated.showPreviousYear() } else { updated.showNextYear() }
        case .years:
            return
        }
        show(updated, previous: model)
    }

    private func titleTapped() {
        switch page {
        case .days: page = .months
        case .months: page = .years
        case .years: page = .days
        }
    }

    private func monthChosen(_ month: Int) {
        let model = currentModel
        var updated = model
        updated.showMonth(year: model.displayedYear, month: month)
        show(updated, previous: model)
        page = .days
    }

    private func yearChosen(_ year: Int) {
        let model = currentModel
        var updated = model
        updated.showMonth(year: year, month: model.displayedMonth)
        show(updated, previous: model)
        page = .months
    }

    private func dayTapped(_ date: NepaliDate) {
        let model = currentModel
        var updated = model
        guard updated.select(date) else { return }
        write(updated)
        show(updated, previous: model)
    }

    private func todayTapped() {
        let model = currentModel
        var updated = model
        if updated.selectToday() {
            write(updated)
        }
        page = .days
        show(updated, previous: model)
    }

    private func clearTapped() {
        let model = currentModel
        var updated = model
        if updated.clear() {
            write(updated)
        }
    }
}

/// One day cell: a button with the day number, the optional AD number, label and dot.
@available(iOS 14.0, macOS 11.0, *)
struct NepaliDayCell: View {
    let day: NepaliCalendarDay?
    let style: NepaliDatePickerStyle
    let height: CGFloat
    let radius: CGFloat
    let dayFont: Font
    let smallFont: Font
    let enabled: Bool
    let action: (NepaliDate) -> Void

    @ViewBuilder
    var body: some View {
        if let day = day {
            dayButton(day)
        } else {
            Color.clear
                .frame(maxWidth: .infinity, minHeight: height)
                .accessibilityHidden(true)
        }
    }

    private func dayButton(_ day: NepaliCalendarDay) -> some View {
        let look = style.dayAppearance(for: day)
        let date = day.date
        let tap = action
        return Button(action: { tap(date) }) {
            ZStack {
                RoundedRectangle(cornerRadius: radius, style: .continuous)
                    .fill(look.background)
                if let border = look.border {
                    RoundedRectangle(cornerRadius: radius, style: .continuous)
                        .strokeBorder(border, lineWidth: 1.5)
                }
                VStack(spacing: 0) {
                    Text(day.text)
                        .font(dayFont.weight(look.fontWeight))
                        .foregroundColor(look.foreground)
                        .lineLimit(1)
                        .minimumScaleFactor(0.6)
                    if let adText = day.adText {
                        Text(adText)
                            .font(smallFont)
                            .foregroundColor(look.secondaryForeground)
                            .lineLimit(1)
                    }
                    if let label = day.decoration?.label, !label.isEmpty {
                        Text(label)
                            .font(smallFont)
                            .foregroundColor(look.secondaryForeground)
                            .lineLimit(1)
                            .minimumScaleFactor(0.5)
                    }
                    if let dot = look.dot {
                        Circle()
                            .fill(dot)
                            .frame(width: 5, height: 5)
                    }
                }
                .padding(.vertical, 2)
            }
            .frame(maxWidth: .infinity, minHeight: height)
            .contentShape(Rectangle())
        }
        .buttonStyle(PlainButtonStyle())
        .disabled(!enabled || day.isDisabled)
        .help(day.decoration?.tooltip ?? "")
        .accessibilityLabel(Text(day.accessibilityLabel))
        .accessibilityAddTraits(day.isSelected ? .isSelected : [])
    }
}
#endif
