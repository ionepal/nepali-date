# Changelog

## 1.0.1

- Pictures, a shorter README beginning and a clearer description; a live demo at https://ionepal.com/nepali-date-picker.
- No change to any date, function or setting.

## 1.0.0

First release of `com.ionepal:nepali-date-picker` for Android, built on `com.ionepal:nepali-date` 1.0.0.

- Classic Views: `NepaliCalendarView` (inline), `NepaliDatePickerDialog` (builder, no DialogFragment) and
  `NepaliDateInputView` (text field that accepts typed dates and opens the dialog). Every setting as a property
  and as an XML attribute; theming with the `NepaliDatePicker` style, the `nepaliDatePickerStyle` theme
  attribute, `np…` colour attributes or `NepaliPickerTheme`, defaulting to the app theme colours.
- Jetpack Compose: `NepaliDatePicker`, `NepaliDateRangePicker`, `NepaliDatePickerDialog`, `NepaliDateField`,
  `NepaliDateRangeField`, `rememberNepaliDatePickerState`, `NepaliDatePickerDefaults.colors()` from
  `MaterialTheme`, light and dark presets.
- Single date or range; min/max limits; disabled days; holiday and event decorations; AD dates; Today and Clear;
  month and year choosers; keyboard and D-pad navigation; TalkBack names for every day.
- English, Nepali and Hindi, with Devanagari digits. Every date follows Surya-Dhruva 1.0.
