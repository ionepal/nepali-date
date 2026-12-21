// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).
// Runs the shared conformance vectors (../conformance/vectors.json) that every ionepal library must pass.
// The crate has no dependencies, so this file carries a small JSON reader for that file.

use ionepal_nepali_date::{
    ad_to_bs, bs_to_ad, days_in_month, days_in_year, is_valid_bs, to_ascii_digits, to_devanagari, Lang,
    NepaliDate, NepaliDateError, CALENDAR_RULE, DATA_VERSION, FIRST_YEAR, LAST_YEAR, MONTH_NAMES,
    WEEKDAY_NAMES, WEEKDAY_SHORT_NAMES,
};

// ---------------------------------------------------------------------------------------------------
// Minimal JSON reader: objects, arrays, strings (with escapes and \uXXXX), integers, true/false/null.

#[derive(Debug, Clone, PartialEq)]
enum Json {
    Null,
    Bool(bool),
    Int(i64),
    Str(String),
    Arr(Vec<Json>),
    Obj(Vec<(String, Json)>),
}

struct Reader<'a> {
    s: &'a [u8],
    i: usize,
}

impl Reader<'_> {
    fn ws(&mut self) {
        while self.i < self.s.len() && matches!(self.s[self.i], b' ' | b'\t' | b'\n' | b'\r') {
            self.i += 1;
        }
    }

    fn peek(&self) -> u8 {
        assert!(self.i < self.s.len(), "JSON: unexpected end");
        self.s[self.i]
    }

    fn expect(&mut self, c: u8) {
        let got = self.peek();
        assert_eq!(got, c, "JSON: expected {:?} at byte {}", c as char, self.i);
        self.i += 1;
    }

    fn literal(&mut self, word: &str, value: Json) -> Json {
        let end = self.i + word.len();
        assert!(self.s.get(self.i..end) == Some(word.as_bytes()), "JSON: bad literal at {}", self.i);
        self.i = end;
        value
    }

    fn value(&mut self) -> Json {
        self.ws();
        let v = match self.peek() {
            b'{' => {
                self.i += 1;
                let mut fields = Vec::new();
                self.ws();
                if self.peek() == b'}' {
                    self.i += 1;
                } else {
                    loop {
                        self.ws();
                        let key = self.string();
                        self.ws();
                        self.expect(b':');
                        let item = self.value();
                        fields.push((key, item));
                        self.ws();
                        if self.peek() == b',' {
                            self.i += 1;
                        } else {
                            self.expect(b'}');
                            break;
                        }
                    }
                }
                Json::Obj(fields)
            }
            b'[' => {
                self.i += 1;
                let mut items = Vec::new();
                self.ws();
                if self.peek() == b']' {
                    self.i += 1;
                } else {
                    loop {
                        items.push(self.value());
                        self.ws();
                        if self.peek() == b',' {
                            self.i += 1;
                        } else {
                            self.expect(b']');
                            break;
                        }
                    }
                }
                Json::Arr(items)
            }
            b'"' => Json::Str(self.string()),
            b't' => self.literal("true", Json::Bool(true)),
            b'f' => self.literal("false", Json::Bool(false)),
            b'n' => self.literal("null", Json::Null),
            _ => self.integer(),
        };
        self.ws();
        v
    }

    fn integer(&mut self) -> Json {
        let start = self.i;
        if self.peek() == b'-' {
            self.i += 1;
        }
        while self.i < self.s.len() && self.s[self.i].is_ascii_digit() {
            self.i += 1;
        }
        let text = std::str::from_utf8(&self.s[start..self.i]).expect("JSON: number");
        assert!(
            self.i >= self.s.len() || !matches!(self.s[self.i], b'.' | b'e' | b'E'),
            "JSON: only integers are supported (at {start})"
        );
        Json::Int(text.parse().unwrap_or_else(|_| panic!("JSON: bad number {text:?} at {start}")))
    }

    fn hex4(&mut self) -> u32 {
        let end = self.i + 4;
        let text = std::str::from_utf8(&self.s[self.i..end]).expect("JSON: \\u escape");
        let code = u32::from_str_radix(text, 16).expect("JSON: \\u escape");
        self.i = end;
        code
    }

    fn string(&mut self) -> String {
        self.expect(b'"');
        let mut out: Vec<u8> = Vec::new();
        loop {
            let c = self.peek();
            self.i += 1;
            match c {
                b'"' => break,
                b'\\' => {
                    let e = self.peek();
                    self.i += 1;
                    match e {
                        b'"' => out.push(b'"'),
                        b'\\' => out.push(b'\\'),
                        b'/' => out.push(b'/'),
                        b'b' => out.push(8),
                        b'f' => out.push(12),
                        b'n' => out.push(b'\n'),
                        b'r' => out.push(b'\r'),
                        b't' => out.push(b'\t'),
                        b'u' => {
                            let mut code = self.hex4();
                            if (0xD800..0xDC00).contains(&code)
                                && self.s.get(self.i) == Some(&b'\\')
                                && self.s.get(self.i + 1) == Some(&b'u')
                            {
                                let save = self.i;
                                self.i += 2;
                                let low = self.hex4();
                                if (0xDC00..0xE000).contains(&low) {
                                    code = 0x10000 + ((code - 0xD800) << 10) + (low - 0xDC00);
                                } else {
                                    self.i = save;
                                }
                            }
                            let ch = char::from_u32(code).unwrap_or('\u{FFFD}');
                            let mut buf = [0u8; 4];
                            out.extend_from_slice(ch.encode_utf8(&mut buf).as_bytes());
                        }
                        other => panic!("JSON: bad escape {:?} at {}", other as char, self.i),
                    }
                }
                _ => out.push(c),
            }
        }
        String::from_utf8(out).expect("JSON: string is not UTF-8")
    }
}

fn parse_json(text: &str) -> Json {
    let mut reader = Reader { s: text.as_bytes(), i: 0 };
    let v = reader.value();
    assert_eq!(reader.i, text.len(), "JSON: trailing data");
    v
}

impl Json {
    fn get(&self, key: &str) -> &Json {
        self.opt(key).unwrap_or_else(|| panic!("JSON: missing key {key:?}"))
    }

    fn opt(&self, key: &str) -> Option<&Json> {
        match self {
            Json::Obj(fields) => fields.iter().find(|(k, _)| k == key).map(|(_, v)| v),
            _ => None,
        }
    }

    fn int(&self) -> i64 {
        match self {
            Json::Int(n) => *n,
            other => panic!("JSON: not an integer: {other:?}"),
        }
    }

    fn i32(&self) -> i32 {
        i32::try_from(self.int()).expect("JSON: integer out of i32 range")
    }

    fn u32(&self) -> u32 {
        u32::try_from(self.int()).expect("JSON: integer out of u32 range")
    }

    fn str(&self) -> &str {
        match self {
            Json::Str(s) => s,
            other => panic!("JSON: not a string: {other:?}"),
        }
    }

    fn arr(&self) -> &[Json] {
        match self {
            Json::Arr(items) => items,
            other => panic!("JSON: not an array: {other:?}"),
        }
    }

    /// `true` if the object has `"error": true`.
    fn is_error(&self) -> bool {
        matches!(self.opt("error"), Some(Json::Bool(true)))
    }
}

#[test]
fn json_reader_handles_escapes() {
    let v = parse_json(r#" {"a": [1, -2, true, false, null], "b": "x\"\\\/\nA०😀", "c": {}} "#);
    assert_eq!(v.get("a").arr().len(), 5);
    assert_eq!(v.get("a").arr()[1].int(), -2);
    assert_eq!(v.get("a").arr()[4], Json::Null);
    assert_eq!(v.get("b").str(), "x\"\\/\nA\u{0966}\u{1F600}");
    assert_eq!(v.get("c"), &Json::Obj(Vec::new()));
}

// ---------------------------------------------------------------------------------------------------
// Vectors

fn vectors() -> Json {
    let path = concat!(env!("CARGO_MANIFEST_DIR"), "/../conformance/vectors.json");
    let text = std::fs::read_to_string(path).unwrap_or_else(|e| panic!("reading {path}: {e}"));
    parse_json(&text)
}

fn p(text: &str) -> NepaliDate {
    NepaliDate::parse(text).unwrap_or_else(|e| panic!("parse({text:?}): {e}"))
}

fn lang(code: &str) -> Lang {
    code.parse().unwrap_or_else(|e| panic!("language {code:?}: {e}"))
}

fn iso(ymd: (i32, u32, u32)) -> String {
    let (y, m, d) = ymd;
    format!("{y:04}-{m:02}-{d:02}")
}

fn names_of(v: &Json) -> Vec<(Lang, Vec<String>)> {
    match v {
        Json::Obj(fields) => fields
            .iter()
            .map(|(code, list)| (lang(code), list.arr().iter().map(|s| s.str().to_string()).collect()))
            .collect(),
        other => panic!("JSON: not an object: {other:?}"),
    }
}

#[test]
fn data_and_names() {
    let v = vectors();
    assert_eq!(DATA_VERSION, v.get("version").str());
    if let Some(rule) = v.opt("rule") {
        assert_eq!(CALENDAR_RULE, rule.str());
    }
    assert_eq!((FIRST_YEAR, LAST_YEAR), (v.get("firstYear").i32(), v.get("lastYear").i32()));
    assert_eq!(NepaliDate::MIN.to_string(), v.get("min").str());
    assert_eq!(NepaliDate::MAX.to_string(), v.get("max").str());
    let names = v.get("names");
    let months = names_of(names.get("months"));
    let weekdays = names_of(names.get("weekdays"));
    let short = names_of(names.get("weekdaysShort"));
    assert_eq!((months.len(), weekdays.len(), short.len()), (3, 3, 3));
    for (l, list) in months {
        assert_eq!(MONTH_NAMES[l as usize].to_vec(), list, "{l}");
        for (i, name) in list.iter().enumerate() {
            let d = NepaliDate::new(2082, i as u32 + 1, 1).expect("valid date");
            assert_eq!(d.month_name(l), name);
        }
    }
    for (l, list) in weekdays {
        assert_eq!(WEEKDAY_NAMES[l as usize].to_vec(), list, "{l}");
    }
    for (l, list) in short {
        assert_eq!(WEEKDAY_SHORT_NAMES[l as usize].to_vec(), list, "{l}");
    }
    assert_eq!("fr".parse::<Lang>(), Err(NepaliDateError::InvalidText("fr".to_string())));
    assert_eq!(Lang::Hi.to_string(), "hi");
}

#[test]
fn every_year_start() {
    let v = vectors();
    let first = v.get("firstYear").i32();
    let starts = v.get("yearStartJdn").arr();
    for (i, j) in starts.iter().enumerate() {
        if i + 1 < starts.len() {
            let d = NepaliDate::new(first + i as i32, 1, 1).expect("year start");
            assert_eq!(d.jdn(), j.int(), "year {}", first + i as i32);
        } else {
            assert_eq!(NepaliDate::MAX.jdn() + 1, j.int());
        }
    }
}

#[test]
fn conversions() {
    let v = vectors();
    for c in v.get("conversions").arr() {
        let bs = c.get("bs").str();
        let ad = c.get("ad").str();
        let d = p(bs);
        let parts: Vec<i64> = ad.split('-').map(|x| x.parse().expect("AD number")).collect();
        let (y, m, dd) = (parts[0] as i32, parts[1] as u32, parts[2] as u32);
        assert_eq!(d.jdn(), c.get("jdn").int(), "{bs}");
        assert_eq!(iso(d.to_ad()), ad, "{bs}");
        assert_eq!(NepaliDate::from_ad(y, m, dd).map(|x| x.to_string()), Ok(bs.to_string()), "{ad}");
        assert_eq!(ad_to_bs(y, m, dd).map(iso), Ok(bs.to_string()), "{ad}");
        assert_eq!(bs_to_ad(d.year(), d.month(), d.day()).map(iso), Ok(ad.to_string()), "{bs}");
        assert_eq!(NepaliDate::from_jdn(c.get("jdn").int()), Ok(d), "{bs}");
        assert_eq!(
            (d.weekday(), d.day_of_year(), d.length_of_month(), d.length_of_year()),
            (
                c.get("weekday").int() as u8,
                c.get("dayOfYear").u32(),
                c.get("lengthOfMonth").u32(),
                c.get("lengthOfYear").u32()
            ),
            "{bs}"
        );
        assert_eq!(days_in_month(d.year(), d.month()), Ok(d.length_of_month()));
        assert_eq!(days_in_year(d.year()), Ok(d.length_of_year()));
        if let Some(t) = d.to_system_time() {
            assert_eq!(NepaliDate::from_system_time(t), Ok(d), "{bs}");
        }
    }
    for b in v.get("invalidBs").arr() {
        let b = b.arr();
        let (y, m, d) = (b[0].int(), b[1].int(), b[2].int());
        let (y, m, d) = (y as i32, m as u32, d as u32);
        assert!(!NepaliDate::is_valid(y, m, d), "{y}-{m}-{d}");
        assert!(!is_valid_bs(y, m, d), "{y}-{m}-{d}");
        assert!(NepaliDate::new(y, m, d).is_err(), "{y}-{m}-{d}");
        assert!(bs_to_ad(y, m, d).is_err(), "{y}-{m}-{d}");
    }
    for a in v.get("invalidAd").arr() {
        let a = a.arr();
        let (y, m, d) = (a[0].i32(), a[1].u32(), a[2].u32());
        assert!(NepaliDate::from_ad(y, m, d).is_err(), "{y}-{m}-{d}");
        assert!(ad_to_bs(y, m, d).is_err(), "{y}-{m}-{d}");
    }
}

fn run(v: &Json, key: &str, f: fn(NepaliDate, i64) -> Result<NepaliDate, NepaliDateError>) {
    for a in v.get(key).arr() {
        let date = a.get("date").str();
        let n = a.get("n").int();
        let got = f(p(date), n);
        if a.is_error() {
            assert!(got.is_err(), "{key}({date}, {n}) = {got:?}, want an error");
        } else {
            assert_eq!(got.map(|d| d.to_string()), Ok(a.get("result").str().to_string()), "{key}({date}, {n})");
        }
    }
}

#[test]
fn arithmetic() {
    let v = vectors();
    run(&v, "plusDays", |d, n| d.plus_days(n));
    run(&v, "plusDays", |d, n| d.minus_days(-n));
    run(&v, "plusMonths", |d, n| d.plus_months(n));
    run(&v, "plusMonths", |d, n| d.minus_months(-n));
    run(&v, "plusYears", |d, n| d.plus_years(n));
    run(&v, "plusYears", |d, n| d.minus_years(-n));
    run(&v, "withMonth", |d, n| d.with_month(u32::try_from(n).expect("month")));
    run(&v, "withYear", |d, n| d.with_year(i32::try_from(n).expect("year")));

    // Extremes fail cleanly, without overflow.
    let mid = NepaliDate::new(2082, 1, 1).expect("valid date");
    for n in [1i64 << 40, -(1i64 << 40), i64::MAX, i64::MIN] {
        assert_eq!(mid.plus_days(n), Err(NepaliDateError::OutOfRange));
        assert_eq!(mid.minus_days(n), Err(NepaliDateError::OutOfRange));
        assert_eq!(mid.plus_weeks(n), Err(NepaliDateError::OutOfRange));
        assert_eq!(mid.minus_weeks(n), Err(NepaliDateError::OutOfRange));
        assert_eq!(mid.plus_months(n), Err(NepaliDateError::OutOfRange));
        assert_eq!(mid.minus_months(n), Err(NepaliDateError::OutOfRange));
        assert_eq!(mid.plus_years(n), Err(NepaliDateError::OutOfRange));
        assert_eq!(mid.minus_years(n), Err(NepaliDateError::OutOfRange));
    }
    assert_eq!(mid.plus_weeks(2).map(|d| d.to_string()), Ok("2082-01-15".to_string()));
    assert_eq!(mid.minus_weeks(1).map(|d| d.to_string()), Ok("2081-12-25".to_string()));
    assert_eq!(mid.with_day(32), Err(NepaliDateError::InvalidDate));
    assert_eq!(mid.with_day(31).map(|d| d.to_string()), Ok("2082-01-31".to_string()));
    assert_eq!(mid.with_month(13), Err(NepaliDateError::InvalidDate));
    assert_eq!(mid.with_year(5002), Err(NepaliDateError::OutOfRange));
    let d = NepaliDate::new(2081, 2, 32).expect("valid date");
    assert_eq!(d.first_day_of_month().to_string(), "2081-02-01");
    assert_eq!(d.last_day_of_month().to_string(), "2081-02-32");
    assert_eq!(d.first_day_of_year().to_string(), "2081-01-01");
    assert_eq!(d.last_day_of_year().to_string(), "2081-12-31");
}

#[test]
fn periods() {
    let v = vectors();
    for x in v.get("period").arr() {
        let (from, to) = (x.get("from").str(), x.get("to").str());
        let (a, b) = (p(from), p(to));
        let per = a.period_until(b);
        assert_eq!(
            (per.years, per.months, per.days, a.days_until(b), a.months_until(b), a.years_until(b)),
            (
                x.get("years").i32(),
                x.get("months").i32(),
                x.get("days").i32(),
                x.get("daysUntil").int(),
                x.get("monthsUntil").i32(),
                x.get("yearsUntil").i32()
            ),
            "{from} -> {to}"
        );
        assert_eq!(b - a, a.days_until(b));
        assert_eq!(a < b, a.is_before(&b));
        assert_eq!(a > b, a.is_after(&b));
        assert_eq!(a.cmp(&b), a.jdn().cmp(&b.jdn()));
    }
}

#[test]
fn fiscal_year() {
    let v = vectors();
    for x in v.get("fiscal").arr() {
        if let Some(fy) = x.opt("fiscalYearStart") {
            let fy = fy.i32();
            assert_eq!(NepaliDate::fiscal_year_start(fy).map(|d| d.to_string()), Ok(x.get("start").str().to_string()));
            assert_eq!(NepaliDate::fiscal_year_end(fy).map(|d| d.to_string()), Ok(x.get("end").str().to_string()));
            continue;
        }
        let date = x.get("date").str();
        let d = p(date);
        assert_eq!(
            (d.fiscal_year(), d.fiscal_quarter(), d.fiscal_year_label(Lang::En), d.fiscal_year_label(Lang::Ne)),
            (
                x.get("fiscalYear").i32(),
                x.get("fiscalQuarter").u32(),
                x.get("labelEn").str().to_string(),
                x.get("labelNe").str().to_string()
            ),
            "{date}"
        );
    }
    assert_eq!(NepaliDate::fiscal_year_end(5001), Err(NepaliDateError::OutOfRange));
    assert_eq!(NepaliDate::fiscal_year_end(i32::MAX), Err(NepaliDateError::OutOfRange));
}

#[test]
fn format_and_parse() {
    let v = vectors();
    for x in v.get("format").arr() {
        let (date, pattern) = (x.get("date").str(), x.get("pattern").str());
        let got = p(date).format(pattern, lang(x.get("lang").str()));
        if x.is_error() {
            assert!(matches!(got, Err(NepaliDateError::InvalidPattern(_))), "{date} {pattern:?} = {got:?}");
        } else {
            assert_eq!(got, Ok(x.get("result").str().to_string()), "{date} {pattern:?}");
        }
    }
    for x in v.get("parse").arr() {
        let text = x.get("text").str();
        let got = NepaliDate::parse(text);
        if x.is_error() {
            assert!(got.is_err(), "parse({text:?}) = {got:?}");
        } else {
            let want = x.get("result").str();
            assert_eq!(got.map(|d| d.to_string()), Ok(want.to_string()), "parse({text:?})");
            assert_eq!(text.parse::<NepaliDate>().map(|d| d.to_string()), Ok(want.to_string()));
        }
    }
    assert_eq!(to_devanagari("2082-01-01"), "२०८२-०१-०१");
    assert_eq!(to_ascii_digits("२०८२-०१-०१"), "2082-01-01");
}

#[test]
fn month_grid() {
    let v = vectors();
    for x in v.get("monthGrid").arr() {
        let (year, month) = (x.get("year").i32(), x.get("month").u32());
        let weeks = NepaliDate::month_grid(year, month).expect("month grid");
        let got: Vec<Vec<i64>> =
            weeks.iter().map(|w| w.iter().map(|c| c.map_or(0, |d| i64::from(d.day()))).collect()).collect();
        let want: Vec<Vec<i64>> = x.get("weeks").arr().iter().map(|w| w.arr().iter().map(Json::int).collect()).collect();
        assert_eq!(got, want, "{year}-{month}");
        for cell in weeks.iter().flatten().flatten() {
            assert_eq!((cell.year(), cell.month()), (year, month));
        }
    }
    assert_eq!(NepaliDate::month_grid(2082, 13), Err(NepaliDateError::InvalidDate));
}

#[test]
fn today_is_utc_day_or_next() {
    let utc = NepaliDate::from_system_time(std::time::SystemTime::now()).expect("now");
    let today = NepaliDate::today();
    assert!(matches!(utc.days_until(today), 0 | 1), "today {today}, UTC day {utc}");
}
