// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).

#if canImport(SwiftUI) && (os(iOS) || os(macOS))
import SwiftUI
import IoNepalNepaliDate

/// A compact field that shows the chosen date (with `displayFormat`) and opens the calendar in a popover
/// (a sheet on iPhone) with Cancel / OK buttons.
///
/// ```swift
/// @State private var date: NepaliDate? = nil
/// NepaliDatePicker(selection: $date, configuration: .init(language: .en))
///
/// // typed dates as well (yyyy-MM-dd, yyyy/MM/dd, Devanagari digits):
/// NepaliDatePicker(selection: $date, allowsTextInput: true)
///
/// // a range:
/// NepaliDatePicker(rangeStart: $from, rangeEnd: $to)
/// ```
@available(iOS 14.0, macOS 11.0, *)
public struct NepaliDatePicker: View {
    /// Every setting except the style (see `NepaliDatePickerConfiguration`).
    public var configuration: NepaliDatePickerConfiguration
    private let mode: NepaliDatePickerMode
    private let value: Binding<NepaliDate?>
    private let rangeStart: Binding<NepaliDate?>
    private let rangeEnd: Binding<NepaliDate?>
    private let allowsTextInput: Bool
    private let onOpen: (() -> Void)?
    private let onClose: (() -> Void)?
    private let onMonthChange: ((Int, Int) -> Void)?

    @Environment(\.nepaliDatePickerStyle) private var style
    @ScaledMetric(relativeTo: .body) private var scale: CGFloat = 1
    @State private var isPresented = false
    @State private var text = ""
    @State private var inputProblem: String? = nil

    /// A field for one date.
    /// - Parameters:
    ///   - selection: the chosen date (`nil` = none).
    ///   - allowsTextInput: also accept typed dates (`yyyy-MM-dd`, `yyyy/MM/dd`, `yyyy.MM.dd`, ASCII or
    ///     Devanagari digits); the calendar opens from the button at the end of the field.
    ///   - onOpen, onClose: called when the calendar opens and closes.
    ///   - onMonthChange: called with (year, month) when the calendar shows another month.
    public init(selection: Binding<NepaliDate?>,
                configuration: NepaliDatePickerConfiguration = NepaliDatePickerConfiguration(),
                allowsTextInput: Bool = false,
                onOpen: (() -> Void)? = nil,
                onClose: (() -> Void)? = nil,
                onMonthChange: ((Int, Int) -> Void)? = nil) {
        self.configuration = configuration
        self.mode = .single
        self.value = selection
        self.rangeStart = Binding.constant(nil)
        self.rangeEnd = Binding.constant(nil)
        self.allowsTextInput = allowsTextInput
        self.onOpen = onOpen
        self.onClose = onClose
        self.onMonthChange = onMonthChange
    }

    /// A field for a range (start and end; end ≥ start), shown as "start – end".
    public init(rangeStart: Binding<NepaliDate?>,
                rangeEnd: Binding<NepaliDate?>,
                configuration: NepaliDatePickerConfiguration = NepaliDatePickerConfiguration(),
                onOpen: (() -> Void)? = nil,
                onClose: (() -> Void)? = nil,
                onMonthChange: ((Int, Int) -> Void)? = nil) {
        self.configuration = configuration
        self.mode = .range
        self.value = Binding.constant(nil)
        self.rangeStart = rangeStart
        self.rangeEnd = rangeEnd
        self.allowsTextInput = false
        self.onOpen = onOpen
        self.onClose = onClose
        self.onMonthChange = onMonthChange
    }

    private var model: NepaliDatePickerModel {
        return NepaliDatePickerModel(configuration: configuration, mode: mode, value: value.wrappedValue,
                                     rangeStart: rangeStart.wrappedValue, rangeEnd: rangeEnd.wrappedValue)
    }

    private var isInteractive: Bool {
        return !configuration.disabled && !configuration.readOnly
    }

    private var fieldFont: Font {
        return style.dayFont ?? style.font(size: style.fontSize, weight: .regular, scale: scale)
    }

    private var smallFont: Font {
        return style.smallFont ?? style.font(size: style.fontSize * 0.75, weight: .regular, scale: scale)
    }

    // MARK: - Body

    public var body: some View {
        let model = self.model
        let fieldShape = RoundedRectangle(cornerRadius: style.borderRadius, style: .continuous)
        return VStack(alignment: .leading, spacing: 2) {
            HStack(spacing: 8) {
                if allowsTextInput && mode == .single {
                    textInput(model)
                } else {
                    valueButton(model)
                }
            }
            .padding(.leading, 12)
            .frame(minHeight: Swift.max(44, style.cellSize) * scale)
            .background(fieldShape.fill(style.backgroundColor))
            .overlay(fieldShape.stroke(inputProblem == nil ? style.borderColor : style.weekendColor,
                                       lineWidth: Swift.max(style.borderWidth, 1)))
            if let problem = inputProblem {
                Text(problem)
                    .font(smallFont)
                    .foregroundColor(style.weekendColor)
            }
        }
        .opacity(configuration.disabled ? 0.55 : 1)
        .disabled(configuration.disabled)
        .popover(isPresented: $isPresented) {
            self.dialog
        }
        .onChange(of: isPresented) { presented in
            if presented {
                self.onOpen?()
            } else {
                self.onClose?()
            }
        }
        .onChange(of: value.wrappedValue) { _ in
            self.syncText()
        }
        .onAppear {
            self.syncText()
        }
    }

    private func valueButton(_ model: NepaliDatePickerModel) -> some View {
        let shown = model.displayText
        return Button(action: { self.open() }) {
            HStack(spacing: 8) {
                Text(shown ?? model.placeholder)
                    .font(fieldFont)
                    .foregroundColor(shown == nil ? style.mutedTextColor : style.textColor)
                    .lineLimit(1)
                    .minimumScaleFactor(0.7)
                Spacer(minLength: 4)
                Image(systemName: "calendar")
                    .font(fieldFont)
                    .foregroundColor(isInteractive ? style.primaryColor : style.disabledColor)
                    .frame(minWidth: 44 * scale, minHeight: 44 * scale)
            }
            .contentShape(Rectangle())
        }
        .buttonStyle(PlainButtonStyle())
        .disabled(!isInteractive)
        .accessibilityLabel(Text(model.placeholder))
        .accessibilityValue(Text(shown ?? ""))
        .accessibilityHint(Text(model.strings.openCalendar))
    }

    @ViewBuilder
    private func textInput(_ model: NepaliDatePickerModel) -> some View {
        TextField(model.placeholder, text: $text, onEditingChanged: { editing in
            if !editing { self.commitText() }
        }, onCommit: {
            self.commitText()
        })
        .font(fieldFont)
        .foregroundColor(style.textColor)
        .disableAutocorrection(true)
        .modifier(NepaliDateKeyboard())
        .disabled(!isInteractive)
        .accessibilityLabel(Text(model.placeholder))
        Button(action: { self.open() }) {
            Image(systemName: "calendar")
                .font(fieldFont)
                .foregroundColor(isInteractive ? style.primaryColor : style.disabledColor)
                .frame(minWidth: 44 * scale, minHeight: 44 * scale)
                .contentShape(Rectangle())
        }
        .buttonStyle(PlainButtonStyle())
        .disabled(!isInteractive)
        .accessibilityLabel(Text(model.strings.openCalendar))
    }

    private var dialog: some View {
        return NepaliDatePickerDialog(mode: mode, value: value, rangeStart: rangeStart, rangeEnd: rangeEnd,
                                      configuration: configuration, onMonthChange: onMonthChange,
                                      onFinish: { _ in self.isPresented = false })
            .environment(\.nepaliDatePickerStyle, style)
    }

    // MARK: - Actions

    private func open() {
        guard isInteractive else { return }
        isPresented = true
    }

    /// The text field shows the value with `displayFormat`, or nothing.
    private func syncText() {
        guard allowsTextInput else { return }
        text = model.displayText ?? ""
        inputProblem = nil
    }

    private func commitText() {
        let current = model
        if let shown = current.displayText, shown == text {
            inputProblem = nil
            return
        }
        var updated = current
        switch updated.commitInput(text) {
        case .empty, .date:
            inputProblem = nil
            if value.wrappedValue != updated.value {
                value.wrappedValue = updated.value
            }
            text = updated.displayText ?? ""
        case .invalid:
            inputProblem = current.strings.invalidInput
        case .outOfLimits, .unavailable:
            inputProblem = current.strings.unavailableInput
        }
    }
}

// MARK: - Chainable settings

@available(iOS 14.0, macOS 11.0, *)
extension NepaliDatePicker {
    private func configured(_ change: (inout NepaliDatePickerConfiguration) -> Void) -> NepaliDatePicker {
        var copy = self
        change(&copy.configuration)
        return copy
    }

    /// `en`, `ne` or `hi`.
    public func pickerLanguage(_ language: NepaliLanguage) -> NepaliDatePicker { return configured { $0.language = language } }
    /// Devanagari digits on or off (`nil` = the language default).
    public func devanagariDigits(_ on: Bool?) -> NepaliDatePicker { return configured { $0.devanagariDigits = on } }
    /// 0 = Sunday … 6 = Saturday.
    public func firstDayOfWeek(_ weekday: Int) -> NepaliDatePicker { return configured { $0.firstDayOfWeek = weekday } }
    /// Weekdays coloured as holidays.
    public func weekendDays(_ weekdays: Set<Int>) -> NepaliDatePicker { return configured { $0.weekendDays = weekdays } }
    /// The earliest and latest dates that can be chosen (`nil` = the library limits).
    public func dateLimits(min: NepaliDate?, max: NepaliDate?) -> NepaliDatePicker {
        return configured { $0.minDate = min; $0.maxDate = max }
    }
    /// Days for which `predicate` returns `true` cannot be chosen.
    public func isDateDisabled(_ predicate: @escaping (NepaliDate) -> Bool) -> NepaliDatePicker {
        return configured { $0.isDateDisabled = predicate }
    }
    /// Labels, dots, tooltips and holidays for days.
    public func dayDecorator(_ decorator: @escaping (NepaliDate) -> NepaliDayDecoration?) -> NepaliDatePicker {
        return configured { $0.dayDecorator = decorator }
    }
    /// AD day numbers in the cells and AD months in the title.
    public func showAdDates(_ on: Bool = true) -> NepaliDatePicker { return configured { $0.showAdDates = on } }
    /// Days of the neighbouring months.
    public func showOtherMonths(_ on: Bool = true) -> NepaliDatePicker { return configured { $0.showOtherMonths = on } }
    /// The Today and Clear footer buttons.
    public func footerButtons(today: Bool, clear: Bool) -> NepaliDatePicker {
        return configured { $0.showTodayButton = today; $0.showClearButton = clear }
    }
    /// The library format pattern of the field, e.g. `"yyyy-MM-dd"`.
    public func displayFormat(_ pattern: String) -> NepaliDatePicker { return configured { $0.displayFormat = pattern } }
    /// The field placeholder.
    public func pickerPlaceholder(_ text: String?) -> NepaliDatePicker { return configured { $0.placeholder = text } }
    /// Dimmed; nothing can be changed.
    public func pickerDisabled(_ on: Bool = true) -> NepaliDatePicker { return configured { $0.disabled = on } }
    /// The value is shown, but the calendar does not open.
    public func readOnly(_ on: Bool = true) -> NepaliDatePicker { return configured { $0.readOnly = on } }
    /// Other button and accessibility texts.
    public func pickerStrings(_ strings: NepaliDatePickerStrings?) -> NepaliDatePicker {
        return configured { $0.strings = strings }
    }
}

@available(iOS 14.0, macOS 11.0, *)
extension NepaliCalendarView {
    private func configured(_ change: (inout NepaliDatePickerConfiguration) -> Void) -> NepaliCalendarView {
        var copy = self
        change(&copy.configuration)
        return copy
    }

    /// `en`, `ne` or `hi`.
    public func pickerLanguage(_ language: NepaliLanguage) -> NepaliCalendarView { return configured { $0.language = language } }
    /// Devanagari digits on or off (`nil` = the language default).
    public func devanagariDigits(_ on: Bool?) -> NepaliCalendarView { return configured { $0.devanagariDigits = on } }
    /// 0 = Sunday … 6 = Saturday.
    public func firstDayOfWeek(_ weekday: Int) -> NepaliCalendarView { return configured { $0.firstDayOfWeek = weekday } }
    /// Weekdays coloured as holidays.
    public func weekendDays(_ weekdays: Set<Int>) -> NepaliCalendarView { return configured { $0.weekendDays = weekdays } }
    /// The earliest and latest dates that can be chosen (`nil` = the library limits).
    public func dateLimits(min: NepaliDate?, max: NepaliDate?) -> NepaliCalendarView {
        return configured { $0.minDate = min; $0.maxDate = max }
    }
    /// Days for which `predicate` returns `true` cannot be chosen.
    public func isDateDisabled(_ predicate: @escaping (NepaliDate) -> Bool) -> NepaliCalendarView {
        return configured { $0.isDateDisabled = predicate }
    }
    /// Labels, dots, tooltips and holidays for days.
    public func dayDecorator(_ decorator: @escaping (NepaliDate) -> NepaliDayDecoration?) -> NepaliCalendarView {
        return configured { $0.dayDecorator = decorator }
    }
    /// AD day numbers in the cells and AD months in the title.
    public func showAdDates(_ on: Bool = true) -> NepaliCalendarView { return configured { $0.showAdDates = on } }
    /// Days of the neighbouring months.
    public func showOtherMonths(_ on: Bool = true) -> NepaliCalendarView { return configured { $0.showOtherMonths = on } }
    /// The Today and Clear footer buttons.
    public func footerButtons(today: Bool, clear: Bool) -> NepaliCalendarView {
        return configured { $0.showTodayButton = today; $0.showClearButton = clear }
    }
    /// Dimmed; nothing can be changed.
    public func pickerDisabled(_ on: Bool = true) -> NepaliCalendarView { return configured { $0.disabled = on } }
    /// Browsable, but nothing can be chosen.
    public func readOnly(_ on: Bool = true) -> NepaliCalendarView { return configured { $0.readOnly = on } }
    /// Other button and accessibility texts.
    public func pickerStrings(_ strings: NepaliDatePickerStrings?) -> NepaliCalendarView {
        return configured { $0.strings = strings }
    }
}

// MARK: - Dialog

/// The calendar with Cancel / OK in a popover or sheet. Works on a draft; OK writes it to the bindings.
@available(iOS 14.0, macOS 11.0, *)
struct NepaliDatePickerDialog: View {
    let mode: NepaliDatePickerMode
    let value: Binding<NepaliDate?>
    let rangeStart: Binding<NepaliDate?>
    let rangeEnd: Binding<NepaliDate?>
    let configuration: NepaliDatePickerConfiguration
    let onMonthChange: ((Int, Int) -> Void)?
    /// Called with `true` after OK, `false` after Cancel.
    let onFinish: (Bool) -> Void

    @Environment(\.nepaliDatePickerStyle) private var style
    @State private var draftValue: NepaliDate?
    @State private var draftStart: NepaliDate?
    @State private var draftEnd: NepaliDate?

    init(mode: NepaliDatePickerMode,
         value: Binding<NepaliDate?>,
         rangeStart: Binding<NepaliDate?>,
         rangeEnd: Binding<NepaliDate?>,
         configuration: NepaliDatePickerConfiguration,
         onMonthChange: ((Int, Int) -> Void)?,
         onFinish: @escaping (Bool) -> Void) {
        self.mode = mode
        self.value = value
        self.rangeStart = rangeStart
        self.rangeEnd = rangeEnd
        self.configuration = configuration
        self.onMonthChange = onMonthChange
        self.onFinish = onFinish
        _draftValue = State(initialValue: value.wrappedValue)
        _draftStart = State(initialValue: rangeStart.wrappedValue)
        _draftEnd = State(initialValue: rangeEnd.wrappedValue)
    }

    var body: some View {
        VStack(spacing: 0) {
            calendar
            Spacer(minLength: 0)
        }
        .padding(12)
        .frame(idealWidth: 380, maxWidth: 520)
        .background(style.backgroundColor.edgesIgnoringSafeArea(.all))
    }

    @ViewBuilder
    private var calendar: some View {
        if mode == .single {
            NepaliCalendarView(selection: $draftValue, configuration: configuration, onMonthChange: onMonthChange,
                               onCancel: { self.cancel() }, onConfirm: { self.confirm() })
        } else {
            NepaliCalendarView(rangeStart: $draftStart, rangeEnd: $draftEnd, configuration: configuration,
                               onMonthChange: onMonthChange,
                               onCancel: { self.cancel() }, onConfirm: { self.confirm() })
        }
    }

    private func cancel() {
        onFinish(false)
    }

    private func confirm() {
        if mode == .single {
            value.wrappedValue = draftValue
        } else {
            // a range with only a start is taken as a one-day range
            rangeStart.wrappedValue = draftStart
            rangeEnd.wrappedValue = draftEnd ?? draftStart
        }
        onFinish(true)
    }
}

/// A keyboard for dates on iOS (digits and punctuation); nothing elsewhere.
@available(iOS 14.0, macOS 11.0, *)
struct NepaliDateKeyboard: ViewModifier {
    func body(content: Content) -> some View {
        #if os(iOS)
        return content.keyboardType(.numbersAndPunctuation)
        #else
        return content
        #endif
    }
}

// MARK: - Sheet presentation

@available(iOS 14.0, macOS 11.0, *)
struct NepaliDatePickerSheetModifier: ViewModifier {
    let isPresented: Binding<Bool>
    let mode: NepaliDatePickerMode
    let value: Binding<NepaliDate?>
    let rangeStart: Binding<NepaliDate?>
    let rangeEnd: Binding<NepaliDate?>
    let configuration: NepaliDatePickerConfiguration
    let onMonthChange: ((Int, Int) -> Void)?
    let onDismiss: (() -> Void)?

    @Environment(\.nepaliDatePickerStyle) private var style

    func body(content: Content) -> some View {
        let presented = isPresented
        return content.sheet(isPresented: isPresented, onDismiss: onDismiss) {
            NepaliDatePickerDialog(mode: mode, value: value, rangeStart: rangeStart, rangeEnd: rangeEnd,
                                   configuration: configuration, onMonthChange: onMonthChange,
                                   onFinish: { _ in presented.wrappedValue = false })
                .environment(\.nepaliDatePickerStyle, style)
        }
    }
}

@available(iOS 14.0, macOS 11.0, *)
extension View {
    /// Presents the Nepali calendar in a sheet with Cancel / OK. OK writes the chosen date to `selection`.
    ///
    /// ```swift
    /// Button("Choose") { showPicker = true }
    ///     .nepaliDatePickerSheet(isPresented: $showPicker, selection: $date)
    /// ```
    public func nepaliDatePickerSheet(isPresented: Binding<Bool>,
                                      selection: Binding<NepaliDate?>,
                                      configuration: NepaliDatePickerConfiguration = NepaliDatePickerConfiguration(),
                                      onMonthChange: ((Int, Int) -> Void)? = nil,
                                      onDismiss: (() -> Void)? = nil) -> some View {
        return modifier(NepaliDatePickerSheetModifier(
            isPresented: isPresented, mode: .single, value: selection,
            rangeStart: Binding.constant(nil), rangeEnd: Binding.constant(nil),
            configuration: configuration, onMonthChange: onMonthChange, onDismiss: onDismiss))
    }

    /// Presents the Nepali calendar in a sheet for a range, with Cancel / OK.
    public func nepaliDateRangePickerSheet(isPresented: Binding<Bool>,
                                           rangeStart: Binding<NepaliDate?>,
                                           rangeEnd: Binding<NepaliDate?>,
                                           configuration: NepaliDatePickerConfiguration = NepaliDatePickerConfiguration(),
                                           onMonthChange: ((Int, Int) -> Void)? = nil,
                                           onDismiss: (() -> Void)? = nil) -> some View {
        return modifier(NepaliDatePickerSheetModifier(
            isPresented: isPresented, mode: .range, value: Binding.constant(nil),
            rangeStart: rangeStart, rangeEnd: rangeEnd,
            configuration: configuration, onMonthChange: onMonthChange, onDismiss: onDismiss))
    }
}
#endif
