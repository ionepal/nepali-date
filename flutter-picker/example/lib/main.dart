// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).

// Material from the Flutter SDK (deprecated in favour of package:material_ui since 3.47); kept so the
// example needs nothing beyond the SDK.
// ignore: deprecated_member_use
import 'package:flutter/material.dart';
import 'package:ionepal_nepali_date_picker/ionepal_nepali_date_picker.dart';

void main() => runApp(const PickerDemoApp());

/// The demo app: several configured pickers on one page.
class PickerDemoApp extends StatefulWidget {
  /// Creates the demo app.
  const PickerDemoApp({super.key});

  @override
  State<PickerDemoApp> createState() => _PickerDemoAppState();
}

class _PickerDemoAppState extends State<PickerDemoApp> {
  bool _dark = false;

  @override
  Widget build(BuildContext context) {
    ThemeData theme(Brightness b) => ThemeData(
          colorScheme: ColorScheme.fromSeed(seedColor: const Color(0xFFB3261E), brightness: b),
          // App-wide picker settings as a ThemeExtension (every picker below uses them).
          extensions: const [NepaliDatePickerThemeData(borderRadius: 20)],
        );
    return MaterialApp(
      title: 'ionepal Nepali Date Picker',
      debugShowCheckedModeBanner: false,
      theme: theme(Brightness.light),
      darkTheme: theme(Brightness.dark),
      themeMode: _dark ? ThemeMode.dark : ThemeMode.light,
      home: DemoPage(dark: _dark, onToggleDark: () => setState(() => _dark = !_dark)),
    );
  }
}

/// The page with the pickers.
class DemoPage extends StatefulWidget {
  /// Creates the page.
  const DemoPage({super.key, required this.dark, required this.onToggleDark});

  /// Whether the dark theme is on.
  final bool dark;

  /// Switches between light and dark.
  final VoidCallback onToggleDark;

  @override
  State<DemoPage> createState() => _DemoPageState();
}

class _DemoPageState extends State<DemoPage> {
  NepaliDate? _single = NepaliDate.today();
  NepaliDate? _rangeStart, _rangeEnd;
  String _dialogResult = '–';
  final _formKey = GlobalKey<FormState>();
  NepaliDate? _birthDate;

  // Example holidays for the day decorator.
  static final Map<NepaliDate, String> _holidays = {
    NepaliDate(2082, 1, 1): 'New Year',
    NepaliDate(2082, 6, 16): 'Ghatasthapana',
    NepaliDate(2082, 7, 3): 'Laxmi Puja',
  };

  Widget _section(String title, Widget child) => Padding(
        padding: const EdgeInsets.all(12),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Text(title, style: Theme.of(context).textTheme.titleMedium),
            const SizedBox(height: 8),
            child,
          ],
        ),
      );

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        title: const Text('ionepal Nepali Date Picker'),
        actions: [
          IconButton(
            tooltip: 'Light / dark',
            icon: Icon(widget.dark ? Icons.light_mode : Icons.dark_mode),
            onPressed: widget.onToggleDark,
          ),
        ],
      ),
      body: SingleChildScrollView(
        padding: const EdgeInsets.all(8),
        child: Wrap(
          children: [
            _section(
              'Nepali (default), app colours',
              NepaliCalendarPicker(
                value: _single,
                showClearButton: true,
                onChanged: (d) => setState(() => _single = d),
              ),
            ),
            _section(
              'English, AD dates, Monday first, holidays',
              NepaliCalendarPicker(
                language: 'en',
                firstDayOfWeek: 1,
                showAdDates: true,
                value: _single,
                onChanged: (d) => setState(() => _single = d),
                dayDecorator: (d) {
                  final name = _holidays[d];
                  return name == null
                      ? null
                      : NepaliDayDecoration(label: name, tooltip: name, dotColor: Colors.green.shade700);
                },
              ),
            ),
            _section(
              'Hindi, range, limits, no weekends',
              NepaliCalendarPicker(
                language: 'hi',
                mode: NepaliPickerMode.range,
                rangeStart: _rangeStart,
                rangeEnd: _rangeEnd,
                weekendDays: const [0, 6],
                minDate: NepaliDate.today().minusDays(10),
                maxDate: NepaliDate.today().plusMonths(3),
                isDateDisabled: (d) => d.weekday == 6,
                onRangeChanged: (a, b) => setState(() {
                  _rangeStart = a;
                  _rangeEnd = b;
                }),
              ),
            ),
            _section(
              'Dark preset, ASCII digits, compact',
              NepaliCalendarPicker(
                language: 'ne',
                devanagariDigits: false,
                theme: NepaliDatePickerThemeData.dark().copyWith(cellSize: 40, fontSize: 14),
                showTodayButton: false,
              ),
            ),
            _section(
              'Dialogs and a form field',
              SizedBox(
                width: 340,
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.stretch,
                  children: [
                    FilledButton(
                      onPressed: () async {
                        final d = await showNepaliDatePicker(context: context, initialDate: _single, showAdDates: true);
                        if (d != null) setState(() => _dialogResult = d.format('d MMMM yyyy, EEEE', 'ne'));
                      },
                      child: const Text('Date dialog'),
                    ),
                    const SizedBox(height: 8),
                    OutlinedButton(
                      onPressed: () async {
                        final r = await showNepaliDateRangePicker(context: context, language: 'en');
                        if (r != null) {
                          setState(() => _dialogResult = '${r.start} – ${r.end} (${r.lengthInDays} days)');
                        }
                      },
                      child: const Text('Range dialog'),
                    ),
                    const SizedBox(height: 8),
                    OutlinedButton(
                      onPressed: () async {
                        final d = await showNepaliDatePicker(context: context, language: 'en', useBottomSheet: true);
                        if (d != null) setState(() => _dialogResult = d.toString());
                      },
                      child: const Text('Bottom sheet'),
                    ),
                    const SizedBox(height: 8),
                    Text('Result: $_dialogResult'),
                    const SizedBox(height: 16),
                    Form(
                      key: _formKey,
                      child: Column(
                        crossAxisAlignment: CrossAxisAlignment.stretch,
                        children: [
                          NepaliDateField(
                            language: 'en',
                            maxDate: NepaliDate.today(),
                            decoration: const InputDecoration(
                              labelText: 'Date of birth (BS)',
                              border: OutlineInputBorder(),
                            ),
                            validator: (d) => d == null ? 'Please enter your date of birth' : null,
                            onSaved: (d) => _birthDate = d,
                          ),
                          const SizedBox(height: 8),
                          FilledButton.tonal(
                            onPressed: () {
                              if (_formKey.currentState!.validate()) {
                                _formKey.currentState!.save();
                                ScaffoldMessenger.of(context)
                                    .showSnackBar(SnackBar(content: Text('Saved: $_birthDate')));
                              }
                            },
                            child: const Text('Save'),
                          ),
                        ],
                      ),
                    ),
                  ],
                ),
              ),
            ),
          ],
        ),
      ),
    );
  }
}
