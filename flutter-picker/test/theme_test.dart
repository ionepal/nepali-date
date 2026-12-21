// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).

// Material from the Flutter SDK (deprecated in favour of package:material_ui since 3.47, but that
// package would be an extra dependency and is not in Flutter 3.27-3.46); kept on purpose.
// ignore: deprecated_member_use
import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:ionepal_nepali_date_picker/ionepal_nepali_date_picker.dart';

import 'test_helpers.dart';

void main() {
  final selected = NepaliDate(2082, 1, 15);
  final saturday = NepaliDate(2082, 1, 6);
  final plain = NepaliDate(2082, 1, 9);

  testWidgets('theme parameter reaches the rendered cells, header and outline', (tester) async {
    useLargeScreen(tester);
    const theme = NepaliDatePickerThemeData(
      primaryColor: Color(0xFF123456),
      onPrimaryColor: Color(0xFFFEDCBA),
      textColor: Color(0xFF111111),
      weekendColor: Color(0xFF990000),
      surfaceColor: Color(0xFF00AA00),
      todayBorderColor: Color(0xFF0000FF),
      cellSize: 50,
      fontSize: 18,
      fontFamily: 'Mukta',
    );
    await tester.pumpWidget(host(NepaliCalendarPicker(
      language: 'en',
      value: selected,
      currentDate: NepaliDate(2082, 1, 20),
      theme: theme,
    )));
    expect(dayBox(tester, selected).color, const Color(0xFF123456));
    expect(dayTextStyle(tester, selected).color, const Color(0xFFFEDCBA));
    expect(dayTextStyle(tester, plain).color, const Color(0xFF111111));
    expect(dayTextStyle(tester, plain).fontSize, 18);
    expect(dayTextStyle(tester, plain).fontFamily, 'Mukta');
    expect(dayTextStyle(tester, saturday).color, const Color(0xFF990000));
    expect((dayBox(tester, NepaliDate(2082, 1, 20)).border! as Border).top.color, const Color(0xFF0000FF));
    expect(tester.getSize(find.byKey(dayKey(plain))), const Size(50, 50));
    expect(
      find.byWidgetPredicate((w) => w is Container && w.color == const Color(0xFF00AA00)),
      findsOneWidget,
    );
  });

  testWidgets('range colour', (tester) async {
    useLargeScreen(tester);
    await tester.pumpWidget(host(NepaliCalendarPicker(
      language: 'en',
      mode: NepaliPickerMode.range,
      rangeStart: NepaliDate(2082, 1, 10),
      rangeEnd: NepaliDate(2082, 1, 14),
      currentDate: testToday,
      theme: const NepaliDatePickerThemeData(rangeColor: Color(0x55ABCDEF)),
    )));
    final band = tester.widget<ColoredBox>(find.byKey(ValueKey('nepali-range-band-${NepaliDate(2082, 1, 12)}')));
    expect(band.color, const Color(0x55ABCDEF));
  });

  testWidgets('ThemeExtension is used, and the parameter wins over it', (tester) async {
    useLargeScreen(tester);
    final app = ThemeData(extensions: const [NepaliDatePickerThemeData(primaryColor: Color(0xFF00FF00))]);
    await tester.pumpWidget(
        host(NepaliCalendarPicker(language: 'en', value: selected, currentDate: testToday), theme: app));
    expect(dayBox(tester, selected).color, const Color(0xFF00FF00));

    await tester.pumpWidget(host(
      NepaliCalendarPicker(
        key: UniqueKey(),
        language: 'en',
        value: selected,
        currentDate: testToday,
        theme: const NepaliDatePickerThemeData(primaryColor: Color(0xFF0000FF)),
      ),
      theme: app,
    ));
    expect(dayBox(tester, selected).color, const Color(0xFF0000FF));
  });

  testWidgets('defaults come from the app ColorScheme', (tester) async {
    useLargeScreen(tester);
    final app = ThemeData(colorScheme: ColorScheme.fromSeed(seedColor: Colors.teal, brightness: Brightness.dark));
    await tester.pumpWidget(
        host(NepaliCalendarPicker(language: 'en', value: selected, currentDate: testToday), theme: app));
    expect(dayBox(tester, selected).color, app.colorScheme.primary);
    expect(dayTextStyle(tester, plain).color, app.colorScheme.onSurface);
  });

  testWidgets('dialog uses the theme too', (tester) async {
    useLargeScreen(tester);
    await tester.pumpWidget(MaterialApp(
      home: Builder(
        builder: (context) => TextButton(
          onPressed: () => showNepaliDatePicker(
            context: context,
            initialDate: selected,
            currentDate: testToday,
            theme: NepaliDatePickerThemeData.dark(),
          ),
          child: const Text('open'),
        ),
      ),
    ));
    await tester.tap(find.text('open'));
    await tester.pumpAndSettle();
    final dark = NepaliDatePickerThemeData.dark();
    expect(tester.widget<Dialog>(find.byType(Dialog)).backgroundColor, dark.backgroundColor);
    expect(dayBox(tester, selected).color, dark.primaryColor);
  });

  group('NepaliDatePickerThemeData', () {
    test('copyWith, merge and equality', () {
      final light = NepaliDatePickerThemeData.light();
      final c = light.copyWith(primaryColor: const Color(0xFF000001), cellSize: 48);
      expect(c.primaryColor, const Color(0xFF000001));
      expect(c.cellSize, 48);
      expect(c.backgroundColor, light.backgroundColor);
      expect(c, isNot(light));
      expect(light.copyWith(), light);
      expect(light.merge(const NepaliDatePickerThemeData(fontSize: 20)).fontSize, 20);
      expect(light.merge(null), light);
      expect(light.hashCode, NepaliDatePickerThemeData.light().hashCode);
    });

    test('lerp', () {
      final a = NepaliDatePickerThemeData.light(), b = NepaliDatePickerThemeData.dark();
      expect(a.lerp(b, 0), a);
      expect(a.lerp(b, 1), b);
      final mid = a.lerp(b, 0.5);
      expect(mid.primaryColor, Color.lerp(a.primaryColor, b.primaryColor, 0.5));
      expect(mid.cellSize, 44);
      expect(a.lerp(null, 0.5), a);
    });

    test('presets differ in brightness', () {
      final l = NepaliDatePickerThemeData.light(), d = NepaliDatePickerThemeData.dark();
      expect(l.backgroundColor!.computeLuminance(), greaterThan(d.backgroundColor!.computeLuminance()));
    });
  });
}
