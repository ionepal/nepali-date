// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).
//
// UIKit wrappers: a view controller (to present or embed) and a UIView (to place in a layout). Both host the
// SwiftUI calendar and report changes through a delegate and closures.

#if canImport(UIKit) && canImport(SwiftUI) && os(iOS)
import UIKit
import SwiftUI
import Combine
import IoNepalNepaliDate

// MARK: - Shared state

/// The state both UIKit wrappers share with the hosted SwiftUI calendar.
@available(iOS 14.0, *)
final class NepaliPickerStore: ObservableObject {
    @Published var configuration: NepaliDatePickerConfiguration
    @Published var style: NepaliDatePickerStyle
    @Published var value: NepaliDate?
    @Published var rangeStart: NepaliDate?
    @Published var rangeEnd: NepaliDate?
    @Published var showsDialogButtons: Bool
    let mode: NepaliDatePickerMode

    var onValue: ((NepaliDate?) -> Void)?
    var onRange: ((NepaliDate?, NepaliDate?) -> Void)?
    var onMonth: ((Int, Int) -> Void)?
    var onCancel: (() -> Void)?
    var onConfirm: (() -> Void)?

    init(mode: NepaliDatePickerMode,
         value: NepaliDate?,
         rangeStart: NepaliDate?,
         rangeEnd: NepaliDate?,
         configuration: NepaliDatePickerConfiguration,
         style: NepaliDatePickerStyle,
         showsDialogButtons: Bool) {
        self.mode = mode
        self.value = value
        self.rangeStart = rangeStart
        self.rangeEnd = rangeEnd
        self.configuration = configuration
        self.style = style
        self.showsDialogButtons = showsDialogButtons
    }
}

/// The SwiftUI root of the hosting controllers.
@available(iOS 14.0, *)
struct NepaliPickerStoreView: View {
    @ObservedObject var store: NepaliPickerStore

    var body: some View {
        calendar
            .environment(\.nepaliDatePickerStyle, store.style)
    }

    @ViewBuilder
    private var calendar: some View {
        if store.mode == .single {
            NepaliCalendarView(selection: valueBinding, configuration: store.configuration,
                               onMonthChange: monthAction, onCancel: cancelAction, onConfirm: confirmAction)
        } else {
            NepaliCalendarView(rangeStart: startBinding, rangeEnd: endBinding, configuration: store.configuration,
                               onMonthChange: monthAction, onCancel: cancelAction, onConfirm: confirmAction)
        }
    }

    private var valueBinding: Binding<NepaliDate?> {
        let store = self.store
        return Binding(get: { store.value }, set: { newValue in
            store.value = newValue
            if let callback = store.onValue { callback(newValue) }
        })
    }

    private var startBinding: Binding<NepaliDate?> {
        let store = self.store
        // NepaliCalendarView always writes the start first and then the end, so the callback is called once,
        // from the end's setter, with the final pair
        return Binding(get: { store.rangeStart }, set: { newValue in
            store.rangeStart = newValue
        })
    }

    private var endBinding: Binding<NepaliDate?> {
        let store = self.store
        return Binding(get: { store.rangeEnd }, set: { newValue in
            store.rangeEnd = newValue
            if let callback = store.onRange { callback(store.rangeStart, store.rangeEnd) }
        })
    }

    private var monthAction: (Int, Int) -> Void {
        let store = self.store
        return { year, month in
            if let callback = store.onMonth { callback(year, month) }
        }
    }

    private var cancelAction: (() -> Void)? {
        let target = self.store
        guard target.showsDialogButtons else { return nil }
        return {
            if let callback = target.onCancel { callback() }
        }
    }

    private var confirmAction: (() -> Void)? {
        let target = self.store
        guard target.showsDialogButtons else { return nil }
        return {
            if let callback = target.onConfirm { callback() }
        }
    }
}

// MARK: - View controller

/// Receives the changes of a `NepaliDatePickerViewController`. Every method is optional.
@available(iOS 14.0, *)
public protocol NepaliDatePickerViewControllerDelegate: AnyObject {
    /// Single mode: the selected date changed (`nil` after Clear).
    func nepaliDatePicker(_ picker: NepaliDatePickerViewController, didChange value: NepaliDate?)
    /// Range mode: the start or end changed (the end is `nil` after the first tap).
    func nepaliDatePicker(_ picker: NepaliDatePickerViewController, didChangeRangeStart start: NepaliDate?,
                          end: NepaliDate?)
    /// Another month is shown.
    func nepaliDatePicker(_ picker: NepaliDatePickerViewController, didShowYear year: Int, month: Int)
    /// OK was tapped (read `value` or `rangeStart` / `rangeEnd`).
    func nepaliDatePickerDidConfirm(_ picker: NepaliDatePickerViewController)
    /// Cancel was tapped.
    func nepaliDatePickerDidCancel(_ picker: NepaliDatePickerViewController)
}

@available(iOS 14.0, *)
extension NepaliDatePickerViewControllerDelegate {
    public func nepaliDatePicker(_ picker: NepaliDatePickerViewController, didChange value: NepaliDate?) {}
    public func nepaliDatePicker(_ picker: NepaliDatePickerViewController, didChangeRangeStart start: NepaliDate?,
                                 end: NepaliDate?) {}
    public func nepaliDatePicker(_ picker: NepaliDatePickerViewController, didShowYear year: Int, month: Int) {}
    public func nepaliDatePickerDidConfirm(_ picker: NepaliDatePickerViewController) {}
    public func nepaliDatePickerDidCancel(_ picker: NepaliDatePickerViewController) {}
}

/// The Nepali calendar as a view controller (a `UIHostingController` inside), to present as a sheet or
/// popover, or to embed as a child.
///
/// ```swift
/// let picker = NepaliDatePickerViewController(value: date, configuration: .init(language: .en))
/// picker.onConfirm = { [weak self] picker in self?.date = picker.value }
/// present(picker, animated: true)     // OK and Cancel dismiss it
/// ```
@available(iOS 14.0, *)
public final class NepaliDatePickerViewController: UIViewController {
    /// Receives changes; see also the closures.
    public weak var delegate: NepaliDatePickerViewControllerDelegate?
    /// Single mode: called when the selected date changes.
    public var onChange: ((NepaliDate?) -> Void)?
    /// Range mode: called when the start or end changes.
    public var onRangeChange: ((NepaliDate?, NepaliDate?) -> Void)?
    /// Called with (year, month) when another month is shown.
    public var onMonthChange: ((Int, Int) -> Void)?
    /// Called after OK (before the controller dismisses itself).
    public var onConfirm: ((NepaliDatePickerViewController) -> Void)?
    /// Called after Cancel (before the controller dismisses itself).
    public var onCancel: ((NepaliDatePickerViewController) -> Void)?
    /// When presented, OK and Cancel dismiss the controller. Default `true`.
    public var dismissesOnFinish: Bool = true

    private let store: NepaliPickerStore
    private var host: UIHostingController<NepaliPickerStoreView>?

    /// Single mode or range mode.
    public var mode: NepaliDatePickerMode { return store.mode }

    /// Every setting except the style.
    public var configuration: NepaliDatePickerConfiguration {
        get { return store.configuration }
        set { store.configuration = newValue }
    }

    /// Colours, fonts and sizes.
    public var style: NepaliDatePickerStyle {
        get { return store.style }
        set { store.style = newValue }
    }

    /// The selected date (single mode). Setting it does not call the callbacks.
    public var value: NepaliDate? {
        get { return store.value }
        set { store.value = newValue }
    }

    /// The start of the range (range mode). Setting it does not call the callbacks.
    public var rangeStart: NepaliDate? {
        get { return store.rangeStart }
        set { store.rangeStart = newValue }
    }

    /// The end of the range (range mode). Setting it does not call the callbacks.
    public var rangeEnd: NepaliDate? {
        get { return store.rangeEnd }
        set { store.rangeEnd = newValue }
    }

    /// Show Cancel / OK in the footer. Default `true`.
    public var showsDialogButtons: Bool {
        get { return store.showsDialogButtons }
        set { store.showsDialogButtons = newValue }
    }

    /// - Parameters:
    ///   - mode: `.single` (uses `value`) or `.range` (uses `rangeStart` and `rangeEnd`).
    ///   - showsDialogButtons: Cancel / OK in the footer (for presenting); `false` when embedding.
    public init(mode: NepaliDatePickerMode = .single,
                value: NepaliDate? = nil,
                rangeStart: NepaliDate? = nil,
                rangeEnd: NepaliDate? = nil,
                configuration: NepaliDatePickerConfiguration = NepaliDatePickerConfiguration(),
                style: NepaliDatePickerStyle = NepaliDatePickerStyle(),
                showsDialogButtons: Bool = true) {
        store = NepaliPickerStore(mode: mode, value: value, rangeStart: rangeStart, rangeEnd: rangeEnd,
                                  configuration: configuration, style: style,
                                  showsDialogButtons: showsDialogButtons)
        super.init(nibName: nil, bundle: nil)
        connectStore()
    }

    /// From a storyboard: single mode with the default settings.
    public required init?(coder: NSCoder) {
        store = NepaliPickerStore(mode: .single, value: nil, rangeStart: nil, rangeEnd: nil,
                                  configuration: NepaliDatePickerConfiguration(), style: NepaliDatePickerStyle(),
                                  showsDialogButtons: false)
        super.init(coder: coder)
        connectStore()
    }

    public override func viewDidLoad() {
        super.viewDidLoad()
        view.backgroundColor = UIColor.systemBackground
        let hosting = UIHostingController(rootView: NepaliPickerStoreView(store: store))
        hosting.view.backgroundColor = UIColor.clear
        hosting.view.translatesAutoresizingMaskIntoConstraints = false
        addChild(hosting)
        view.addSubview(hosting.view)
        let guide = view.safeAreaLayoutGuide
        let bottom = hosting.view.bottomAnchor.constraint(lessThanOrEqualTo: guide.bottomAnchor, constant: -12)
        NSLayoutConstraint.activate([
            hosting.view.topAnchor.constraint(equalTo: guide.topAnchor, constant: 12),
            hosting.view.leadingAnchor.constraint(equalTo: guide.leadingAnchor, constant: 12),
            hosting.view.trailingAnchor.constraint(equalTo: guide.trailingAnchor, constant: -12),
            bottom,
        ])
        hosting.didMove(toParent: self)
        host = hosting
        updatePreferredSize()
    }

    public override func viewDidLayoutSubviews() {
        super.viewDidLayoutSubviews()
        updatePreferredSize()
    }

    /// The size for a popover.
    private func updatePreferredSize() {
        guard let hosting = host else { return }
        let width: CGFloat = 380
        let fitting = hosting.sizeThatFits(in: CGSize(width: width - 24, height: CGFloat.greatestFiniteMagnitude))
        let size = CGSize(width: width, height: ceil(fitting.height) + 24)
        if preferredContentSize != size {
            preferredContentSize = size
        }
    }

    private func connectStore() {
        store.onValue = { [weak self] value in
            guard let self = self else { return }
            self.onChange?(value)
            self.delegate?.nepaliDatePicker(self, didChange: value)
        }
        store.onRange = { [weak self] start, end in
            guard let self = self else { return }
            self.onRangeChange?(start, end)
            self.delegate?.nepaliDatePicker(self, didChangeRangeStart: start, end: end)
        }
        store.onMonth = { [weak self] year, month in
            guard let self = self else { return }
            self.onMonthChange?(year, month)
            self.delegate?.nepaliDatePicker(self, didShowYear: year, month: month)
        }
        store.onConfirm = { [weak self] in
            guard let self = self else { return }
            if self.store.mode == .range, self.store.rangeStart != nil, self.store.rangeEnd == nil {
                self.store.rangeEnd = self.store.rangeStart // a range with only a start is a one-day range
            }
            self.onConfirm?(self)
            self.delegate?.nepaliDatePickerDidConfirm(self)
            self.finish()
        }
        store.onCancel = { [weak self] in
            guard let self = self else { return }
            self.onCancel?(self)
            self.delegate?.nepaliDatePickerDidCancel(self)
            self.finish()
        }
    }

    private func finish() {
        if dismissesOnFinish && presentingViewController != nil {
            dismiss(animated: true, completion: nil)
        }
    }
}

@available(iOS 14.0, *)
extension UIViewController {
    /// Presents the Nepali calendar with Cancel / OK: as a popover from `sourceView` (a sheet on iPhone), or
    /// as a sheet when `sourceView` is `nil`. `completion` receives the date after OK.
    @discardableResult
    public func presentNepaliDatePicker(value: NepaliDate?,
                                        configuration: NepaliDatePickerConfiguration = NepaliDatePickerConfiguration(),
                                        style: NepaliDatePickerStyle = NepaliDatePickerStyle(),
                                        sourceView: UIView? = nil,
                                        completion: @escaping (NepaliDate?) -> Void) -> NepaliDatePickerViewController {
        let picker = NepaliDatePickerViewController(mode: .single, value: value, configuration: configuration,
                                                    style: style, showsDialogButtons: true)
        picker.onConfirm = { controller in completion(controller.value) }
        presentNepaliPicker(picker, sourceView: sourceView)
        return picker
    }

    /// Presents the Nepali calendar for a range with Cancel / OK. `completion` receives the range after OK.
    @discardableResult
    public func presentNepaliDateRangePicker(rangeStart: NepaliDate?,
                                             rangeEnd: NepaliDate?,
                                             configuration: NepaliDatePickerConfiguration = NepaliDatePickerConfiguration(),
                                             style: NepaliDatePickerStyle = NepaliDatePickerStyle(),
                                             sourceView: UIView? = nil,
                                             completion: @escaping (NepaliDate?, NepaliDate?) -> Void)
        -> NepaliDatePickerViewController {
        let picker = NepaliDatePickerViewController(mode: .range, rangeStart: rangeStart, rangeEnd: rangeEnd,
                                                    configuration: configuration, style: style,
                                                    showsDialogButtons: true)
        picker.onConfirm = { controller in completion(controller.rangeStart, controller.rangeEnd) }
        presentNepaliPicker(picker, sourceView: sourceView)
        return picker
    }

    private func presentNepaliPicker(_ picker: NepaliDatePickerViewController, sourceView: UIView?) {
        if let source = sourceView {
            picker.modalPresentationStyle = .popover
            if let popover = picker.popoverPresentationController {
                popover.sourceView = source
                popover.sourceRect = source.bounds
            }
        } else {
            picker.modalPresentationStyle = .pageSheet
            if #available(iOS 15.0, *) {
                if let sheet = picker.sheetPresentationController {
                    sheet.detents = [.medium(), .large()]
                    sheet.prefersGrabberVisible = true
                }
            }
        }
        present(picker, animated: true, completion: nil)
    }
}

// MARK: - UIView

/// Receives the changes of a `NepaliDatePickerView`. Every method is optional.
@available(iOS 14.0, *)
public protocol NepaliDatePickerViewDelegate: AnyObject {
    /// Single mode: the selected date changed.
    func nepaliDatePickerView(_ view: NepaliDatePickerView, didChange value: NepaliDate?)
    /// Range mode: the start or end changed.
    func nepaliDatePickerView(_ view: NepaliDatePickerView, didChangeRangeStart start: NepaliDate?, end: NepaliDate?)
    /// Another month is shown.
    func nepaliDatePickerView(_ view: NepaliDatePickerView, didShowYear year: Int, month: Int)
}

@available(iOS 14.0, *)
extension NepaliDatePickerViewDelegate {
    public func nepaliDatePickerView(_ view: NepaliDatePickerView, didChange value: NepaliDate?) {}
    public func nepaliDatePickerView(_ view: NepaliDatePickerView, didChangeRangeStart start: NepaliDate?,
                                     end: NepaliDate?) {}
    public func nepaliDatePickerView(_ view: NepaliDatePickerView, didShowYear year: Int, month: Int) {}
}

/// The inline Nepali calendar as a `UIView`, for UIKit layouts (Auto Layout or frames). It sizes itself
/// (intrinsic content size); give it a width.
///
/// ```swift
/// let calendar = NepaliDatePickerView(value: nil, configuration: .init(language: .ne))
/// calendar.onChange = { date in print(date as Any) }
/// stackView.addArrangedSubview(calendar)
/// ```
@available(iOS 14.0, *)
public final class NepaliDatePickerView: UIView {
    public weak var delegate: NepaliDatePickerViewDelegate?
    /// Single mode: called when the selected date changes.
    public var onChange: ((NepaliDate?) -> Void)?
    /// Range mode: called when the start or end changes.
    public var onRangeChange: ((NepaliDate?, NepaliDate?) -> Void)?
    /// Called with (year, month) when another month is shown.
    public var onMonthChange: ((Int, Int) -> Void)?

    private let store: NepaliPickerStore
    private let host: UIHostingController<NepaliPickerStoreView>

    public var mode: NepaliDatePickerMode { return store.mode }

    public var configuration: NepaliDatePickerConfiguration {
        get { return store.configuration }
        set { store.configuration = newValue; invalidateIntrinsicContentSize() }
    }

    public var style: NepaliDatePickerStyle {
        get { return store.style }
        set { store.style = newValue; invalidateIntrinsicContentSize() }
    }

    /// The selected date (single mode). Setting it does not call the callbacks.
    public var value: NepaliDate? {
        get { return store.value }
        set { store.value = newValue }
    }

    /// The start of the range (range mode). Setting it does not call the callbacks.
    public var rangeStart: NepaliDate? {
        get { return store.rangeStart }
        set { store.rangeStart = newValue }
    }

    /// The end of the range (range mode). Setting it does not call the callbacks.
    public var rangeEnd: NepaliDate? {
        get { return store.rangeEnd }
        set { store.rangeEnd = newValue }
    }

    public init(mode: NepaliDatePickerMode = .single,
                value: NepaliDate? = nil,
                rangeStart: NepaliDate? = nil,
                rangeEnd: NepaliDate? = nil,
                configuration: NepaliDatePickerConfiguration = NepaliDatePickerConfiguration(),
                style: NepaliDatePickerStyle = NepaliDatePickerStyle()) {
        let store = NepaliPickerStore(mode: mode, value: value, rangeStart: rangeStart, rangeEnd: rangeEnd,
                                      configuration: configuration, style: style, showsDialogButtons: false)
        self.store = store
        self.host = UIHostingController(rootView: NepaliPickerStoreView(store: store))
        super.init(frame: .zero)
        setUp()
    }

    /// Single mode with the default settings.
    public override convenience init(frame: CGRect) {
        self.init(mode: .single)
        self.frame = frame
    }

    /// From a storyboard or XIB: single mode with the default settings.
    public required init?(coder: NSCoder) {
        let store = NepaliPickerStore(mode: .single, value: nil, rangeStart: nil, rangeEnd: nil,
                                      configuration: NepaliDatePickerConfiguration(), style: NepaliDatePickerStyle(),
                                      showsDialogButtons: false)
        self.store = store
        self.host = UIHostingController(rootView: NepaliPickerStoreView(store: store))
        super.init(coder: coder)
        setUp()
    }

    private func setUp() {
        let hosted: UIView = host.view
        hosted.backgroundColor = UIColor.clear
        hosted.translatesAutoresizingMaskIntoConstraints = false
        addSubview(hosted)
        NSLayoutConstraint.activate([
            hosted.topAnchor.constraint(equalTo: topAnchor),
            hosted.leadingAnchor.constraint(equalTo: leadingAnchor),
            hosted.trailingAnchor.constraint(equalTo: trailingAnchor),
            hosted.bottomAnchor.constraint(equalTo: bottomAnchor),
        ])
        store.onValue = { [weak self] value in
            guard let self = self else { return }
            self.onChange?(value)
            self.delegate?.nepaliDatePickerView(self, didChange: value)
        }
        store.onRange = { [weak self] start, end in
            guard let self = self else { return }
            self.onRangeChange?(start, end)
            self.delegate?.nepaliDatePickerView(self, didChangeRangeStart: start, end: end)
        }
        store.onMonth = { [weak self] year, month in
            guard let self = self else { return }
            self.onMonthChange?(year, month)
            self.delegate?.nepaliDatePickerView(self, didShowYear: year, month: month)
        }
    }

    public override var intrinsicContentSize: CGSize {
        let width = bounds.width > 0 ? bounds.width : 360
        let fitting = host.sizeThatFits(in: CGSize(width: width, height: CGFloat.greatestFiniteMagnitude))
        return CGSize(width: UIView.noIntrinsicMetric, height: ceil(fitting.height))
    }

    private var lastLayoutWidth: CGFloat = 0

    public override func layoutSubviews() {
        super.layoutSubviews()
        // the height depends on the width (Dynamic Type, label wrapping): measure again when it changes
        if abs(bounds.width - lastLayoutWidth) > 0.5 {
            lastLayoutWidth = bounds.width
            invalidateIntrinsicContentSize()
        }
    }

    /// Embeds the hosting controller in the nearest view controller, so that SwiftUI gets its
    /// appearance callbacks.
    public override func didMoveToWindow() {
        super.didMoveToWindow()
        guard window != nil, host.parent == nil, let parent = nearestViewController() else { return }
        parent.addChild(host)
        host.didMove(toParent: parent)
    }

    private func nearestViewController() -> UIViewController? {
        var responder: UIResponder? = next
        while let current = responder {
            if let controller = current as? UIViewController { return controller }
            responder = current.next
        }
        return nil
    }
}
#endif
