// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).

import 'package:ionepal_nepali_date/ionepal_nepali_date.dart';

/// The words the pickers show and announce, in one language.
///
/// Built-in sets exist for `en`, `ne` and `hi` ([NepaliPickerStrings.of]). An app may pass its own
/// set (for example with different button words) through the `strings` parameter of every widget.
class NepaliPickerStrings {
  /// Creates a set of strings.
  const NepaliPickerStrings({
    required this.today,
    required this.clear,
    required this.cancel,
    required this.ok,
    required this.previousMonth,
    required this.nextMonth,
    required this.previousYear,
    required this.nextYear,
    required this.selectMonth,
    required this.selectYear,
    required this.selectDate,
    required this.selectRange,
    required this.rangeStart,
    required this.rangeEnd,
    required this.placeholder,
    required this.openCalendar,
    required this.invalidDate,
    required this.outOfRange,
    required this.unavailableDate,
    required this.todaySuffix,
    required this.selectedSuffix,
    required this.unavailableSuffix,
    required this.adMonthShortNames,
  });

  /// "Today" button.
  final String today;

  /// "Clear" button.
  final String clear;

  /// "Cancel" button (dialogs).
  final String cancel;

  /// "OK" button (dialogs).
  final String ok;

  /// Tooltip / accessible name of the previous-month button.
  final String previousMonth;

  /// Tooltip / accessible name of the next-month button.
  final String nextMonth;

  /// Tooltip / accessible name of the previous-year button (month list).
  final String previousYear;

  /// Tooltip / accessible name of the next-year button (month list).
  final String nextYear;

  /// Accessible hint of the title when it opens the month list.
  final String selectMonth;

  /// Accessible hint of the title when it opens the year list.
  final String selectYear;

  /// Heading of the single-date dialog.
  final String selectDate;

  /// Heading of the range dialog.
  final String selectRange;

  /// Label of the start of a range.
  final String rangeStart;

  /// Label of the end of a range.
  final String rangeEnd;

  /// Default placeholder of [NepaliDateField].
  final String placeholder;

  /// Tooltip of the calendar button of [NepaliDateField].
  final String openCalendar;

  /// Error shown when typed text is not a date.
  final String invalidDate;

  /// Error shown when a typed date is outside `minDate`–`maxDate`.
  final String outOfRange;

  /// Error shown when a typed date is disabled by `isDateDisabled`.
  final String unavailableDate;

  /// Added to a day's accessible name when it is today.
  final String todaySuffix;

  /// Added to a day's accessible name when it is selected.
  final String selectedSuffix;

  /// Added to a day's accessible name when it cannot be chosen.
  final String unavailableSuffix;

  /// Short AD month names, January first (for `showAdDates`).
  final List<String> adMonthShortNames;

  /// English.
  static const NepaliPickerStrings en = NepaliPickerStrings(
    today: 'Today',
    clear: 'Clear',
    cancel: 'Cancel',
    ok: 'OK',
    previousMonth: 'Previous month',
    nextMonth: 'Next month',
    previousYear: 'Previous year',
    nextYear: 'Next year',
    selectMonth: 'Choose month',
    selectYear: 'Choose year',
    selectDate: 'Select date',
    selectRange: 'Select dates',
    rangeStart: 'Start',
    rangeEnd: 'End',
    placeholder: 'YYYY-MM-DD',
    openCalendar: 'Open calendar',
    invalidDate: 'Enter a date such as 2082-01-15',
    outOfRange: 'This date is outside the allowed range',
    unavailableDate: 'This date cannot be chosen',
    todaySuffix: 'today',
    selectedSuffix: 'selected',
    unavailableSuffix: 'unavailable',
    adMonthShortNames: ['Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun', 'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec'],
  );

  /// Nepali (नेपाली).
  static const NepaliPickerStrings ne = NepaliPickerStrings(
    today: 'आज',
    clear: 'हटाउनुहोस्',
    cancel: 'रद्द',
    ok: 'ठीक छ',
    previousMonth: 'अघिल्लो महिना',
    nextMonth: 'अर्को महिना',
    previousYear: 'अघिल्लो वर्ष',
    nextYear: 'अर्को वर्ष',
    selectMonth: 'महिना छान्नुहोस्',
    selectYear: 'वर्ष छान्नुहोस्',
    selectDate: 'मिति छान्नुहोस्',
    selectRange: 'मितिहरू छान्नुहोस्',
    rangeStart: 'सुरु',
    rangeEnd: 'अन्त्य',
    placeholder: 'वर्ष-महिना-गते',
    openCalendar: 'पात्रो खोल्नुहोस्',
    invalidDate: '२०८२-०१-१५ जस्तो मिति लेख्नुहोस्',
    outOfRange: 'यो मिति अनुमति दिइएको अवधिभन्दा बाहिर छ',
    unavailableDate: 'यो मिति छान्न मिल्दैन',
    todaySuffix: 'आज',
    selectedSuffix: 'छानिएको',
    unavailableSuffix: 'उपलब्ध छैन',
    adMonthShortNames: [
      'जनवरी',
      'फेब्रुअरी',
      'मार्च',
      'अप्रिल',
      'मे',
      'जुन',
      'जुलाई',
      'अगस्ट',
      'सेप्टेम्बर',
      'अक्टोबर',
      'नोभेम्बर',
      'डिसेम्बर'
    ],
  );

  /// Hindi (हिन्दी).
  static const NepaliPickerStrings hi = NepaliPickerStrings(
    today: 'आज',
    clear: 'हटाएँ',
    cancel: 'रद्द करें',
    ok: 'ठीक है',
    previousMonth: 'पिछला महीना',
    nextMonth: 'अगला महीना',
    previousYear: 'पिछला वर्ष',
    nextYear: 'अगला वर्ष',
    selectMonth: 'महीना चुनें',
    selectYear: 'वर्ष चुनें',
    selectDate: 'तिथि चुनें',
    selectRange: 'तिथियाँ चुनें',
    rangeStart: 'आरंभ',
    rangeEnd: 'अंत',
    placeholder: 'वर्ष-माह-दिन',
    openCalendar: 'कैलेंडर खोलें',
    invalidDate: '२०८२-०१-१५ जैसी तिथि लिखें',
    outOfRange: 'यह तिथि अनुमत अवधि से बाहर है',
    unavailableDate: 'यह तिथि नहीं चुनी जा सकती',
    todaySuffix: 'आज',
    selectedSuffix: 'चुनी गई',
    unavailableSuffix: 'उपलब्ध नहीं',
    adMonthShortNames: [
      'जनवरी',
      'फ़रवरी',
      'मार्च',
      'अप्रैल',
      'मई',
      'जून',
      'जुलाई',
      'अगस्त',
      'सितंबर',
      'अक्टूबर',
      'नवंबर',
      'दिसंबर'
    ],
  );

  /// The built-in set for `en`, `ne` or `hi`. Throws [NepaliDateError] for any other code.
  static NepaliPickerStrings of(String language) {
    switch (language) {
      case 'en':
        return en;
      case 'ne':
        return ne;
      case 'hi':
        return hi;
    }
    throw NepaliDateError('Language must be en, ne or hi, not $language');
  }
}
