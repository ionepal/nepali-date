# Nepali date for Java, Kotlin and Android: BS to AD converter and calendar

[![Nepali date for Java: BS to AD conversion, code and results](https://raw.githubusercontent.com/ionepal/nepali-date/main/assets/code-java.png)](https://ionepal.com/nepali-date-picker)

```kotlin
implementation("com.ionepal:nepali-date:1.0.1")
```

[![Nepali date functions: BS to AD converter, Nepal fiscal year, age between dates, monthly due dates, three languages and year calendar](https://raw.githubusercontent.com/ionepal/nepali-date/main/assets/functions.png)](https://ionepal.com/nepali-date-picker)

**[Try it live](https://ionepal.com/nepali-date-picker)** · [All languages and pickers](https://github.com/ionepal/nepali-date) · [Report a problem](https://github.com/ionepal/nepali-date/issues)

Need a calendar to click? See the ready-made pickers: [Android Views and Jetpack Compose](https://github.com/ionepal/nepali-date/tree/main/android-picker).

Using this in your bank or app? Tell us: info@ionepal.com

Official Bikram Sambat (Nepali) date library for Android Studio, Kotlin and any JVM, by **Jyotis Patro**
([ionepal.com](https://ionepal.com/for-banks)). Java 8 bytecode, no dependencies, works on every Android version.

## Install

Gradle (Kotlin DSL):

```kotlin
dependencies {
    implementation("com.ionepal:nepali-date:1.0.1")
}
```

Gradle (Groovy): `implementation 'com.ionepal:nepali-date:1.0.1'`

Maven:

```xml
<dependency>
  <groupId>com.ionepal</groupId>
  <artifactId>nepali-date</artifactId>
  <version>1.0.1</version>
</dependency>
```

## Java

```java
import com.ionepal.nepalidate.*;
import java.util.List;

NepaliDate d = NepaliDate.fromAd(2025, 4, 14);      // 2082-01-01
NepaliDate.today();                                 // today in Nepal (UTC + 5:45), whatever the device time zone
d.toAd();                                           // AdDate 2025-04-14 (getYear/getMonth/getDay)

// arithmetic, like an English date
d.plusDays(45);  d.minusWeeks(2);  d.plusMonths(1);  d.plusYears(20);
NepaliDate.of(2082, 3, 32).plusMonths(1);           // 2082-04-31: the day is kept or moved to the month's last day
d.lastDayOfMonth();  d.withDay(15);

// differences and ages
NepaliDate.of(2050, 5, 10).periodUntil(NepaliDate.of(2082, 9, 6));  // P32Y3M25D (getYears/getMonths/getDays)
d.daysUntil(NepaliDate.of(2083, 1, 1));
d.isBefore(NepaliDate.today());

// Nepal fiscal year (1 Shrawan to the end of Asar)
NepaliDate.of(2082, 9, 6).getFiscalYear();          // 2082
NepaliDate.of(2082, 9, 6).getFiscalQuarter();       // 2
NepaliDate.of(2082, 9, 6).fiscalYearLabel("ne");    // "२०८२/८३"

// names, formatting and parsing in "en" (default), "ne" and "hi"
d.format("d MMMM yyyy, EEEE", "ne");                // "१ वैशाख २०८२, सोमबार"
d.format("EEE dd/MM/yy");                           // "Mon 01/01/82"
NepaliDate.parse("२०८२/१/१");                       // 2082-01-01

// a month as weeks (Sunday first, null outside the month) for calendar screens
List<List<NepaliDate>> weeks = NepaliDate.monthGrid(2082, 1);

// short helpers
BsCalendar.daysInMonth(2082, 1);                    // 31
BsCalendar.bsToAd(2082, 1, 1);                      // 2025-04-14
BsCalendar.monthNames("ne");                        // a copy of the 12 names
```

## Kotlin

Getters read as properties:

```kotlin
import com.ionepal.nepalidate.*

val d = NepaliDate.fromAd(2025, 4, 14)
println("${d.year}-${d.month}-${d.day}, weekday ${d.weekday}, fiscal year ${d.fiscalYear}")
val label = d.format("d MMMM yyyy, EEEE", "ne")
val age = NepaliDate.of(2050, 5, 10).periodUntil(NepaliDate.today())
println("${age.years} years ${age.months} months ${age.days} days")
if (d < NepaliDate.today()) println("in the past")   // NepaliDate is Comparable
```

## java.time

`JavaTimeInterop.toLocalDate(d)` and `JavaTimeInterop.fromLocalDate(localDate)` convert by day count, so the
same day is always kept. On Android they need API 26+ or
[core library desugaring](https://developer.android.com/studio/write/java8-support#library-desugaring).
They live in their own class on purpose: `NepaliDate` never refers to `java.time`, so it loads (including
under reflection and Java serialization) on every Android version. Without `java.time` you can use
`d.toEpochDay()` and `NepaliDate.fromEpochDay(n)`.

`LocalDate` counts days in the proleptic Gregorian calendar, so before AD 1582-10-15 its labels differ from
`toAd()` (which uses the Julian calendar there, the historical convention); the day is the same.

## Reference

Format tokens: `yyyy` `yy` `MMMM` `MM` `M` `dd` `d` `EEEE` `EEE`; text in single quotes is copied (`''` is one
quote). Weekday numbers are 0 = Sunday … 6 = Saturday. Invalid dates, unknown pattern letters or language
codes, and results outside BS 1000–5001 throw `NepaliDateException` (an `IllegalArgumentException`).
`NepaliDate`, `AdDate` and `NepaliPeriod` are immutable, thread-safe and `Serializable`.
Every function is defined in [SPEC.md](https://github.com/ionepal/nepali-date/blob/main/SPEC.md).

## Where the dates come from

The library covers BS 1000 to BS 5001. Every date, past and future, follows Surya-Dhruva 1.0 (सूर्य-ध्रुव नियम १.०),
the fixed Jyotis Patro calendar standard built on the Surya Siddhanta. The table is frozen: no date will ever
change under version 1.0. See https://ionepal.com/surya-dhruva.

`BsCalendar.CALENDAR_RULE` is `"Surya-Dhruva 1.0"` and `BsCalendar.DATA_VERSION` names the table release.

## Building and testing

The library has no dependencies. The conformance test is a plain Java program that checks every shared
vector in `../conformance/vectors.json`; with a JDK (9 or later) it runs without Gradle:

```sh
sh run-tests.sh
```

With Gradle, `gradle check` runs the same test (task `conformanceTest`).

Publishing to Maven Central runs on CI: the release job runs `gradle check publish` with the signing key in
the `SIGNING_KEY` / `SIGNING_PASSWORD` environment variables and uploads the signed artifacts.

## Licence

Free to use, including in commercial software. Modified copies may not be published. See [LICENSE](LICENSE).
Questions and corrections: [ionepal.com/ask](https://ionepal.com/ask). More: <https://ionepal.com/for-banks>.
