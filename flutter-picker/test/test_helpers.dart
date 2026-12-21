// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).

// Material from the Flutter SDK (deprecated in favour of package:material_ui since 3.47, but that
// package would be an extra dependency and is not in Flutter 3.27-3.46); kept on purpose.
// ignore: deprecated_member_use
import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:ionepal_nepali_date_picker/ionepal_nepali_date_picker.dart';

/// A fixed "today" so every test sees the same month (15 Baisakh 2082).
final NepaliDate testToday = NepaliDate(2082, 1, 15);

/// Wraps [child] in an app with a large enough screen.
Widget host(Widget child, {ThemeData? theme}) => MaterialApp(
      theme: theme,
      home: Scaffold(body: Center(child: SingleChildScrollView(child: child))),
    );

/// Gives the test window room for the picker and its dialogs.
void useLargeScreen(WidgetTester tester) {
  tester.view.physicalSize = const Size(1000, 1400);
  tester.view.devicePixelRatio = 1.0;
  addTearDown(tester.view.reset);
}

/// The key of a day cell.
Key dayKey(NepaliDate d) => ValueKey('nepali-day-$d');

/// The key of the decorated box inside a day cell.
Key dayBoxKey(NepaliDate d) => ValueKey('nepali-day-box-$d');

/// The text of the picker's title.
String titleText(WidgetTester tester) =>
    tester.widget<Text>(find.byKey(const ValueKey('nepali-picker-title'))).data!;

/// The decoration of a day cell's box.
BoxDecoration dayBox(WidgetTester tester, NepaliDate d) =>
    tester.widget<Container>(find.byKey(dayBoxKey(d))).decoration! as BoxDecoration;

/// The style of the day number shown in a cell.
TextStyle dayTextStyle(WidgetTester tester, NepaliDate d) => tester
    .widget<Text>(find.descendant(of: find.byKey(dayBoxKey(d)), matching: find.byType(Text)).first)
    .style!;
