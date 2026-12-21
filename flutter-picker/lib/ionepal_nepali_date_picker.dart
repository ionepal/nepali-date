// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).

/// Bikram Sambat (Nepali) date pickers for Flutter: an inline calendar, date and range
/// dialogs, and a form field, in English, Nepali and Hindi, fully themeable.
///
/// Every date, past and future, follows Surya-Dhruva 1.0 (सूर्य-ध्रुव नियम १.०), the fixed
/// Jyotis Patro calendar standard built on the Surya Siddhanta.
///
/// ```dart
/// import 'package:ionepal_nepali_date_picker/ionepal_nepali_date_picker.dart';
///
/// final date = await showNepaliDatePicker(context: context, language: 'en');
/// ```
///
/// This library also exports `package:ionepal_nepali_date` ([NepaliDate] and friends).
library;

export 'package:ionepal_nepali_date/ionepal_nepali_date.dart';

export 'src/calendar_picker.dart';
export 'src/date_field.dart';
export 'src/dialogs.dart' show showNepaliDatePicker, showNepaliDateRangePicker;
export 'src/models.dart' hide PickerText;
export 'src/strings.dart';
export 'src/theme.dart';
