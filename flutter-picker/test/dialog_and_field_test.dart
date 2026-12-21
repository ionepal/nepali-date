// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).

// Material from the Flutter SDK (deprecated in favour of package:material_ui since 3.47, but that
// package would be an extra dependency and is not in Flutter 3.27-3.46); kept on purpose.
// ignore: deprecated_member_use
import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:ionepal_nepali_date_picker/ionepal_nepali_date_picker.dart';

import 'test_helpers.dart';

/// An app with one button that runs [open] and keeps its result.
class _Opener<T> extends StatelessWidget {
  const _Opener(this.open, this.results);
  final Future<T> Function(BuildContext context) open;
  final List<T> results;

  @override
  Widget build(BuildContext context) => MaterialApp(
        home: Scaffold(
          body: Builder(
            builder: (context) => TextButton(
              key: const ValueKey('open'),
              onPressed: () async => results.add(await open(context)),
              child: const Text('open'),
            ),
          ),
        ),
      );
}

void main() {
  group('date dialog', () {
    testWidgets('returns the chosen date', (tester) async {
      useLargeScreen(tester);
      final results = <NepaliDate?>[];
      var opened = 0, closed = 0;
      await tester.pumpWidget(_Opener(
        (context) => showNepaliDatePicker(
          context: context,
          language: 'en',
          currentDate: testToday,
          onOpen: () => opened++,
          onClose: () => closed++,
        ),
        results,
      ));
      await tester.tap(find.byKey(const ValueKey('open')));
      await tester.pumpAndSettle();
      expect(find.text('Select date'), findsOneWidget);
      await tester.tap(find.byKey(dayKey(NepaliDate(2082, 1, 20))));
      await tester.pump();
      expect(tester.widget<Text>(find.byKey(const ValueKey('nepali-dialog-summary'))).data, 'Sat, 20 Baisakh 2082');
      await tester.tap(find.byKey(const ValueKey('nepali-dialog-ok')));
      await tester.pumpAndSettle();
      expect(results, [NepaliDate(2082, 1, 20)]);
      expect((opened, closed), (1, 1));
    });

    testWidgets('Cancel returns null and keeps nothing', (tester) async {
      useLargeScreen(tester);
      final results = <NepaliDate?>[];
      await tester.pumpWidget(_Opener(
        (context) => showNepaliDatePicker(
            context: context, language: 'en', currentDate: testToday, initialDate: NepaliDate(2082, 3, 3)),
        results,
      ));
      await tester.tap(find.byKey(const ValueKey('open')));
      await tester.pumpAndSettle();
      expect(titleText(tester), 'Asar 2082');
      await tester.tap(find.byKey(dayKey(NepaliDate(2082, 3, 10))));
      await tester.tap(find.byKey(const ValueKey('nepali-dialog-cancel')));
      await tester.pumpAndSettle();
      expect(results, [null]);
    });

    testWidgets('bottom sheet form returns the chosen date', (tester) async {
      useLargeScreen(tester);
      final results = <NepaliDate?>[];
      await tester.pumpWidget(_Opener(
        (context) =>
            showNepaliDatePicker(context: context, language: 'ne', currentDate: testToday, useBottomSheet: true),
        results,
      ));
      await tester.tap(find.byKey(const ValueKey('open')));
      await tester.pumpAndSettle();
      await tester.tap(find.byKey(dayKey(NepaliDate(2082, 1, 2))));
      await tester.tap(find.byKey(const ValueKey('nepali-dialog-ok')));
      await tester.pumpAndSettle();
      expect(results, [NepaliDate(2082, 1, 2)]);
    });

    testWidgets('range dialog returns an ordered range', (tester) async {
      useLargeScreen(tester);
      final results = <NepaliDateRange?>[];
      await tester.pumpWidget(_Opener(
        (context) => showNepaliDateRangePicker(context: context, language: 'en', currentDate: testToday),
        results,
      ));
      await tester.tap(find.byKey(const ValueKey('open')));
      await tester.pumpAndSettle();
      expect(find.text('Select dates'), findsOneWidget);
      await tester.tap(find.byKey(dayKey(NepaliDate(2082, 1, 20))));
      await tester.pump();
      // the end is chosen in the next month; the view must stay there
      await tester.tap(find.byKey(const ValueKey('nepali-picker-next')));
      await tester.pump();
      await tester.tap(find.byKey(dayKey(NepaliDate(2082, 2, 3))));
      await tester.pump();
      expect(titleText(tester), 'Jestha 2082');
      await tester.tap(find.byKey(const ValueKey('nepali-dialog-ok')));
      await tester.pumpAndSettle();
      expect(results, [NepaliDateRange(NepaliDate(2082, 1, 20), NepaliDate(2082, 2, 3))]);

      // second tap earlier than the first: swapped
      await tester.tap(find.byKey(const ValueKey('open')));
      await tester.pumpAndSettle();
      await tester.tap(find.byKey(dayKey(NepaliDate(2082, 1, 20))));
      await tester.pump();
      await tester.tap(find.byKey(dayKey(NepaliDate(2082, 1, 10))));
      await tester.pump();
      await tester.tap(find.byKey(const ValueKey('nepali-dialog-ok')));
      await tester.pumpAndSettle();
      expect(results.last!.start, NepaliDate(2082, 1, 10));
      expect(results.last!.end, NepaliDate(2082, 1, 20));
    });
  });

  group('NepaliDateField', () {
    Future<(GlobalKey<FormState>, List<NepaliDate?>)> pumpField(
      WidgetTester tester, {
      NepaliDate? min,
      FormFieldValidator<NepaliDate>? validator,
      String language = 'en',
    }) async {
      final formKey = GlobalKey<FormState>();
      final changes = <NepaliDate?>[];
      await tester.pumpWidget(host(Form(
        key: formKey,
        child: SizedBox(
          width: 360,
          child: NepaliDateField(
            language: language,
            currentDate: testToday,
            minDate: min,
            isDateDisabled: (d) => d == NepaliDate(2082, 1, 6),
            validator: validator,
            onChanged: changes.add,
          ),
        ),
      )));
      return (formKey, changes);
    }

    testWidgets('typed dates in every accepted form', (tester) async {
      useLargeScreen(tester);
      final (formKey, changes) = await pumpField(tester);
      await tester.enterText(find.byType(TextFormField), '2082/1/5');
      expect(changes.last, NepaliDate(2082, 1, 5));
      await tester.enterText(find.byType(TextFormField), '२०८२-०२-१०');
      expect(changes.last, NepaliDate(2082, 2, 10));
      await tester.enterText(find.byType(TextFormField), ' 2082.03.01 ');
      expect(changes.last, NepaliDate(2082, 3, 1));
      expect(formKey.currentState!.validate(), isTrue);

      // leaving the field shows the value in the display format
      FocusManager.instance.primaryFocus?.unfocus();
      await tester.pump();
      expect(find.text('1 Asar 2082'), findsOneWidget);
      expect(formKey.currentState!.validate(), isTrue);
    });

    testWidgets('invalid, out-of-range and disabled text fails validation', (tester) async {
      useLargeScreen(tester);
      final (formKey, changes) = await pumpField(tester, min: NepaliDate(2082, 1, 3));
      await tester.enterText(find.byType(TextFormField), 'abc');
      expect(formKey.currentState!.validate(), isFalse);
      await tester.pump();
      expect(find.text('Enter a date such as 2082-01-15'), findsOneWidget);

      await tester.enterText(find.byType(TextFormField), '2082-01-32x');
      expect(formKey.currentState!.validate(), isFalse);

      await tester.enterText(find.byType(TextFormField), '2082-01-02');
      expect(formKey.currentState!.validate(), isFalse);
      await tester.pump();
      expect(find.text('This date is outside the allowed range'), findsOneWidget);

      await tester.enterText(find.byType(TextFormField), '2082-01-06');
      expect(formKey.currentState!.validate(), isFalse);
      await tester.pump();
      expect(find.text('This date cannot be chosen'), findsOneWidget);
      expect(changes.whereType<NepaliDate>(), isEmpty);
    });

    testWidgets('app validator runs after the built-in checks', (tester) async {
      useLargeScreen(tester);
      final (formKey, _) = await pumpField(tester, validator: (d) => d == null ? 'Required' : null);
      expect(formKey.currentState!.validate(), isFalse);
      await tester.pump();
      expect(find.text('Required'), findsOneWidget);
      await tester.enterText(find.byType(TextFormField), '2082-01-09');
      expect(formKey.currentState!.validate(), isTrue);
    });

    testWidgets('Nepali error messages and display', (tester) async {
      useLargeScreen(tester);
      final (formKey, _) = await pumpField(tester, language: 'ne');
      expect(find.text('वर्ष-महिना-गते'), findsOneWidget); // placeholder
      await tester.enterText(find.byType(TextFormField), 'x');
      expect(formKey.currentState!.validate(), isFalse);
      await tester.pump();
      expect(find.text('२०८२-०१-१५ जस्तो मिति लेख्नुहोस्'), findsOneWidget);
      await tester.enterText(find.byType(TextFormField), '२०८२-०१-०१');
      FocusManager.instance.primaryFocus?.unfocus();
      await tester.pump();
      expect(find.text('१ वैशाख २०८२'), findsOneWidget);
    });

    testWidgets('calendar button opens the dialog and fills the field', (tester) async {
      useLargeScreen(tester);
      final (formKey, changes) = await pumpField(tester);
      await tester.tap(find.byKey(const ValueKey('nepali-field-open')));
      await tester.pumpAndSettle();
      await tester.tap(find.byKey(dayKey(NepaliDate(2082, 1, 20))));
      await tester.tap(find.byKey(const ValueKey('nepali-dialog-ok')));
      await tester.pumpAndSettle();
      expect(find.text('20 Baisakh 2082'), findsOneWidget);
      expect(changes, [NepaliDate(2082, 1, 20)]);
      expect(formKey.currentState!.validate(), isTrue);

      // cancel keeps the value
      await tester.tap(find.byKey(const ValueKey('nepali-field-open')));
      await tester.pumpAndSettle();
      expect(tester.widget<Text>(find.byKey(const ValueKey('nepali-dialog-summary'))).data, 'Sat, 20 Baisakh 2082');
      await tester.tap(find.byKey(const ValueKey('nepali-dialog-cancel')));
      await tester.pumpAndSettle();
      expect(find.text('20 Baisakh 2082'), findsOneWidget);
      expect(changes, hasLength(1));
    });
  });
}
