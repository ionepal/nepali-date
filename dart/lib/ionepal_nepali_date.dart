// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).

/// Bikram Sambat (Nepali) dates for Dart and Flutter: conversion to and from AD, arithmetic,
/// Nepal fiscal year, month grids for calendar screens, and formatting in English, Nepali and Hindi.
///
/// ```dart
/// import 'package:ionepal_nepali_date/ionepal_nepali_date.dart';
///
/// final d = NepaliDate.fromAd(2025, 4, 14); // 2082-01-01
/// print(d.format('d MMMM yyyy, EEEE', 'ne')); // १ वैशाख २०८२, सोमबार
/// ```
library;

export 'src/nepali_date.dart';
