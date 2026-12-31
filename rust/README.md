# Nepali date for Rust: BS to AD converter and calendar

[![Nepali date for Rust: BS to AD conversion, code and results](https://raw.githubusercontent.com/ionepal/nepali-date/main/assets/code-rust.png)](https://ionepal.com/nepali-date-picker)

```sh
cargo add ionepal-nepali-date
```

[![Nepali date functions: BS to AD converter, Nepal fiscal year, age between dates, monthly due dates, three languages and year calendar](https://raw.githubusercontent.com/ionepal/nepali-date/main/assets/functions.png)](https://ionepal.com/nepali-date-picker)

**[Try it live](https://ionepal.com/nepali-date-picker)** · [All languages and pickers](https://github.com/ionepal/nepali-date) · [Report a problem](https://github.com/ionepal/nepali-date/issues)

Need a calendar to click? See the ready-made pickers: [all platforms](https://github.com/ionepal/nepali-date).

Using this in your bank or app? Tell us: info@ionepal.com

Bikram Sambat (BS, Nepali) dates for Rust: conversion to and from AD, date arithmetic, the Nepal fiscal
year, month grids for calendar screens, and formatting in English, Nepali and Hindi. No dependencies, no
unsafe code.

```
cargo add ionepal-nepali-date
```

```rust
use ionepal_nepali_date::{Lang, NepaliDate};
```

## Where the dates come from

The crate covers **BS 1000 Baisakh 1 to the last day of BS 5001 Chaitra**. Every date, past and future,
follows Surya-Dhruva 1.0 (सूर्य-ध्रुव नियम १.०), the fixed Jyotis Patro calendar standard built on the
Surya Siddhanta. The table is frozen: no date will ever change under version 1.0. See
https://ionepal.com/surya-dhruva. The constants `CALENDAR_RULE` and `DATA_VERSION` name the rule and the
version of the embedded table.

## Examples

```rust
use ionepal_nepali_date::{Lang, NepaliDate, NepaliDateError};

fn main() -> Result<(), NepaliDateError> {
    let d = NepaliDate::new(2082, 1, 1)?;
    assert_eq!(d.to_string(), "2082-01-01");
    assert_eq!(d.to_ad(), (2025, 4, 14));
    assert_eq!(d.weekday(), 1); // 0 = Sunday
    assert_eq!(d.format("d MMMM yyyy, EEEE", Lang::Ne)?, "१ वैशाख २०८२, सोमबार");

    let today = NepaliDate::today(); // today in Nepal (UTC + 5:45)
    let a = NepaliDate::from_ad(2025, 4, 14)?; // 2082-01-01
    let p: NepaliDate = "२०८२/१/१".parse()?; // 2082-01-01
    println!("{today} {a} {p}");
    Ok(())
}
```

### Arithmetic

Every operation that can leave the supported range returns `Result<NepaliDate, NepaliDateError>`.

```rust
let d = NepaliDate::new(2081, 2, 32)?; // 32 Jestha
assert_eq!(d.plus_months(1)?.to_string(), "2081-03-31"); // Asar has 31 days: the day is clamped
assert_eq!(d.plus_days(100)?.to_string(), "2081-06-06");
assert_eq!(d.plus_years(5000), Err(NepaliDateError::OutOfRange));

let birth = NepaliDate::new(2050, 5, 15)?;
let p = birth.period_until(NepaliDate::new(2082, 1, 10)?); // Period { years: 31, months: 7, days: 26 }
```

Also: `minus_days`, `plus_weeks`, `minus_weeks`, `minus_months`, `minus_years`, `with_day`, `with_month`,
`with_year`, `first_day_of_month`, `last_day_of_month`, `first_day_of_year`, `last_day_of_year`,
`days_until`, `months_until`, `years_until`. Dates compare with `==`, `<`, `>`, sort and hash by day, and
`b - a` gives the days between two dates as `i64`.

### Nepal fiscal year (1 Shrawan – last day of Asar)

```rust
let d = NepaliDate::new(2082, 1, 1)?;
assert_eq!(d.fiscal_year(), 2081);
assert_eq!(d.fiscal_quarter(), 4); // Baisakh–Asar
assert_eq!(d.fiscal_year_label(Lang::Ne), "२०८१/८२");
assert_eq!(NepaliDate::fiscal_year_start(2082)?.to_string(), "2082-04-01");
assert_eq!(NepaliDate::fiscal_year_end(2082)?.to_string(), "2083-03-32");
```

### Month grid for calendar screens

```rust
let weeks: Vec<[Option<NepaliDate>; 7]> = NepaliDate::month_grid(2082, 1)?; // Sunday first
for week in &weeks {
    for cell in week {
        match cell {
            Some(day) => print!("{:>3}", day.day()),
            None => print!("   "),
        }
    }
    println!();
}
```

### Formatting

| Token | Meaning |
|---|---|
| `yyyy` | year, at least 4 digits |
| `yy` | last two digits of the year |
| `MMMM` | month name |
| `MM` / `M` | month, 2 digits / as is |
| `dd` / `d` | day, 2 digits / as is |
| `EEEE` / `EEE` | weekday name / short weekday name |

Text in single quotes is copied as it is (`''` is one quote). Any other ASCII letter is
`NepaliDateError::InvalidPattern`. With `Lang::Ne` and `Lang::Hi` the numbers are written in Devanagari
digits. `"en"`, `"ne"` and `"hi"` parse into `Lang`.

## Notes

- `NepaliDate` is a small `Copy` value; `Display` writes the ISO form `yyyy-MM-dd`, `FromStr` reads
  `yyyy-MM-dd`, `yyyy/MM/dd` or `yyyy.MM.dd` with ASCII or Devanagari digits.
- `NepaliDate::MIN` and `NepaliDate::MAX` are BS 1000-01-01 and the last day of BS 5001.
- `from_ad`, `to_ad`, `ad_to_bs` and `bs_to_ad` use the Gregorian calendar from 1582-10-15 and the Julian
  calendar before it. `from_system_time` and `to_system_time` count days from the Unix epoch.
- Short functions: `ad_to_bs`, `bs_to_ad`, `days_in_month`, `days_in_year`, `is_valid_bs`,
  `to_devanagari`, `to_ascii_digits`; name tables `MONTH_NAMES`, `WEEKDAY_NAMES`, `WEEKDAY_SHORT_NAMES`
  (indexed by `Lang as usize`).
- Minimum Rust version 1.60. Tests: `cargo test` (the conformance test reads
  `../conformance/vectors.json` from the repository).

## Licence

Free to use, including in commercial software; modified copies may not be published. See
[LICENSE](LICENSE). To report an error or ask for a change, write to Jyotis Patro at https://ionepal.com/ask.

More information: https://ionepal.com/for-banks
