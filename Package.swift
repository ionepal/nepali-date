// swift-tools-version:5.7
// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).

import PackageDescription

let package = Package(
    name: "IoNepalNepaliDate",
    platforms: [
        .iOS(.v12),
        .macOS(.v10_13),
        .tvOS(.v12),
        .watchOS(.v4),
    ],
    products: [
        .library(name: "IoNepalNepaliDate", targets: ["IoNepalNepaliDate"]),
        // SwiftUI / UIKit date picker; its SwiftUI parts need iOS 14 / macOS 11 (marked with @available)
        .library(name: "IoNepalNepaliDatePicker", targets: ["IoNepalNepaliDatePicker"]),
    ],
    targets: [
        .target(
            name: "IoNepalNepaliDate",
            path: "swift/Sources/IoNepalNepaliDate"
        ),
        .testTarget(
            name: "IoNepalNepaliDateTests",
            dependencies: ["IoNepalNepaliDate"],
            path: "swift/Tests/IoNepalNepaliDateTests"
        ),
        .target(
            name: "IoNepalNepaliDatePicker",
            dependencies: ["IoNepalNepaliDate"],
            path: "swift/Sources/IoNepalNepaliDatePicker"
        ),
        .testTarget(
            name: "IoNepalNepaliDatePickerTests",
            dependencies: ["IoNepalNepaliDatePicker", "IoNepalNepaliDate"],
            path: "swift/Tests/IoNepalNepaliDatePickerTests"
        ),
    ]
)
