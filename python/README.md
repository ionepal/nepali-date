# Nepali date for Python: BS to AD converter and calendar

[![Nepali date for Python: BS to AD conversion, code and results](https://raw.githubusercontent.com/ionepal/nepali-date/main/assets/code-python.png)](https://ionepal.com/nepali-date-picker)

```sh
pip install ionepal-nepali-date
```

[![Nepali date functions: BS to AD converter, Nepal fiscal year, age between dates, monthly due dates, three languages and year calendar](https://raw.githubusercontent.com/ionepal/nepali-date/main/assets/functions.png)](https://ionepal.com/nepali-date-picker)

**[Try it live](https://ionepal.com/nepali-date-picker)** · [All languages and pickers](https://github.com/ionepal/nepali-date) · [Report a problem](https://github.com/ionepal/nepali-date/issues)

Need a calendar to click? See the ready-made pickers: [a web picker for your Django or Flask pages](https://www.npmjs.com/package/@ionepal/nepali-date-picker).

Using this in your bank or app? Tell us: info@ionepal.com

Official Bikram Sambat (Nepali) date library for Python, by **Jyotis Patro**
([ionepal.com](https://ionepal.com/for-banks)). Python 3.8+, standard library only, type hints included.

```sh
pip install ionepal-nepali-date
```

```python
from datetime import date
from ionepal_nepali_date import NepaliDate

d = NepaliDate.from_ad(2025, 4, 14)            # NepaliDate(2082, 1, 1); str(d) == "2082-01-01"
NepaliDate.today()                             # today in Nepal (UTC + 5:45)
d.to_ad()                                      # (2025, 4, 14)
d.to_date()                                    # datetime.date(2025, 4, 14)
NepaliDate.from_date(date(2025, 4, 14))        # NepaliDate(2082, 1, 1)

# arithmetic, like an English date
d.plus_days(45); d.minus_weeks(2); d.plus_months(1); d.plus_years(20)
d + 45; d - 7                                  # days; (date - date) gives the days between them
NepaliDate(2082, 3, 32).plus_months(1)         # 2082-04-31: the day is kept or moved to the month's last day
d.last_day_of_month(); d.with_day(15)

# differences and ages
NepaliDate(2050, 5, 10).period_until(NepaliDate(2082, 9, 6))   # NepaliPeriod(years=32, months=3, days=25)
d.days_until(NepaliDate(2083, 1, 1))           # 365
d < NepaliDate.today()

# Nepal fiscal year (1 Shrawan to the end of Asar)
NepaliDate(2082, 9, 6).fiscal_year            # 2082
NepaliDate(2082, 9, 6).fiscal_quarter         # 2
NepaliDate(2082, 9, 6).fiscal_year_label("ne")  # "२०८२/८३"

# names, formatting and parsing in en / ne / hi
d.format("d MMMM yyyy, EEEE", "ne")            # "१ वैशाख २०८२, सोमबार"
d.format("EEE dd/MM/yy")                       # "Mon 01/01/82"
f"{d:yyyy/MM/dd}"                              # "2082/01/01"
NepaliDate.parse("२०८२/१/१")                   # NepaliDate(2082, 1, 1)

# a month as weeks (Sunday first, None outside the month) for calendar screens
NepaliDate.month_grid(2082, 1)
```

Short functions are also available: `ad_to_bs(y, m, d)`, `bs_to_ad(y, m, d)` (both return tuples),
`days_in_month`, `days_in_year`, `is_valid_bs`, `to_devanagari`, `to_ascii_digits`.

Notes:

- **Weekday**: `d.weekday` is 0 = Sunday … 6 = Saturday, as in Nepal. Python's own `date.weekday()` is
  0 = Monday, so do not mix the two.
- **AD dates**: `from_ad(y, m, d)` and `to_ad()` use the Gregorian calendar from 1582-10-15 and the Julian
  calendar before it. `from_date()` and `to_date()` convert by day count (`datetime.date` is proleptic Gregorian),
  so before 1582 the labels differ but the day is the same. `from_date()` reads only the date part of a `datetime`.
- `NepaliDate` is immutable and hashable; `==`, `<`, `sorted()` and `set` work by day.
- Format tokens: `yyyy` `yy` `MMMM` `MM` `M` `dd` `d` `EEEE` `EEE`; text in single quotes is copied.
- Invalid dates and results outside BS 1000–5001 raise `NepaliDateError` (a `ValueError`).
- Every function is defined in [SPEC.md](https://github.com/ionepal/nepali-date/blob/main/SPEC.md).

## Where the dates come from

Every date, past and future, follows Surya-Dhruva 1.0 (सूर्य-ध्रुव नियम १.०), the fixed Jyotis Patro calendar
standard built on the Surya Siddhanta. The table is frozen: no date will ever change under version 1.0.
See https://ionepal.com/surya-dhruva.
The website, API, widget and every ionepal library use the same table (`CALENDAR_RULE`, `DATA_VERSION`).

## Licence

Free to use, including in commercial software. Modified copies may not be published. See [LICENSE](LICENSE).
Questions and corrections: [ionepal.com/ask](https://ionepal.com/ask). More: [ionepal.com/for-banks](https://ionepal.com/for-banks).
