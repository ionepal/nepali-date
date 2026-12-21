// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).

// Material from the Flutter SDK (deprecated in favour of package:material_ui since 3.47, but that
// package would be an extra dependency and is not in Flutter 3.27-3.46); kept on purpose.
// ignore: deprecated_member_use
import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:ionepal_nepali_date_picker/ionepal_nepali_date_picker.dart';

import 'test_helpers.dart';

void main() {
  group('grid of a known month', () {
    test('2082 Baisakh starts on Monday (library)', () {
      expect(NepaliDate(2082, 1, 1).weekday, 1);
      expect(NepaliDate(2082, 1, 1).toAd(), (year: 2025, month: 4, day: 14));
    });

    for (var fdow = 0; fdow < 7; fdow++) {
      testWidgets('1 Baisakh 2082 is under Monday with firstDayOfWeek $fdow', (tester) async {
        useLargeScreen(tester);
        await tester.pumpWidget(host(NepaliCalendarPicker(
          language: 'en',
          firstDayOfWeek: fdow,
          currentDate: testToday,
        )));
        final first = tester.getCenter(find.byKey(dayKey(NepaliDate(2082, 1, 1))));
        final monday = tester.getCenter(find.byKey(const ValueKey('nepali-weekday-1')));
        final leftmost = tester.getCenter(find.byKey(ValueKey('nepali-weekday-$fdow')));
        expect(first.dx, moreOrLessEquals(monday.dx));
        // Column of the 1st, counted from the first weekday shown.
        expect(((first.dx - leftmost.dx) / 44).round(), (1 - fdow + 7) % 7);
        // The 1st is in the first row: no cell of Baisakh above it.
        expect(first.dy, lessThan(tester.getCenter(find.byKey(dayKey(NepaliDate(2082, 1, 8)))).dy));
        // Every weekday header is in order from firstDayOfWeek.
        for (var i = 0; i < 7; i++) {
          final w = (fdow + i) % 7;
          final x = tester.getCenter(find.byKey(ValueKey('nepali-weekday-$w'))).dx;
          expect(((x - leftmost.dx) / 44).round(), i);
        }
      });
    }

    testWidgets('leading days of the previous month are shown faded, or hidden', (tester) async {
      useLargeScreen(tester);
      final lastOfChaitra = NepaliDate(2082, 1, 1).minusDays(1);
      await tester.pumpWidget(host(NepaliCalendarPicker(language: 'en', currentDate: testToday)));
      expect(find.byKey(dayKey(lastOfChaitra)), findsOneWidget);
      await tester.pumpWidget(
          host(NepaliCalendarPicker(language: 'en', currentDate: testToday, showOtherMonths: false)));
      expect(find.byKey(dayKey(lastOfChaitra)), findsNothing);
    });
  });

  group('navigation', () {
    testWidgets('across the year end, both ways', (tester) async {
      useLargeScreen(tester);
      final months = <(int, int)>[];
      await tester.pumpWidget(host(NepaliCalendarPicker(
        language: 'en',
        value: NepaliDate(2082, 12, 10),
        currentDate: testToday,
        onMonthChanged: (y, m) => months.add((y, m)),
      )));
      expect(titleText(tester), 'Chaitra 2082');
      await tester.tap(find.byKey(const ValueKey('nepali-picker-next')));
      await tester.pump();
      expect(titleText(tester), 'Baisakh 2083');
      await tester.tap(find.byKey(const ValueKey('nepali-picker-prev')));
      await tester.pump();
      expect(titleText(tester), 'Chaitra 2082');
      expect(months, [(2083, 1), (2082, 12)]);
    });

    testWidgets('quick month and year choice from the title', (tester) async {
      useLargeScreen(tester);
      await tester.pumpWidget(host(NepaliCalendarPicker(language: 'en', currentDate: testToday)));
      await tester.tap(find.byKey(const ValueKey('nepali-picker-title')));
      await tester.pump();
      expect(titleText(tester), '2082');
      await tester.tap(find.byKey(const ValueKey('nepali-month-5')));
      await tester.pump();
      expect(titleText(tester), 'Bhadra 2082');

      await tester.tap(find.byKey(const ValueKey('nepali-picker-title'))); // months
      await tester.pump();
      await tester.tap(find.byKey(const ValueKey('nepali-picker-title'))); // years
      await tester.pump();
      expect(find.byKey(const ValueKey('nepali-year-grid')), findsOneWidget);
      await tester.tap(find.byKey(const ValueKey('nepali-year-2085')));
      await tester.pump();
      expect(titleText(tester), '2085');
      await tester.tap(find.byKey(const ValueKey('nepali-month-1')));
      await tester.pump();
      expect(titleText(tester), 'Baisakh 2085');
    });

    testWidgets('keyboard: arrows, PageDown and Enter', (tester) async {
      useLargeScreen(tester);
      NepaliDate? chosen;
      final start = NepaliDate(2082, 1, 28);
      await tester.pumpWidget(host(NepaliCalendarPicker(
        language: 'en',
        value: start,
        currentDate: testToday,
        autofocus: true,
        onChanged: (d) => chosen = d,
      )));
      await tester.pump();
      await tester.sendKeyEvent(LogicalKeyboardKey.arrowDown);
      await tester.pump();
      expect(titleText(tester), 'Jestha 2082'); // 28 Baisakh + 7 days is in Jestha
      await tester.sendKeyEvent(LogicalKeyboardKey.arrowRight);
      await tester.sendKeyEvent(LogicalKeyboardKey.enter);
      await tester.pump();
      expect(chosen, start.plusDays(8));
      await tester.sendKeyEvent(LogicalKeyboardKey.pageDown);
      await tester.pump();
      expect(titleText(tester), 'Asar 2082');
    });
  });

  group('limits and disabled days', () {
    testWidgets('min/max stop navigation and selection', (tester) async {
      useLargeScreen(tester);
      final chosen = <NepaliDate?>[];
      await tester.pumpWidget(host(NepaliCalendarPicker(
        language: 'en',
        currentDate: testToday,
        minDate: NepaliDate(2082, 1, 10),
        maxDate: NepaliDate(2082, 2, 5),
        onChanged: chosen.add,
      )));
      IconButton button(String k) => tester.widget<IconButton>(find.byKey(ValueKey(k)));
      expect(button('nepali-picker-prev').onPressed, isNull);
      expect(button('nepali-picker-next').onPressed, isNotNull);

      await tester.tap(find.byKey(dayKey(NepaliDate(2082, 1, 5))));
      await tester.pump();
      expect(chosen, isEmpty);
      await tester.tap(find.byKey(dayKey(NepaliDate(2082, 1, 12))));
      await tester.pump();
      expect(chosen, [NepaliDate(2082, 1, 12)]);

      await tester.tap(find.byKey(const ValueKey('nepali-picker-next')));
      await tester.pump();
      expect(titleText(tester), 'Jestha 2082');
      expect(button('nepali-picker-next').onPressed, isNull);
      await tester.tap(find.byKey(dayKey(NepaliDate(2082, 2, 6))));
      await tester.pump();
      expect(chosen, hasLength(1));
    });

    testWidgets('opening is clamped to the limits', (tester) async {
      useLargeScreen(tester);
      await tester.pumpWidget(host(NepaliCalendarPicker(
        language: 'en',
        currentDate: testToday,
        minDate: NepaliDate(2083, 5, 1),
      )));
      expect(titleText(tester), 'Bhadra 2083');
    });

    testWidgets('isDateDisabled days cannot be chosen and are announced', (tester) async {
      useLargeScreen(tester);
      final semantics = tester.ensureSemantics();
      final chosen = <NepaliDate?>[];
      await tester.pumpWidget(host(NepaliCalendarPicker(
        language: 'en',
        currentDate: testToday,
        isDateDisabled: (d) => d.weekday == 6,
        onChanged: chosen.add,
      )));
      final saturday = NepaliDate(2082, 1, 6);
      expect(saturday.weekday, 6);
      await tester.tap(find.byKey(dayKey(saturday)));
      await tester.pump();
      expect(chosen, isEmpty);
      expect(find.bySemanticsLabel('Saturday, 6 Baisakh 2082, unavailable'), findsOneWidget);
      expect(dayTextStyle(tester, saturday).color, isNot(dayTextStyle(tester, NepaliDate(2082, 1, 7)).color));
      await tester.tap(find.byKey(dayKey(NepaliDate(2082, 1, 7))));
      await tester.pump();
      expect(chosen, [NepaliDate(2082, 1, 7)]);
      semantics.dispose();
    });

    testWidgets('readOnly and disabled pickers do not change', (tester) async {
      useLargeScreen(tester);
      final chosen = <NepaliDate?>[];
      for (final flags in [(true, false), (false, true)]) {
        await tester.pumpWidget(host(NepaliCalendarPicker(
          key: UniqueKey(),
          language: 'en',
          currentDate: testToday,
          readOnly: flags.$1,
          disabled: flags.$2,
          onChanged: chosen.add,
        )));
        await tester.tap(find.byKey(dayKey(NepaliDate(2082, 1, 20))), warnIfMissed: false);
        await tester.pump();
      }
      expect(chosen, isEmpty);
    });
  });

  group('range', () {
    testWidgets('order, swap and a new range on the third tap', (tester) async {
      useLargeScreen(tester);
      final events = <(NepaliDate?, NepaliDate?)>[];
      await tester.pumpWidget(host(NepaliCalendarPicker(
        language: 'en',
        mode: NepaliPickerMode.range,
        currentDate: testToday,
        onRangeChanged: (a, b) => events.add((a, b)),
      )));
      Future<void> tap(int day) async {
        await tester.tap(find.byKey(dayKey(NepaliDate(2082, 1, day))));
        await tester.pump();
      }

      await tap(15);
      await tap(10);
      expect(events, [
        (NepaliDate(2082, 1, 15), null),
        (NepaliDate(2082, 1, 10), NepaliDate(2082, 1, 15)),
      ]);
      expect(find.byKey(ValueKey('nepali-range-band-${NepaliDate(2082, 1, 12)}')), findsOneWidget);
      expect(find.byKey(ValueKey('nepali-range-band-${NepaliDate(2082, 1, 20)}')), findsNothing);

      await tap(20);
      expect(events.last, (NepaliDate(2082, 1, 20), null));
      expect(find.byKey(ValueKey('nepali-range-band-${NepaliDate(2082, 1, 12)}')), findsNothing);
      await tap(25);
      expect(events.last, (NepaliDate(2082, 1, 20), NepaliDate(2082, 1, 25)));
    });

    test('NepaliDateRange swaps its ends', () {
      final r = NepaliDateRange(NepaliDate(2082, 2, 1), NepaliDate(2082, 1, 1));
      expect(r.start, NepaliDate(2082, 1, 1));
      expect(r.contains(NepaliDate(2082, 1, 20)), isTrue);
      expect(r.lengthInDays, NepaliDate(2082, 1, 1).daysUntil(NepaliDate(2082, 2, 1)) + 1);
    });
  });

  group('language and digits', () {
    Future<void> pumpLang(WidgetTester tester, String lang, {bool? deva, bool ad = false}) =>
        tester.pumpWidget(host(NepaliCalendarPicker(
          key: UniqueKey(),
          language: lang,
          devanagariDigits: deva,
          showAdDates: ad,
          currentDate: testToday,
        )));

    testWidgets('titles, weekday names and day numbers', (tester) async {
      useLargeScreen(tester);
      await pumpLang(tester, 'en');
      expect(titleText(tester), 'Baisakh 2082');
      expect(find.text('Mon'), findsOneWidget);
      expect(find.descendant(of: find.byKey(dayBoxKey(NepaliDate(2082, 1, 9))), matching: find.text('9')),
          findsOneWidget);

      await pumpLang(tester, 'ne');
      expect(titleText(tester), 'वैशाख २०८२');
      expect(find.text('सोम'), findsOneWidget);
      expect(find.descendant(of: find.byKey(dayBoxKey(NepaliDate(2082, 1, 9))), matching: find.text('९')),
          findsOneWidget);

      await pumpLang(tester, 'hi');
      expect(titleText(tester), 'वैशाख २०८२');
      expect(find.text('रवि'), findsOneWidget);

      await pumpLang(tester, 'en', deva: true);
      expect(titleText(tester), 'Baisakh २०८२');

      await pumpLang(tester, 'ne', deva: false);
      expect(titleText(tester), 'वैशाख 2082');
    });

    testWidgets('AD dates in the title and cells', (tester) async {
      useLargeScreen(tester);
      await pumpLang(tester, 'en', ad: true);
      expect(tester.widget<Text>(find.byKey(const ValueKey('nepali-picker-ad-title'))).data, 'Apr–May 2025');
      // 1 Baisakh 2082 = 14 April 2025.
      expect(find.descendant(of: find.byKey(dayBoxKey(NepaliDate(2082, 1, 1))), matching: find.text('14')),
          findsOneWidget);
      await pumpLang(tester, 'ne', ad: true);
      expect(tester.widget<Text>(find.byKey(const ValueKey('nepali-picker-ad-title'))).data, 'अप्रिल–मे २०२५');
    });

    testWidgets('accessible day names in each language', (tester) async {
      useLargeScreen(tester);
      final semantics = tester.ensureSemantics();
      await tester.pumpWidget(host(NepaliCalendarPicker(
        language: 'en',
        currentDate: testToday,
        value: NepaliDate(2082, 1, 1),
      )));
      expect(find.bySemanticsLabel('Monday, 1 Baisakh 2082, selected'), findsOneWidget);
      expect(find.bySemanticsLabel('Monday, 15 Baisakh 2082, today'), findsOneWidget);
      expect(NepaliDate(2082, 1, 15).weekday, 1);

      await pumpLang(tester, 'ne');
      expect(find.bySemanticsLabel('सोमबार, १ वैशाख २०८२'), findsOneWidget);
      await pumpLang(tester, 'hi');
      expect(find.bySemanticsLabel('सोमवार, १ वैशाख २०८२'), findsOneWidget);
      semantics.dispose();
    });

    testWidgets('day cells meet the 44 pt tap target guideline', (tester) async {
      useLargeScreen(tester);
      final semantics = tester.ensureSemantics();
      await pumpLang(tester, 'en');
      expect(tester.getSize(find.byKey(dayKey(NepaliDate(2082, 1, 1)))), const Size(44, 44));
      await expectLater(tester, meetsGuideline(iOSTapTargetGuideline));
      semantics.dispose();
    });
  });

  testWidgets('footer: Today and Clear', (tester) async {
    useLargeScreen(tester);
    final chosen = <NepaliDate?>[];
    await tester.pumpWidget(host(NepaliCalendarPicker(
      language: 'en',
      value: NepaliDate(2083, 6, 1),
      currentDate: testToday,
      showClearButton: true,
      onChanged: chosen.add,
    )));
    expect(titleText(tester), 'Asoj 2083');
    await tester.tap(find.byKey(const ValueKey('nepali-picker-today')));
    await tester.pump();
    expect(titleText(tester), 'Baisakh 2082');
    await tester.tap(find.byKey(const ValueKey('nepali-picker-clear')));
    await tester.pump();
    expect(chosen, [testToday, null]);
  });

  testWidgets('dayDecorator adds a dot, a label and a style', (tester) async {
    useLargeScreen(tester);
    final semantics = tester.ensureSemantics();
    final holiday = NepaliDate(2082, 1, 1);
    await tester.pumpWidget(host(NepaliCalendarPicker(
      language: 'en',
      currentDate: testToday,
      dayDecorator: (d) => d == holiday
          ? const NepaliDayDecoration(
              label: 'New Year', dotColor: Colors.green, textStyle: TextStyle(color: Colors.purple), tooltip: 'Nawa Barsa')
          : null,
    )));
    expect(find.bySemanticsLabel('Monday, 1 Baisakh 2082, New Year'), findsOneWidget);
    expect(dayTextStyle(tester, holiday).color, Colors.purple);
    expect(find.byType(Tooltip), findsWidgets);
    semantics.dispose();
  });
}
